using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using GullyVerse.Cricket;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GullyVerse.Multiplayer
{
    [DefaultExecutionOrder(50)]
    internal sealed partial class LanClient : MonoBehaviour
    {
        private readonly Dictionary<int,Remote> actors = new();
        private readonly CricketControls stroke = new();
        private CharacterMotor motor;
        private CharacterInput input;
        private CharacterController capsule;
        private NeighbourhoodGuide guide;
        private ThirdPersonCamera cameraRig;
        private Animator hero;
        private Renderer[] heroRenderers;
        private NeighbourhoodSite pitch;
        private LanWire wire;
        private Task<TcpClient> pending;
        private LanMessage state;
        private CricketArt art;
        private Remote[] fielders;
        private int seat, sequence, lastScore, scoredMatch, actionDelivery, actionMatch;
        private float nextMove, nextRetry, reconnectUntil, renderTick;
        private float handshakeUntil, clockOffset, roundTripMs, moveAckMs, snapshotDelayMs, playStarted, playAckMs, lastMetrics;
        private int moveCorrectionCount, ballCorrectionCount, snapshotBytes, pendingPlay, ackedMove;
        private readonly int[] moveSequences = new int[128];
        private readonly float[] moveSentAt = new float[128];
        private bool clockKnown;
        private Vector3 ballView;
        private bool show, watching, motorPaused, jumped, waved;
        private string host = "127.0.0.1", port = LanProtocol.Port.ToString(), room = "", token = "";
        private string joinKind, notice = "", lastOutcome = "", guestName = "", localName = "";
        private StreetOptions options = StreetOptions.Default;
        private bool observer, captured, autoWatch;
        private bool previousBackground;
        private int captureRoster = 4;
        private int capturedFrames;
        private float nextFrameCapture;
        private float observerTime;
        private string screenshot, roomFile, frameFolder;

        private sealed class Remote
        {
            public Transform Root;
            public Animator Rig;
            public CricketAthlete Athlete;
            public int Wave;
        }

        public void Initialize(CharacterMotor player,NeighbourhoodSite site,string[] args)
        {
            motor = player; pitch = site;
            input = player.GetComponent<CharacterInput>();
            capsule = player.GetComponent<CharacterController>();
            guide = player.GetComponent<NeighbourhoodGuide>();
            hero = player.GetComponentInChildren<Animator>();
            if (hero == null) { enabled = false; return; }
            heroRenderers = hero.GetComponentsInChildren<Renderer>(true);
            cameraRig = FindFirstObjectByType<ThirdPersonCamera>();
            if (Debug.isDebugBuild && args.Contains("-gullyProfile")) BeginProfile();
            if (!args.Contains("-gullyJoin") && !args.Contains("-gullyCreate")) return;
            host = LanRuntime.Arg(args,"-gullyHost",host);
            port = LanRuntime.Arg(args,"-gullyPort",port);
            room = LanRuntime.Arg(args,"-gullyJoin","");
            observer = args.Contains("-gullyObserve");
            screenshot = LanRuntime.Arg(args,"-gullyCapture","");
            if (int.TryParse(LanRuntime.Arg(args,"-gullyCaptureRoster","4"),out int roster)) captureRoster = roster;
            if (Debug.isDebugBuild && observer)
            {
                autoWatch = args.Contains("-gullyWatch");
                roomFile = LanRuntime.Arg(args,"-gullyRoomFile","");
                frameFolder = LanRuntime.Arg(args,"-gullyFrames","");
                if (!string.IsNullOrEmpty(frameFolder)) Directory.CreateDirectory(frameFolder);
            }
            Connect(room.Length == 0 ? "create" : "join");
        }

        private void Connect(string kind)
        {
            if (pending != null || wire != null) return;
            if (!int.TryParse(port,out int number) || number is < 1 or > 65535 ||
                !IPAddress.TryParse(host.Trim(),out IPAddress address) || !LanProtocol.TrustedAddress(address))
            { notice = "Enter the host's private IPv4 address and port (1–65535)."; return; }
            if (kind == "join" && (room.Length != 12 || room.Any(c => !Uri.IsHexDigit(c))))
            { notice = "Enter the 12-character room code from your host."; return; }
            joinKind = kind;
            notice = "Connecting";
            pending = Open(address,number);
        }

        private static async Task<TcpClient> Open(IPAddress host,int port)
        {
            var socket = new TcpClient();
            try
            {
                Task connect = socket.ConnectAsync(host,port);
                if (await Task.WhenAny(connect,Task.Delay(4000)).ConfigureAwait(false) != connect)
                    throw new TimeoutException("Server did not answer");
                await connect.ConfigureAwait(false);
                return socket;
            }
            catch { socket.Dispose(); throw; }
        }

        private void Send(LanMessage message)
        {
            if (wire == null) return;
            message.version = LanProtocol.Version;
            message.room = room;
            message.sequence = ++sequence;
            if (message.type == "move")
            {
                int slot = sequence%moveSequences.Length;
                moveSequences[slot] = sequence;
                moveSentAt[slot] = Time.unscaledTime;
                wire.Send(JsonUtility.ToJson(new LanMovement { type = "move", room = room, sequence = sequence,
                    version = LanProtocol.Version, x = message.x, z = message.z, yaw = message.yaw,
                    walk = message.walk, sprint = message.sprint, jump = message.jump, wave = message.wave }),!message.wave && !message.jump);
                return;
            }
            if (message.type == "play") { pendingPlay = sequence; playStarted = Time.unscaledTime; }
            wire.Send(JsonUtility.ToJson(message));
        }

        private void Update()
        {
            if (pending?.IsCompleted == true)
            {
                if (pending.Status == TaskStatus.RanToCompletion)
                {
                    wire = new LanWire(pending.Result);
                    sequence = 0;
                    ackedMove = 0;
                    handshakeUntil = Time.unscaledTime+5;
                    Send(new LanMessage { type = joinKind, token = token, name = guestName });
                }
                else
                {
                    Exception error = pending.Exception?.GetBaseException();
                    notice = error is SocketException { SocketErrorCode: SocketError.ConnectionRefused }
                        ? "Connection refused. Ask the host to start the server and check the port."
                        : "Server unreachable. Check the address, Wi-Fi and host firewall.";
                    Debug.Log($"LAN client connection failure reason={error?.GetType().Name}");
                    nextRetry = Time.unscaledTime+2;
                    show = true;
                }
                pending = null;
            }
            if (wire?.Closed == true)
            {
                wire.Dispose(); wire = null;
                nextRetry = Time.unscaledTime+1;
                if (reconnectUntil == 0) reconnectUntil = Time.unscaledTime+20;
                if (token.Length > 0) notice = "Connection lost · reconnecting";
            }
            if (wire == null && token.Length > 0 && Time.unscaledTime >= nextRetry)
            {
                if (Time.unscaledTime >= reconnectUntil) { Leave(false); notice = "Reconnect window ended. Join the room again."; show = true; }
                else Connect("resume");
            }
            if (Keyboard.current?.f8Key.wasPressedThisFrame == true) show = !show;
            if (wire == null) return;
            try
            {
                for (int count = 0; count < 32 && wire != null && wire.Receive(out string raw); count++)
                    Receive(JsonUtility.FromJson<LanMessage>(raw),raw);
            }
            catch (ArgumentException) { Leave(false); }
            if (wire != null && handshakeUntil > 0 && Time.unscaledTime >= handshakeUntil)
            {
                wire.Dispose(); wire = null; nextRetry = Time.unscaledTime+1;
                notice = "Room did not respond. Check that everyone uses the current LAN build.";
                Debug.Log("LAN client connection failure reason=handshake-timeout");
                show = true;
            }
            if (seat == 0 || state == null) return;
            jumped |= input.Jump;
            waved |= input.Wave;
            bool playing = ActiveMatch && (state.batter == seat || state.bowler == seat);
            if (autoWatch) watching = ActiveMatch && !playing;
            UpdateCameraMode(playing || watching && ActiveMatch,playing);
            if (Time.unscaledTime >= nextMove)
            {
                nextMove = Time.unscaledTime+.04f;
                Vector2 movement = motorPaused ? Vector2.zero : input.Movement;
                if (observer) movement = ObserverMovement();
                Send(new LanMessage { type = "move", x = movement.x, z = movement.y, yaw = observer ? 0 : cameraRig?.Yaw ?? 0,
                    walk = input.Walk, sprint = input.Sprint || observer, jump = !playing && jumped, wave = waved });
                jumped = waved = false;
            }
            if (playing && !show)
            {
                var actionInput = stroke.Read(state.batter == seat,true,PlayButton,new Rect(0,100,Screen.width,Mathf.Max(0,Screen.height-180)));
                if (actionInput.act || input.Interact) Play();
            }
            RenderState();
            if (Time.unscaledTime-lastMetrics >= 10)
            {
                lastMetrics = Time.unscaledTime;
                Debug.Log($"LAN client metrics rttMs={roundTripMs:F1} moveAckMs={moveAckMs:F1} playAckMs={playAckMs:F1} snapshotDelayMs={snapshotDelayMs:F1} snapshotBytes={snapshotBytes} moveCorrections={moveCorrectionCount} ballCorrections={ballCorrectionCount} tx={wire?.SentBytes ?? 0} rx={wire?.ReceivedBytes ?? 0}");
            }
        }

        private bool ActiveMatch => state?.phase is >= LanCricket.Ready and < LanCricket.Finished;
        private Rect PlayButton => new(Screen.width-188,Screen.height-62,174,47);

        private void Receive(LanMessage message,string raw)
        {
            if (message == null || message.version != LanProtocol.Version) return;
            switch (message.type)
            {
                case "welcome":
                    if (seat == 0)
                    {
                        previousBackground = Application.runInBackground;
                        Application.runInBackground = true;
                    }
                    room = message.room; token = message.token; seat = message.player;
                    localName = string.IsNullOrEmpty(message.name) ? $"Guest {seat}" : message.name;
                    handshakeUntil = 0;
                    clockKnown = false;
                    reconnectUntil = 0;
                    guide.enabled = false;
                    Teleport(message.ball);
                    if (!string.IsNullOrEmpty(roomFile)) File.WriteAllText(roomFile,room);
                    notice = $"Joined as {localName}";
                    show = !observer && joinKind == "create";
                    Debug.Log($"LAN client joined seat={seat}");
                    break;
                case "error":
                    if (joinKind == "resume" && Time.unscaledTime < reconnectUntil)
                    {
                        wire.Dispose(); wire = null; nextRetry = Time.unscaledTime+2;
                    }
                    else Leave(false);
                    notice = message.notice;
                    show = true;
                    break;
                case "notice": notice = message.notice; break;
                case "shutdown": Leave(false); notice = message.notice; show = true; break;
                case "ping": Send(new LanMessage { type = "pong", nonce = message.nonce }); break;
                case "clock":
                    roundTripMs = message.delivery*1000f/LanProtocol.TickRate;
                    float offset = (message.tick+message.delivery*.5f)/LanProtocol.TickRate-Time.unscaledTime;
                    clockOffset = clockKnown ? Mathf.Lerp(clockOffset,offset,.2f) : offset;
                    clockKnown = true;
                    break;
                case "rejected":
                case "accepted":
                    if (message.sequence == pendingPlay) playAckMs = (Time.unscaledTime-playStarted)*1000;
                    notice = message.type == "accepted" ? "" : "Action expired or unavailable";
                    if (message.type == "rejected") actionDelivery = 0;
                    break;
                case "score":
                    if (scoredMatch != message.match) { scoredMatch = message.match; lastScore = 0; }
                    if (message.committed.delivery <= lastScore) break;
                    lastScore = message.committed.delivery;
                    lastOutcome = message.committed.outcome.ToString();
                    Debug.Log($"LAN client score seat={seat} match={message.match} delivery={lastScore} outcome={lastOutcome}");
                    art?.Result(message.committed.outcome);
                    break;
                case "snapshot":
                    if (state != null && message.tick <= state.tick) return;
                    if (message.match != state?.match && message.match != scoredMatch) lastOutcome = "";
                    snapshotBytes = Encoding.UTF8.GetByteCount(raw)+2;
                    if (clockKnown) snapshotDelayMs = Mathf.Max(0,1000*(Time.unscaledTime+clockOffset-message.tick/(float)LanProtocol.TickRate));
                    if (art != null && state?.phase == LanCricket.Live && message.phase == LanCricket.Live &&
                        state.delivery == message.delivery && (ballView-message.ball).sqrMagnitude > 1f)
                        ballCorrectionCount++;
                    state = message;
                    foreach (var avatar in state.avatars ?? Array.Empty<LanAvatar>())
                    {
                        if (avatar.id != seat) continue;
                        int slot = avatar.acknowledged%moveSequences.Length;
                        if (avatar.acknowledged > ackedMove && moveSequences[slot] == avatar.acknowledged)
                        { ackedMove = avatar.acknowledged; moveAckMs = (Time.unscaledTime-moveSentAt[slot])*1000; }
                        if (!motorPaused && (motor.transform.position-avatar.position).sqrMagnitude > 1.65f*1.65f)
                        { moveCorrectionCount++; Teleport(avatar.position); }
                    }
                    break;
            }
        }

        private void Play()
        {
            if (state == null || state.paused) return;
            bool batting = state.batter == seat && state.phase == LanCricket.Live;
            bool bowling = state.bowler == seat && state.phase == LanCricket.Ready;
            int delivery = bowling ? state.delivery+1 : state.delivery;
            if ((!batting && !bowling) || actionDelivery == delivery && actionMatch == state.match) return;
            actionMatch = state.match; actionDelivery = delivery;
            Send(new LanMessage { type = "play", tick = Mathf.FloorToInt(renderTick), match = state.match, action = new CricketAction
            {
                delivery = delivery, kind = batting ? CricketActionKind.Swing : CricketActionKind.Bowl,
                line = batting ? stroke.Aim : -stroke.Aim, power = stroke.Power, shot = stroke.Shot, length = stroke.Length
            }});
        }

        private void Teleport(Vector3 position)
        {
            capsule.enabled = false;
            motor.transform.position = position;
            motor.ResetAfterActivity();
            capsule.enabled = true;
        }

        private Vector2 ObserverMovement()
        {
            observerTime += .04f;
            if (!captured && !string.IsNullOrEmpty(screenshot) && state.avatars?.Length == captureRoster && observerTime > 3f &&
                (!autoWatch || state.phase == LanCricket.Live && state.ball.x > 28f))
            {
                ScreenCapture.CaptureScreenshot(screenshot);
                captured = true;
            }
            return observerTime < 2.5f ? Vector2.up : Vector2.zero;
        }

        private void Leave(bool notify)
        {
            if (seat != 0) Application.runInBackground = previousBackground;
            if (notify)
            {
                Send(new LanMessage { type = "leave" });
                notice = "Left the room.";
                // The server acknowledges the departure by closing this connection.
                token = "";
            }
            else { wire?.Dispose(); wire = null; }
            seat = 0; token = ""; state = null; watching = false; handshakeUntil = reconnectUntil = 0;
            guide.enabled = true;
            UpdateCameraMode(false,false);
            foreach (Remote actor in actors.Values) Destroy(actor.Root.gameObject);
            actors.Clear();
            DestroyArt();
        }

        private void CaptureObserverFrame()
        {
            if (string.IsNullOrEmpty(frameFolder) || state?.avatars?.Length != captureRoster ||
                capturedFrames >= 96 || Time.unscaledTime < nextFrameCapture ||
                autoWatch && capturedFrames == 0 && state.phase != LanCricket.Approach) return;
            nextFrameCapture = Time.unscaledTime+1f/12f;
            ScreenCapture.CaptureScreenshot(Path.Combine(frameFolder,$"frame-{capturedFrames++:000}.png"));
        }

        private void OnDestroy()
        {
            wire?.Dispose();
            EndProfile();
        }
    }
}
