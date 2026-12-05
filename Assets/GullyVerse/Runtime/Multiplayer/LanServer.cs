using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using GullyVerse.Cricket;
using UnityEngine;

namespace GullyVerse.Multiplayer
{
    internal sealed class LanServer : IDisposable
    {
        private const int ReconnectTicks = 20*LanProtocol.TickRate;
        private readonly TcpListener listener;
        private readonly List<Connection> connections = new();
        private readonly Dictionary<int,Seat> seats = new();
        private readonly CharacterController template;
        private readonly NeighbourhoodSite pitch;
        private int tick, nextSeat, nextMatch, owner, challenger, challenged, firstReady, secondReady;
        private int matchFirst, matchSecond;
        private int failedAdmissions, admissionWindow;
        private int lastOnline = -1, lastReserved = -1;
        private string room;
        private StreetOptions settings;
        private LanCricket cricket;
        private StreetDeliveryEvent lastCommit;
        private bool disposed;

        private sealed class Connection
        {
            public LanWire Wire;
            public Seat Seat;
            public int Opened, LastMessage, Sequence, Window, Count, Actions, NextProbe, ProbeTick, Attempts;
            public readonly Queue<int> RoundTrips = new();
            public string Nonce, CloseReason;
            public int RoundTrip => RoundTrips.Count == 0 ? 0 : RoundTrips.Min();
        }

        private sealed class Seat
        {
            public int Id, Until, LastMove, MoveSequence, Wave, Slot;
            public string Name, Token;
            public Connection Connection;
            public CharacterMotor Motor;
            public LanMessage Move;
        }

        public LanServer(IPAddress address,int port,CharacterController template,NeighbourhoodSite pitch)
        {
            this.template = template;
            this.pitch = pitch;
            listener = new TcpListener(address,port);
            listener.Start(12);
            Debug.Log($"LAN listening {listener.LocalEndpoint}");
        }

        public void Step()
        {
            tick++;
            if (tick-admissionWindow >= 600) { admissionWindow = tick; failedAdmissions = 0; }
            for (int accepted = 0; accepted < 2 && listener.Pending(); accepted++)
            {
                TcpClient socket = listener.AcceptTcpClient();
                if (connections.Count >= 12 || !LanProtocol.TrustedAddress(((IPEndPoint)socket.Client.RemoteEndPoint).Address))
                { socket.Close(); continue; }
                connections.Add(new Connection { Wire = new LanWire(socket), Opened = tick, LastMessage = tick });
            }

            for (int i = connections.Count-1; i >= 0; i--)
            {
                Connection connection = connections[i];
                for (int packets = 0; packets < 12 && !connection.Wire.Closed && connection.Wire.Receive(out string raw); packets++)
                {
                    if (tick-connection.Window >= 60) { connection.Window = tick; connection.Count = connection.Actions = 0; }
                    if (++connection.Count > 70) { Close(connection,"record-rate"); break; }
                    try { Process(connection,JsonUtility.FromJson<LanMessage>(raw)); }
                    catch (ArgumentException) { Close(connection,"malformed-json"); }
                }
                if (!connection.Wire.Closed && (connection.Seat == null ? tick-connection.Opened < 300 : tick-connection.LastMessage < 420))
                {
                    if (connection.Seat != null && tick >= connection.NextProbe)
                    {
                        connection.NextProbe = tick+90;
                        connection.ProbeTick = tick;
                        connection.Nonce = Secret(8);
                        Reply(connection,new LanMessage { type = "ping", nonce = connection.Nonce, tick = tick });
                    }
                    continue;
                }
                if (!connection.Wire.Closed) connection.CloseReason = connection.Seat == null ? "handshake-timeout" : "idle-timeout";
                Drop(connection);
                connections.RemoveAt(i);
            }

            foreach (Seat seat in seats.Values.ToArray())
            {
                if (seat.Connection == null)
                {
                    if (seat.Until <= tick) Remove(seat);
                    continue;
                }
                if (cricket != null && cricket.Phase != LanCricket.Finished && cricket.IsParticipant(seat.Id)) continue;
                var input = tick-seat.LastMove <= 15 ? seat.Move : null;
                Vector2 stick = input == null ? Vector2.zero : Vector2.ClampMagnitude(new Vector2(input.x,input.z),1);
                seat.Motor.Move(stick,input?.yaw ?? 0,input?.walk ?? false,input?.sprint ?? false,
                    input?.jump ?? false,false,tick/60f,1f/60f);
                if (input != null)
                {
                    seat.MoveSequence = input.sequence;
                    input.jump = false;
                    if (input.wave) { seat.Wave++; input.wave = false; }
                }
            }

            bool paused = cricket != null && cricket.Phase != LanCricket.Finished &&
                (!Online(cricket.Batter) || !Online(cricket.Bowler));
            if (paused) cricket.Delay();
            else if (cricket != null && cricket.Advance(tick,out var outcome))
            {
                lastCommit = outcome;
                Broadcast(new LanMessage { type = "score", match = cricket.Id, committed = outcome });
                Debug.Log($"LAN score match={cricket.Id} delivery={outcome.delivery} outcome={outcome.outcome} runs={outcome.score.runs} winner={outcome.score.winningTeamId}");
            }
            if (tick%LanProtocol.SnapshotInterval == 0) Snapshot(paused);
            int online = seats.Values.Count(seat => seat.Connection != null);
            if (online != lastOnline || seats.Count-online != lastReserved)
            {
                lastOnline = online; lastReserved = seats.Count-online;
                Debug.Log($"LAN status online={lastOnline} reserved={lastReserved}");
            }
            if (tick%600 == 0 && seats.Count > 0)
                Debug.Log($"LAN metrics tick={tick} {string.Join(" ",seats.Values.Where(s => s.Connection != null).Select(s => $"{s.Id}:tx={s.Connection.Wire.SentBytes},rx={s.Connection.Wire.ReceivedBytes},rttTicks={s.Connection.RoundTrip}"))}");
        }

        private void Process(Connection connection,LanMessage message)
        {
            if (message == null) { Close(connection,"empty-record"); return; }
            if (message.version != LanProtocol.Version)
            {
                if (connection.Seat == null) Reply(connection,new LanMessage { type = "error", notice = "Game versions differ. Install the current LAN build on both devices." });
                return;
            }
            if (message.sequence <= connection.Sequence) return;
            connection.Sequence = message.sequence;
            if (connection.Seat == null) { Join(connection,message); return; }
            Seat seat = connection.Seat;
            if (!string.Equals(message.room,room,StringComparison.Ordinal)) return;
            if (message.type == "move")
            {
                if (!LanProtocol.Finite(message.x) || !LanProtocol.Finite(message.z) || !LanProtocol.Finite(message.yaw) ||
                    Mathf.Abs(message.x)>1 || Mathf.Abs(message.z)>1 || Mathf.Abs(message.yaw)>360f) return;
                // Preserve input edges when two movement records arrive during the same tick.
                if (tick-seat.LastMove <= 3 && seat.Move != null)
                {
                    message.jump |= seat.Move.jump;
                    message.wave |= seat.Move.wave;
                }
                seat.Move = message;
                seat.LastMove = tick;
                connection.LastMessage = tick;
                return;
            }
            if (message.type == "pong")
            {
                if (connection.Nonce == null || !string.Equals(connection.Nonce,message.nonce,StringComparison.Ordinal)) return;
                connection.Nonce = null;
                connection.LastMessage = tick;
                if (connection.RoundTrips.Count == 6) connection.RoundTrips.Dequeue();
                connection.RoundTrips.Enqueue(tick-connection.ProbeTick);
                Reply(connection,new LanMessage { type = "clock", tick = tick, delivery = tick-connection.ProbeTick });
                return;
            }
            if (++connection.Actions > 14) return;
            switch (message.type)
            {
                case "heartbeat": connection.LastMessage = tick; break;
                case "leave": Remove(seat); Close(connection,"left"); break;
                case "challenge":
                    if ((cricket == null || cricket.Phase == LanCricket.Finished) && Eligible(seat.Id) &&
                        message.target != seat.Id && Eligible(message.target))
                    {
                        challenger = seat.Id; challenged = message.target;
                        settings = message.options.Validated();
                        firstReady = secondReady = 0;
                    }
                    break;
                case "accept":
                    if (seat.Id == challenged && Eligible(challenger) && Eligible(challenged) && firstReady == 0)
                        firstReady = -1; // accepted; first participant can now ready
                    break;
                case "ready":
                    if (challenger != 0 && challenged != 0 && firstReady != 0 && Eligible(challenger) && Eligible(challenged))
                    {
                        if (seat.Id == challenger) firstReady = seat.Id;
                        if (seat.Id == challenged) secondReady = seat.Id;
                        if (firstReady > 0 && secondReady > 0) StartMatch(challenger,challenged);
                    }
                    break;
                case "play":
                    int reference = tick-Math.Min(14,connection.RoundTrip+4);
                    bool timely = message.action.kind != CricketActionKind.Swing || Math.Abs((long)message.tick-reference) <= 6;
                    bool allowed = cricket != null && Online(cricket.Batter) && Online(cricket.Bowler) &&
                        timely && cricket.Act(seat.Id,message.match,message.action,reference,tick);
                    Reply(connection,new LanMessage { type = allowed ? "accepted" : "rejected", sequence = message.sequence, match = message.match, tick = tick, delivery = message.action.delivery });
                    break;
                case "rematch":
                    if (cricket == null || cricket.Phase != LanCricket.Finished || message.match != cricket.Id || !cricket.IsParticipant(seat.Id)) break;
                    if (seat.Id == matchFirst) firstReady = seat.Id;
                    if (seat.Id == matchSecond) secondReady = seat.Id;
                    if (firstReady > 0 && secondReady > 0 && Online(matchFirst) && Online(matchSecond)) StartMatch(matchFirst,matchSecond);
                    break;
                case "remove":
                    if (seat.Id == owner && message.target != owner && seats.TryGetValue(message.target,out var removed))
                    {
                        if (removed.Connection != null) Close(removed.Connection,"removed");
                        Remove(removed);
                        room = Secret(6);
                        foreach (Seat member in seats.Values)
                            if (member.Connection != null) Welcome(member.Connection,member);
                    }
                    break;
            }
        }

        private void Join(Connection connection,LanMessage message)
        {
            if (connection.Attempts >= 3 || failedAdmissions >= 24)
            {
                Reply(connection,new LanMessage { type = "error", notice = "Join attempts are temporarily limited. Wait a few seconds and retry." });
                return;
            }
            if (message.type == "resume" && room != null && message.room == room && !string.IsNullOrEmpty(message.token))
            {
                Seat returning = seats.Values.FirstOrDefault(s => s.Connection == null && s.Until > tick && s.Token == message.token);
                if (returning != null) { Welcome(connection,returning); return; }
            }
            if (message.type == "create" && room == null) room = Secret(6);
            else if (message.type != "join" || room == null || message.room != room)
            {
                connection.Attempts++; failedAdmissions++;
                Debug.Log($"LAN admission rejected reason={(message.type == "resume" ? "reconnect-credential" : "room-code-or-command")}");
                Reply(connection,new LanMessage { type = "error", notice = "Room or reconnect code unavailable" });
                return;
            }
            if (seats.Count >= LanProtocol.MaxPlayers)
            { Reply(connection,new LanMessage { type = "error", notice = "Room is full" }); return; }
            int slot = Enumerable.Range(0,LanProtocol.MaxPlayers).First(i => seats.Values.All(s => s.Slot != i));
            int id = ++nextSeat;
            var root = new GameObject($"Authority seat {id}");
            root.transform.position = new Vector3((slot%2)*1.1f,.08f,-36f+(slot/2)*1.4f);
            var capsule = root.AddComponent<CharacterController>();
            capsule.center = template.center;
            capsule.height = template.height;
            capsule.radius = template.radius;
            capsule.stepOffset = template.stepOffset;
            capsule.slopeLimit = template.slopeLimit;
            capsule.skinWidth = template.skinWidth;
            var motor = root.AddComponent<CharacterMotor>();
            root.GetComponent<CharacterInput>().enabled = false;
            motor.ServerDriven = true;
            var seat = new Seat { Id = id, Slot = slot, Name = LanProtocol.GuestName(message.name,id), Token = Secret(20), Motor = motor };
            seats.Add(id,seat);
            if (owner == 0) owner = id;
            Welcome(connection,seat);
        }

        private void Welcome(Connection connection,Seat seat)
        {
            connection.Seat = seat;
            connection.LastMessage = tick;
            seat.Connection = connection;
            seat.Move = null;
            Reply(connection,new LanMessage { type = "welcome", player = seat.Id, name = seat.Name, room = room, token = seat.Token, tick = tick, ball = seat.Motor.transform.position });
            if (lastCommit.delivery > 0 && cricket != null)
                Reply(connection,new LanMessage { type = "score", match = cricket.Id, committed = lastCommit });
            Debug.Log($"LAN connected seat={seat.Id} roster={seats.Count}");
        }

        private void Snapshot(bool paused)
        {
            if (room == null) return;
            var message = new LanSnapshot
            {
                tick = tick, owner = owner, challenger = challenger, target = challenged,
                firstReady = firstReady, secondReady = secondReady, options = settings, paused = paused,
                avatars = seats.Values.Select(s => new LanAvatar
                {
                    id = s.Id, name = s.Name, position = s.Motor.transform.position, yaw = s.Motor.transform.eulerAngles.y,
                    speed = s.Motor.Speed, grounded = s.Motor.Grounded, wave = s.Wave,
                    connected = s.Connection != null, acknowledged = s.MoveSequence
                }).ToArray()
            };
            cricket?.Populate(message);
            string json = JsonUtility.ToJson(message);
            foreach (Seat seat in seats.Values) seat.Connection?.Wire.Send(json,true);
        }

        private void StartMatch(int first,int second)
        {
            matchFirst = first; matchSecond = second;
            cricket = new LanCricket(++nextMatch,first,second,settings);
            challenger = challenged = firstReady = secondReady = 0;
            lastCommit = default;
            Debug.Log($"LAN cricket start match={cricket.Id} batter={first} bowler={second} rules={settings.rules}");
        }

        private void Drop(Connection connection)
        {
            Debug.Log($"LAN disconnected seat={connection.Seat?.Id ?? 0} reason={connection.CloseReason ?? connection.Wire.CloseReason} tx={connection.Wire.SentBytes} rx={connection.Wire.ReceivedBytes}");
            connection.Wire.Dispose();
            Seat seat = connection.Seat;
            if (seat == null || seat.Connection != connection) return;
            seat.Connection = null;
            seat.Move = null;
            bool activePlayer = cricket != null && cricket.Phase != LanCricket.Finished && cricket.IsParticipant(seat.Id);
            seat.Until = tick+(activePlayer ? ReconnectTicks : 8*LanProtocol.TickRate);
        }

        private void Remove(Seat seat)
        {
            if (!seats.Remove(seat.Id)) return;
            if (seat.Connection != null) seat.Connection.Seat = null;
            UnityEngine.Object.Destroy(seat.Motor.gameObject);
            if (cricket != null && cricket.IsParticipant(seat.Id))
            {
                cricket = null;
                lastCommit = default;
                Broadcast(new LanMessage { type = "notice", notice = "Match closed because a participant left" });
            }
            if (challenger == seat.Id || challenged == seat.Id)
                challenger = challenged = firstReady = secondReady = 0;
            if (owner == seat.Id) owner = seats.Keys.DefaultIfEmpty().Min();
            if (seats.Count == 0)
            {
                room = null; owner = 0;
                Debug.Log("LAN room reclaimed");
            }
        }

        private bool Online(int id) => seats.TryGetValue(id,out var seat) && seat.Connection != null;
        private bool Eligible(int id) => Online(id) && pitch.Contains(seats[id].Motor.transform.position);
        private static string Secret(int size)
        {
            var bytes = new byte[size];
            using var random = RandomNumberGenerator.Create();
            random.GetBytes(bytes);
            return BitConverter.ToString(bytes).Replace("-","");
        }

        private static void Close(Connection connection,string reason)
        {
            connection.CloseReason = reason;
            connection.Wire.Dispose();
        }

        public void BeginShutdown()
        {
            listener.Stop();
            Broadcast(new LanMessage { type = "shutdown", notice = "The LAN server stopped. Rejoin when the host starts a new room." });
        }

        private void Broadcast(LanMessage message)
        {
            message.version = LanProtocol.Version;
            message.room = room;
            string json = JsonUtility.ToJson(message);
            foreach (Seat seat in seats.Values) seat.Connection?.Wire.Send(json);
        }
        private static void Reply(Connection connection,LanMessage message)
        {
            message.version = LanProtocol.Version;
            connection.Wire.Send(JsonUtility.ToJson(message));
        }
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            listener.Stop();
            foreach (Connection connection in connections) connection.Wire.Dispose();
        }
    }
}
