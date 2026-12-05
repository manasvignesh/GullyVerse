using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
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
        private Vector3 ballView;
        private bool show, watching, motorPaused, jumped, waved;
        private string host = "127.0.0.1", port = LanProtocol.Port.ToString(), room = "", token = "";
        private string joinKind, notice = "", lastOutcome = "";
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
            if (pending != null || wire != null || !int.TryParse(port,out int number) || number is < 1 or > 65535) return;
            joinKind = kind;
            notice = "Connecting";
            pending = Open(host.Trim(),number);
        }

        private static async Task<TcpClient> Open(string host,int port)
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
            wire.Send(JsonUtility.ToJson(message),message.type == "move" && !message.wave && !message.jump);
        }

        private void Update()
        {
            if (pending?.IsCompleted == true)
            {
                if (pending.Status == TaskStatus.RanToCompletion)
                {
                    wire = new LanWire(pending.Result);
                    sequence = 0;
                    Send(new LanMessage { type = joinKind, token = token });
                }
                else { notice = pending.Exception?.GetBaseException().Message ?? "Connection closed"; nextRetry = Time.unscaledTime+2; }
                pending = null;
            }
            if (wire?.Closed == true)
            {
                wire.Dispose(); wire = null;
                nextRetry = Time.unscaledTime+1;
                if (reconnectUntil == 0) reconnectUntil = Time.unscaledTime+20;
                notice = "Connection lost · reconnecting";
            }
            if (wire == null && token.Length > 0 && Time.unscaledTime >= nextRetry)
            {
                if (Time.unscaledTime >= reconnectUntil) Leave(false);
                else Connect("resume");
            }
            if (Keyboard.current?.f8Key.wasPressedThisFrame == true) show = !show;
            if (wire == null) return;
            try
            {
                for (int count = 0; count < 32 && wire != null && wire.Receive(out string raw); count++)
                    Receive(JsonUtility.FromJson<LanMessage>(raw));
            }
            catch (ArgumentException) { Leave(false); }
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
        }

        private bool ActiveMatch => state?.phase is >= LanCricket.Ready and < LanCricket.Finished;
        private Rect PlayButton => new(Screen.width-188,Screen.height-62,174,47);

        private void Receive(LanMessage message)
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
                    reconnectUntil = 0;
                    guide.enabled = false;
                    Teleport(message.ball);
                    if (!string.IsNullOrEmpty(roomFile)) File.WriteAllText(roomFile,room);
                    notice = $"Joined as Guest {seat}";
                    Debug.Log($"LAN client joined seat={seat}");
                    break;
                case "error":
                    if (joinKind == "resume" && Time.unscaledTime < reconnectUntil)
                    {
                        wire.Dispose(); wire = null; nextRetry = Time.unscaledTime+2;
                    }
                    else Leave(false);
                    notice = message.notice;
                    break;
                case "notice": notice = message.notice; break;
                case "rejected": notice = "Action expired or unavailable"; actionDelivery = 0; break;
                case "accepted": notice = ""; break;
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
                    state = message;
                    foreach (var avatar in state.avatars ?? Array.Empty<LanAvatar>())
                        if (avatar.id == seat && !motorPaused && (motor.transform.position-avatar.position).sqrMagnitude > 1.65f*1.65f)
                            Teleport(avatar.position);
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
                // The server acknowledges the departure by closing this connection.
                token = "";
            }
            else { wire?.Dispose(); wire = null; }
            seat = 0; token = ""; state = null; watching = false;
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
