using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Profiling;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace GullyVerse.Cricket
{
    internal sealed partial class CricketEvidence : MonoBehaviour
    {
        private readonly List<string> results = new();
        private readonly List<float> frameTimes = new();
        private Keyboard keyboard;
        private Touchscreen screen;
        private CharacterMotor player;
        private NeighbourhoodGuide guide;
        private ThirdPersonCamera orbit;
        private CricketSession match;
        private string output;
        private StreamWriter trajectory;
        private bool capture;
        private bool benchmark;
        private double priorFrame;
        private long draws, triangles, allocation, physicsAtStart, poseAtStart;
        private int renderFrames, tick, picture, bounced, wickets, contacts, boundaries;
        private int resolved;
        private float maxReleaseOffset;
        private bool finished;
        private int nextTouchId = 10;
        internal static bool DrivingInput { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!Debug.isDebugBuild)
                return;
            string[] args = Environment.GetCommandLineArgs();
            if (args.Contains("-cricketWalkthrough") || args.Contains("-cricketBench") || args.Contains("-cricketChecks"))
                new GameObject("Phase 1C development checks").AddComponent<CricketEvidence>();
        }

        private IEnumerator Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            int destination = Array.IndexOf(args,"-cricketOutput");
            bool street = args.Contains("-cricketStreet");
            output = Path.GetFullPath(destination >= 0 && destination+1 < args.Length ? args[destination+1] :
                street ? "Recordings/Phase1D" : "Recordings/Phase1C");
            Directory.CreateDirectory(output);
            Application.logMessageReceived += Guard;
            CricketModelChecks.Run(results);
            if (street)
                StreetModelChecks.Run(results);
            if (args.Contains("-cricketChecks"))
            {
                Finish(0);
                yield break;
            }
            capture = args.Contains("-cricketWalkthrough");
            benchmark = args.Contains("-cricketBench");
            if (capture)
                Directory.CreateDirectory(Path.Combine(output,"frames"));
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = benchmark ? 120 : -1;
            if (capture)
                Time.captureFramerate = 60;
            DrivingInput = true;
            foreach (var device in InputSystem.devices.ToArray())
                if (device is Keyboard or Mouse or Touchscreen)
                    InputSystem.DisableDevice(device);
            keyboard = InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            screen = InputSystem.AddDevice<Touchscreen>();
            player = FindFirstObjectByType<CharacterMotor>();
            guide = player.GetComponent<NeighbourhoodGuide>();
            orbit = FindFirstObjectByType<ThirdPersonCamera>();
            if (capture)
            {
                trajectory = File.CreateText(Path.Combine(output,"Ball-trajectories.csv"));
                trajectory.WriteLine("tick,delivery,role,event,seconds,x,y,z,vx,vy,vz,total_bounces,after_contact_bounces");
            }
            if (street)
            {
                yield return RunStreet(args);
                yield break;
            }

            yield return Rest(25);
            yield return Capture("Spawn");
            orbit.SetOrbit(0,12);
            yield return Walk(new Vector2(0,4), 13f, Key.LeftShift);
            yield return Walk(new Vector2(21,3.18f), 9f, Key.LeftShift);
            yield return Rest(12);
            Check(guide.Nearby?.Id == "neem-gali.cricket.street-01","Walk from spawn to the existing school-wall interaction");
            yield return Capture("Prompt");
            Vector3 entered = player.transform.position;
            yield return Keypress(Key.E);
            match = player.GetComponent<CricketSession>();
            Check(match != null && match.Active && !orbit.enabled && !player.enabled && match.HumanBatting,
                "E activates the match and switches from exploration to batting");
            Check(match.Match.Runs == 0 && match.Match.Balls == 0,"Scene starts a fresh batting innings");
            match.BallChanged += OnBall;
            match.DeliveryResolved += OnResolved;
            physicsAtStart = CricketSession.PhysicsTicks;
            poseAtStart = CricketAthlete.PoseTicks;
            using var drawTimer = ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count",1);
            using var triangleTimer = ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count",1);
            yield return RestFor(.74f);
            Check(!Physics.CheckSphere(orbit.transform.position,.09f,1,QueryTriggerInteraction.Ignore),
                "Blended batting camera is clear of world collision");
            yield return Capture("Batting");

            int oldInnings = 0;
            int lastRelease = 0;
            int lastScored = 0;
            int lastContact = 0;
            int lastCameraRole = 0;
            bool aimedByTouch = false;
            bool touchSwung = false;
            bool aimedByKeyboard = false;
            bool paused = false;
            int earlyCount = 0;
            float started = Time.time;
            while (match.State != CricketSession.Phase.Finished && Time.time-started < 80f)
            {
                if (match.Match.Innings == 1 && oldInnings == 0)
                {
                    oldInnings = 1;
                    Check(match.Match.Target == match.Match.FirstInnings+1,"Innings switch sets the chase target from the score");
                }
                if (!match.HumanBatting && lastCameraRole == 0 && match.State == CricketSession.Phase.Ready)
                {
                    lastCameraRole = 1;
                    yield return RestFor(.73f);
                    Check(orbit.transform.position.x < StreetPitch.Bowling.x &&
                          !Physics.CheckSphere(orbit.transform.position,.09f,1,QueryTriggerInteraction.Ignore),
                        "Bowling camera moves to a clear view behind the crease");
                    yield return Capture("Bowling");
                }
                if (match.State == CricketSession.Phase.Ready && !match.HumanBatting)
                {
                    if (!aimedByTouch)
                    {
                        aimedByTouch = true;
                        float prior = match.Controls.Power;
                        yield return Swipe(new Vector2(Screen.width*.42f,Screen.height*.50f),
                            new Vector2(Screen.width*.485f,Screen.height*.59f),11);
                        Check(match.Controls.Aim > .15f && Mathf.Abs(match.Controls.Power-prior) > .06f,
                            "Touch drag updates bowling line and power through Input System");
                        var lens = orbit.GetComponent<Camera>();
                        Vector3 centre = StreetPitch.BounceAim(CricketAthlete.BowlHand(CricketAthlete.ReleaseAge),0,match.Controls.Power);
                        Check(lens.WorldToScreenPoint(match.AimPoint).x > lens.WorldToScreenPoint(centre).x+1f,
                            "Rightward bowling drag moves the actual bounce marker right in the bowling camera");
                    }
                    yield return Keypress(match.Match.Balls % 2 == 0 ? Key.A : Key.D);
                    yield return Keypress(match.Match.Balls % 2 == 0 ? Key.S : Key.W);
                    if (match.Match.Balls == 0)
                    {
                        yield return Tap(CricketHud.Command.Play);
                        Check(match.State == CricketSession.Phase.Windup,"Touch Bowl starts the delivery animation");
                    }
                    else
                        yield return Keypress(Key.Space);
                }
                if (match.HumanBatting && match.State == CricketSession.Phase.Live && match.Releases != lastRelease &&
                    match.Ball.Velocity.x > 1f)
                {
                    if (!aimedByKeyboard)
                    {
                        aimedByKeyboard = true;
                        yield return Keypress(Key.D);
                        Check(match.Controls.Aim > .1f,"Keyboard sets the batting shot direction");
                    }
                    if (match.Releases == 2 && earlyCount == 0 && match.Ball.Position.x < 31f)
                    {
                        earlyCount++;
                        lastRelease = match.Releases;
                        yield return Keypress(Key.Space);
                    }
                    else if (match.Releases == 1 && !touchSwung && match.Ball.Position.x >= 30.4f)
                    {
                        touchSwung = true;
                        lastRelease = match.Releases;
                        int before = match.Swings;
                        yield return Swipe(new Vector2(Screen.width*.44f,Screen.height*.48f),
                            new Vector2(Screen.width*.61f,Screen.height*.55f),6,34.02f);
                        Check(match.Swings == before+1 && match.Controls.Aim > .6f,
                            "Directional batting swipe commits exactly one swing");
                        yield return Keypress(Key.Space);
                        Check(match.Swings == before+1,"Second input cannot create a duplicate swing");
                    }
                    else if (match.Releases != 1 && match.Ball.Position.x >= (match.Releases % 3 == 0 ? 33.82f : 34.02f))
                    {
                        lastRelease = match.Releases;
                        yield return Keypress(Key.Space);
                    }
                }
                if (contacts > lastContact)
                {
                    lastContact = contacts;
                    if (lastContact == 1)
                        yield return Capture("Bat contact");
                }
                if (resolved > lastScored)
                {
                    lastScored = resolved;
                    if (lastScored == 1 || (boundaries > 0 && lastScored == 3))
                        yield return Capture("Score");
                    if (!paused)
                    {
                        paused = true;
                        yield return Tap(CricketHud.Command.Pause);
                        float ballAge = match.Ball.Age;
                        yield return Rest(12);
                        Check(match.Paused && Mathf.Approximately(match.Ball.Age,ballAge),"Touch Pause freezes the match clock and ball simulation");
                        yield return Tap(CricketHud.Command.Primary);
                        Check(!match.Paused,"Touch Resume restores cricket input");
                    }
                }
                if (benchmark && match.State != CricketSession.Phase.Ready && match.State != CricketSession.Phase.Finished)
                    Sample(drawTimer,triangleTimer);
                else
                    priorFrame = 0;
                yield return Frame();
            }
            Check(match.State == CricketSession.Phase.Finished && match.Match.Result != MatchResult.InProgress,
                $"Two-inning match completes through inputs ({match.Match.FirstInnings} to {match.Match.Runs}, {match.Match.Result})");
            Check(resolved == match.Match.Delivery && match.Releases == resolved,
                $"Each animation release led to one legal outcome ({resolved} deliveries)");
            Check(bounced > 0 && contacts > 0 && boundaries > 0 && wickets > 0 && maxReleaseOffset < .24f,
                $"Rendered match logged {bounced} bounces, {contacts} bat contacts, {boundaries} boundaries, {wickets} wicket impacts, maximum measured hand release offset {maxReleaseOffset:F3} m");
            Check(aimedByTouch && touchSwung && lastCameraRole == 1,"Both cricket roles and simulated touch gestures exercised");
            yield return Capture("Result");
            if (benchmark)
                SaveProfile();
            yield return Rest(70);
            yield return Tap(CricketHud.Command.Primary);
            Check(match.Active && match.Match.Delivery == 0 && match.Match.Runs == 0 && match.HumanBatting,
                "Touch Rematch resets score, roles and delivery counter");
            yield return Keypress(Key.Escape);
            yield return Tap(CricketHud.Command.Exit);
            yield return RestFor(.56f);
            Check(!match.Active && player.enabled && orbit.enabled && Vector3.Distance(entered,player.transform.position) < .12f,
                "Touch Exit restores exploration controls, camera and entry position");
            yield return Walk(new Vector2(19,3.2f),4f);
            yield return Capture("Return to Neem Gali");
            yield return Rest(45);
            Finish(0);
        }

        private void OnBall(BallEvent kind,TennisBall ball)
        {
            if (kind == BallEvent.Bounce)
            {
                bounced++;
                maxReleaseOffset = Mathf.Max(maxReleaseOffset,match.LastReleaseError);
            }
            if (kind == BallEvent.Bat) contacts++;
            if (kind == BallEvent.Wicket) wickets++;
            if (kind is BallEvent.Four or BallEvent.Six or BallEvent.WallFour) boundaries++;
            Trace(kind.ToString());
        }

        private void OnResolved(int delivery,DeliveryOutcome outcome,int runs)
        {
            resolved++;
            results.Add($"PLAY  Delivery {delivery}: {outcome}{(runs>0 ? $" ({runs})" : "")}, timing {match.Timing}");
            Trace($"score-{outcome}");
        }

        private void Trace(string tag)
        {
            if (trajectory == null || match == null || match.Match == null)
                return;
            var b = match.Ball;
            trajectory.WriteLine(FormattableString.Invariant(
                $"{tick},{match.Match.Delivery},{(match.HumanBatting?"player-bats":"player-bowls")},{tag},{b.Age:F4},{b.Position.x:F3},{b.Position.y:F3},{b.Position.z:F3},{b.Velocity.x:F3},{b.Velocity.y:F3},{b.Velocity.z:F3},{b.Bounces},{b.ShotBounces}"));
        }

        private void Sample(ProfilerRecorder draw,ProfilerRecorder tris)
        {
            double current = Time.realtimeSinceStartupAsDouble;
            if (priorFrame > 0)
                frameTimes.Add((float)((current-priorFrame)*1000));
            priorFrame = current;
            if (draw.Valid && draw.Count > 0 && tris.Valid && tris.Count > 0)
            {
                draws += draw.LastValue;
                triangles += tris.LastValue;
                renderFrames++;
            }
            allocation = Math.Max(allocation,Profiler.GetTotalAllocatedMemoryLong());
        }

        private void SaveProfile()
        {
            Check(frameTimes.Count > 60 && renderFrames > 60 && draws > 0,"Profile sampled live rendered cricket frames");
            frameTimes.Sort();
            double ms = 1000d / System.Diagnostics.Stopwatch.Frequency;
            double P(float percentile) => frameTimes[Mathf.Clamp(Mathf.CeilToInt(frameTimes.Count*percentile)-1,0,frameTimes.Count-1)];
            File.WriteAllText(Path.Combine(output,"Cricket-performance.txt"),FormattableString.Invariant(
                $"Scope: rendered Neem Gali cricket windup, ball in play, and delivery result\nGPU: {SystemInfo.graphicsDeviceName}\nGraphics API: {SystemInfo.graphicsDeviceType}\nResolution: {Screen.width}x{Screen.height}\nFrame cap: {Application.targetFrameRate}, VSync {QualitySettings.vSyncCount}\nFrames: {frameTimes.Count}\nAverage FPS: {1000/frameTimes.Average():F2}\nP50 frame ms: {P(.50f):F2}\nP95 frame ms: {P(.95f):F2}\nP99 frame ms: {P(.99f):F2}\nMean draw calls: {(double)draws/renderFrames:F2}\nMean triangles: {(double)triangles/renderFrames:F0}\nPeak Unity allocated bytes: {allocation}\nManaged ball solver total ms: {(CricketSession.PhysicsTicks-physicsAtStart)*ms:F3}\nManaged Humanoid cricket IK total ms: {(CricketAthlete.PoseTicks-poseAtStart)*ms:F3}\nSolver and IK totals include active match ready intervals. IK timings measure scripted goal submission and exclude Unity's native Animator evaluation.\n"));
        }

        private IEnumerator Walk(Vector2 destination,float timeout,Key modifier = Key.None)
        {
            float started = Time.time;
            while (Time.time-started <= timeout)
            {
                Vector2 current = new(player.transform.position.x,player.transform.position.z);
                Vector2 delta = destination-current;
                if (delta.magnitude < .28f)
                    break;
                var keys = new List<Key>();
                if (Mathf.Abs(delta.x) > .21f) keys.Add(delta.x < 0 ? Key.A : Key.D);
                if (Mathf.Abs(delta.y) > .21f) keys.Add(delta.y < 0 ? Key.S : Key.W);
                if (modifier != Key.None) keys.Add(modifier);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys.ToArray()));
                yield return Frame();
            }
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return Frame();
            Check(Vector2.Distance(destination,new Vector2(player.transform.position.x,player.transform.position.z)) < .55f,
                $"Walked to x={destination.x:F1}, z={destination.y:F1}");
        }

        private IEnumerator Keypress(Key key)
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
            yield return Frame();
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return Frame();
        }

        private IEnumerator Swipe(Vector2 from,Vector2 to,int frames,float releaseX = -1f)
        {
            int touchId = ++nextTouchId;
            InputSystem.QueueStateEvent(screen,new TouchState {touchId=touchId,phase=TouchPhase.Began,position=from});
            yield return Frame();
            for (int i=1; i<frames; i++)
            {
                InputSystem.QueueStateEvent(screen,new TouchState {touchId=touchId,phase=TouchPhase.Moved,position=Vector2.Lerp(from,to,i/(float)frames)});
                yield return Frame();
            }
            while (releaseX > 0f && match.State == CricketSession.Phase.Live && match.Ball.Position.x < releaseX)
                yield return Frame();
            InputSystem.QueueStateEvent(screen,new TouchState {touchId=touchId,phase=TouchPhase.Ended,position=to});
            yield return Frame();
            yield return Frame();
        }

        private IEnumerator Tap(CricketHud.Command command)
        {
            Vector2 point = match.Hud.Area(command).center;
            point.y = Screen.height-point.y;
            yield return Swipe(point,point,2);
        }

        private IEnumerator Rest(int frames)
        {
            for (int i=0;i<frames;i++)
                yield return Frame();
        }

        private IEnumerator RestFor(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until)
                yield return Frame();
        }

        private IEnumerator Frame()
        {
            yield return null;
            tick++;
            if (capture && tick%5 == 0)
            {
                if (match != null && match.Active)
                    Trace("sample");
                yield return new WaitForEndOfFrame();
                WriteImage(Path.Combine(output,"frames",$"frame_{picture++:D05}.jpg"),false);
            }
        }

        private IEnumerator Capture(string title)
        {
            if (!capture)
                yield break;
            yield return new WaitForEndOfFrame();
            WriteImage(Path.Combine(output,$"Unity-{title}.png"),true);
        }

        private static void WriteImage(string path,bool png)
        {
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(path,png ? image.EncodeToPNG() : image.EncodeToJPG(84)); }
            finally { Destroy(image); }
        }

        private void Check(bool pass,string label) => CricketModelChecks.Require(pass,label,results);

        private void Guard(string condition,string trace,LogType type)
        {
            if (type == LogType.Exception && !finished)
            {
                results.Add(condition);
                results.Add(trace);
                Finish(1);
            }
        }

        private void Finish(int status)
        {
            if (finished) return;
            finished = true;
            trajectory?.Dispose();
            File.WriteAllLines(Path.Combine(output,benchmark?"Profile-checks.txt":"Automated-checks.txt"),results);
            Application.logMessageReceived -= Guard;
            Debug.Log($"Phase 1C verification exits {status}: {output}");
            Application.Quit(status);
        }
    }
}
