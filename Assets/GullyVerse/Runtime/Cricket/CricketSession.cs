using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GullyVerse.Cricket
{
    [DefaultExecutionOrder(30)]
    public sealed class CricketSession : MonoBehaviour
    {
        internal enum Phase { Setup, Ready, Windup, Live, Between, Finished }
        private static readonly ProfilerMarker StepMarker = new("GullyVerse.Cricket.BallSimulation");
        internal static long PhysicsTicks;
        private readonly CricketControls controls = new();
        internal readonly TennisBall Ball = new();
        private NeighbourhoodGuide guide;
        private CharacterInput explorationInput;
        private CharacterMotor motor;
        private CharacterAnimation explorationAnimation;
        private CharacterController capsule;
        private ThirdPersonCamera orbit;
        private CricketCamera view;
        private CricketArt art;
        private CricketAthlete human;
        private CricketAthlete rival;
        private Experiments.AaravLanding explorationLanding;
        private Experiments.AaravWristClearance explorationWrist;
        private bool landingWasEnabled;
        private bool wristWasEnabled;
        private CricketFielders fielders;
        private Vector3 savedPosition;
        private Quaternion savedRotation;
        private Vector3 displayBall;
        private int delivery;
        private float age;
        private float liveClock;
        private float tickDebt;
        private float swingAt;
        private float shotDirection;
        private float shotPower;
        private float lineAtContact;
        private float bowlDirection;
        private float bowlPower;
        private ShotStyle shotStyle;
        private DeliveryLength bowlLength;
        private OpponentProfile opponent;
        private bool firstHuman;
        private float footstep;
        private Vector3 commandedBounce;
        internal const float RunupRelease = .95f;
        private int shownInnings;
        private bool swinging;
        private bool releaseRequested;
        private bool humanBatting;
        private bool paused;
        private ShotTiming timing;
        private string message;
        private CricketHud hud;

        public bool Active { get; private set; }
        public StreetMatch Match { get; private set; }
        internal Phase State { get; private set; }
        internal bool HumanBatting => humanBatting;
        internal int DisplayedInnings => shownInnings;
        internal bool Paused => paused;
        internal bool Legacy { get; private set; }
        internal StreetOptions Draft = StreetOptions.Default;
        internal StreetOptions Settings { get; private set; }
        internal DeliveryLength LiveLength => bowlLength;
        internal ShotStyle LiveShot => shotStyle;
        internal CricketControls Controls => controls;
        internal CricketHud Hud => hud;
        internal Vector3 AimPoint => art.Aim.position;
        internal float HumanTorsoHeight => human.Rig.GetBoneTransform(HumanBodyBones.Head).position.y -
            human.Rig.GetBoneTransform(HumanBodyBones.Hips).position.y;
        internal string Message => message;
        internal ShotTiming Timing => timing;
        internal int Releases { get; private set; }
        internal int Swings { get; private set; }
        internal int FieldedBalls => fielders.Collections;
        internal float LastReleaseError { get; private set; }
        internal event System.Action<BallEvent, TennisBall> BallChanged;
        internal event System.Action<int, DeliveryOutcome, int> DeliveryResolved;
        internal event System.Action<CricketAction> ActionAccepted;
        public event System.Action<StreetDeliveryEvent> DeliveryCommitted;

        public bool Enter(NeighbourhoodGuide owner)
        {
            if (Active)
                return true;
            Animator rig = GetComponentInChildren<Animator>();
            orbit = FindFirstObjectByType<ThirdPersonCamera>();
            if (rig == null || !rig.isHuman || orbit == null)
                return false;
            guide = owner;
            explorationInput = GetComponent<CharacterInput>();
            explorationAnimation = GetComponent<CharacterAnimation>();
            motor = GetComponent<CharacterMotor>();
            capsule = GetComponent<CharacterController>();
            if (explorationInput == null || motor == null || capsule == null || explorationAnimation == null)
                return false;
            savedPosition = transform.position;
            savedRotation = transform.rotation;
            human = rig.GetComponent<CricketAthlete>() ?? rig.gameObject.AddComponent<CricketAthlete>();
            human.Bind(transform);
            explorationLanding = rig.GetComponent<Experiments.AaravLanding>();
            explorationWrist = rig.GetComponent<Experiments.AaravWristClearance>();
            if (explorationLanding != null)
            {
                landingWasEnabled = explorationLanding.enabled;
                explorationLanding.enabled = false;
            }
            if (explorationWrist != null)
            {
                wristWasEnabled = explorationWrist.enabled;
                explorationWrist.enabled = false;
            }
            var staging = new GameObject("School wall cricket activity").transform;
            art = new CricketArt(staging);
            var rivals = Resources.Load<Material>("Cricket/LaneCricket");
            var fielding = Resources.Load<Material>("Cricket/FieldingCricket");
            rival = CreateActor(rig, staging, "Rival captain",rivals);
            fielders = new CricketFielders(new[]
            {
                CreateActor(rig, staging,"Cover",fielding),
                CreateActor(rig, staging,"Mid-on",fielding),
                CreateActor(rig, staging,"Long stop",fielding)
            });
            explorationInput.enabled = explorationAnimation.enabled = motor.enabled = capsule.enabled = orbit.enabled = false;
            view = new CricketCamera(orbit.GetComponent<Camera>());
            hud ??= new CricketHud(this);
            Active = true;
            #if DEVELOPMENT_BUILD || UNITY_EDITOR
            string[] arguments = System.Environment.GetCommandLineArgs();
            Legacy = System.Array.IndexOf(arguments,"-cricketStreet") < 0 &&
                (System.Array.IndexOf(arguments,"-cricketWalkthrough") >= 0 || System.Array.IndexOf(arguments,"-cricketBench") >= 0);
            #endif
            human.Refined = rival.Refined = !Legacy;
            Ball.Refined = !Legacy;
            if (Legacy)
            {
                firstHuman = true;
                Restart();
            }
            else
                OpenSetup();
            return true;
        }

        private CricketAthlete CreateActor(Animator template, Transform parent, string actorName, Material jersey)
        {
            var actorRoot = new GameObject(actorName).transform;
            actorRoot.SetParent(parent,false);
            var rig = Instantiate(template.gameObject,actorRoot).GetComponent<Animator>();
            rig.transform.SetLocalPositionAndRotation(template.transform.localPosition,template.transform.localRotation);
            rig.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var landing = rig.GetComponent<Experiments.AaravLanding>();
            if (landing != null)
                landing.enabled = false;
            var athlete = rig.GetComponent<CricketAthlete>() ?? rig.gameObject.AddComponent<CricketAthlete>();
            athlete.Bind(actorRoot);
            if (jersey != null)
            {
                foreach (var mesh in rig.GetComponentsInChildren<SkinnedMeshRenderer>())
                    mesh.sharedMaterial = jersey;
            }
            return athlete;
        }

        internal void Restart()
        {
            if (!Active)
                return;
            Match = Legacy ? new StreetMatch() : new StreetMatch(Settings,firstHuman);
            Ball.Rules = Settings;
            opponent = new OpponentProfile(Settings.difficulty);
            fielders.BeginMatch();
            art.ShowTerrace(!Legacy && Settings.Terrace);
            paused = false;
            Releases = Swings = 0;
            shownInnings = -1;
            SetInnings();
            NextBall();
        }

        internal void OpenSetup()
        {
            if (paused) TogglePause();
            Match = null;
            State = Phase.Setup;
            humanBatting = true;
            Place(human,true);
            Place(rival,false);
            fielders.Prepare(Draft,false);
            fielders.Reset(true);
            art.ShowTerrace(Draft.Terrace);
            view.RestartBlend();
        }

        internal void StartConfigured()
        {
            if (State != Phase.Setup) return;
            Settings = Draft.Validated();
            firstHuman = Settings.order == BattingOrder.Bat ||
                (Settings.order == BattingOrder.Toss && Random.Range(0,2) == 0);
            Restart();
            if (Settings.order == BattingOrder.Toss)
                message = firstHuman ? "Toss won · Aarav XI bats" : "Lane XI won the toss";
        }

        private void SetInnings()
        {
            shownInnings = Match.Innings;
            humanBatting = Match.HumanBatting;
            Place(human, humanBatting);
            Place(rival, !humanBatting);
            view.RestartBlend();
            controls.Reset();
            var defensiveSettings = Settings;
            if (!humanBatting)
                defensiveSettings.difficulty = StreetDifficulty.Normal;
            fielders.Prepare(defensiveSettings,Legacy);
        }

        private static void Place(CricketAthlete actor, bool batting)
        {
            actor.Origin.SetPositionAndRotation(batting ? StreetPitch.Batting : StreetPitch.Bowling,
                Quaternion.Euler(0,batting ? -24f : 90f,0));
            actor.Role = batting ? CricketAthlete.Pose.Batting : CricketAthlete.Pose.Bowling;
            actor.MoveSpeed = 0f;
            actor.BowlAge = -1f;
            actor.Swing = new BatSwing(-1,0,.66f);
        }

        private void NextBall()
        {
            State = Phase.Ready;
            age = liveClock = tickDebt = 0;
            delivery = 0;
            swinging = false;
            releaseRequested = false;
            timing = ShotTiming.None;
            shotStyle = Legacy ? ShotStyle.Legacy : ShotStyle.Drive;
            message = humanBatting ? "Watch the bowler’s hand" : "Aim the bounce, then bowl";
            Batter.Swing = new BatSwing(-1,controls.Aim,controls.Power,shotStyle);
            Bowler.BowlAge = -1;
            Bowler.Origin.position = StreetPitch.Bowling + (Legacy ? Vector3.zero : Vector3.left*1.28f);
            Bowler.MoveSpeed = 0;
            footstep = 0;
            displayBall = CricketAthlete.BowlHand(-1);
            fielders.Reset(Legacy || Releases == 0);
            Batter.React(CricketAthlete.Reaction.None);
            Bowler.React(CricketAthlete.Reaction.None);
        }

        private CricketAthlete Bowler => humanBatting ? rival : human;
        private CricketAthlete Batter => humanBatting ? human : rival;
        // The bowling camera faces east, so screen-right points toward lower world Z.
        private float PlayerBowlingLine => -controls.Aim;

        private void Windup(CricketAction action)
        {
            delivery = Match.BeginDelivery();
            if (delivery == 0)
                return;
            bowlDirection = action.line;
            bowlPower = action.power;
            bowlLength = action.length;
            age = 0f;
            State = Phase.Windup;
            message = Legacy ? (humanBatting ? "Delivery coming" : "Bowling") : $"{LengthName(bowlLength)} delivery";
        }

        private void Release()
        {
            releaseRequested = false;
            Vector3 point = HandBallPosition();
            LastReleaseError = Vector3.Distance(point,Bowler.RightHand.position);
            commandedBounce = Legacy ? Vector3.zero : StreetPitch.BounceAim(point,bowlDirection,bowlLength);
            Ball.Release(point,StreetPitch.DeliveryVelocity(point,bowlDirection,bowlPower,bowlLength));
            displayBall = point;
            State = Phase.Live;
            liveClock = tickDebt = 0f;
            Releases++;
            message = Legacy ? (humanBatting ? "Time your swing" : "Ball in play") :
                $"{LengthName(bowlLength)} · {(Ball.Velocity.x >= 18f ? "Quick" : Ball.Velocity.x < 14f ? "Slow" : "Medium")}";
        }

        private Vector3 HandBallPosition() =>
            Bowler.RightHand.position + new Vector3(.027f,.018f,0f);

        private void Swing(CricketAction action)
        {
            swinging = true;
            swingAt = liveClock;
            shotDirection = action.line;
            shotPower = action.power;
            shotStyle = action.shot;
            lineAtContact = Ball.Position.z+(StreetPitch.StrikeX-Ball.Position.x)*
                Ball.Velocity.z/Mathf.Max(5f,Ball.Velocity.x)-StreetPitch.CentreZ;
            Swings++;
        }

        internal bool Submit(CricketAction action,bool humanActor)
        {
            if (!Active || paused || Match == null)
                return false;
            if (State == Phase.Ready && humanActor != humanBatting &&
                action.ValidFor(Match.Delivery+1,CricketActionKind.Bowl))
                Windup(action);
            else if (State == Phase.Live && humanActor == humanBatting && !swinging && !Ball.Hit &&
                action.ValidFor(delivery,CricketActionKind.Swing))
                Swing(action);
            else
                return false;
            ActionAccepted?.Invoke(action);
            return true;
        }

        internal void Action()
        {
            if (paused)
                return;
            if (State == Phase.Ready && !humanBatting)
                Submit(new CricketAction { delivery = Match.Delivery+1, kind = CricketActionKind.Bowl,
                    line = PlayerBowlingLine, power = controls.Power, length = Legacy ? DeliveryLength.Legacy : controls.Length },true);
            else if (State == Phase.Live && humanBatting)
                Submit(new CricketAction { delivery = delivery, kind = CricketActionKind.Swing,
                    line = controls.Aim, power = controls.Power, shot = Legacy ? ShotStyle.Legacy : controls.Shot },true);
        }

        internal void TogglePause()
        {
            paused = !paused;
            if (human != null)
            {
                foreach (var animator in art.Bat.parent.GetComponentsInChildren<Animator>())
                    animator.speed = paused ? 0f : 1f;
                human.Rig.speed = paused ? 0f : 1f;
            }
        }

        private void Update()
        {
            if (!Active)
                return;
            hud.ReadTouchButtons();
            if (!Active)
                return;
            var keyboard = Keyboard.current;
            if (State == Phase.Setup)
            {
                if (keyboard?.enterKey.wasPressedThisFrame == true) StartConfigured();
                else if (keyboard?.escapeKey.wasPressedThisFrame == true) Exit();
                return;
            }
            var input = controls.Read(humanBatting, !paused && State != Phase.Finished,
                hud.ActionArea, hud.GestureArea);
            if (input.pause)
                TogglePause();
            if ((paused || State == Phase.Finished) && keyboard?.backspaceKey.wasPressedThisFrame == true)
            {
                Exit();
                return;
            }
            if (State == Phase.Finished && keyboard?.enterKey.wasPressedThisFrame == true)
            {
                if (paused)
                    TogglePause();
                Restart();
            }
            if (paused)
                return;
            if (input.act)
                Action();
            float dt = Mathf.Min(Time.deltaTime,.08f);
            age += dt;
            if (State == Phase.Ready && humanBatting && age >= 1.35f)
                Submit(Legacy ? LegacyBowl() : opponent.Bowl(Match.Delivery+1),false);
            if (State == Phase.Ready || State == Phase.Windup)
                fielders.ReturnToSpots(dt);
            if (State == Phase.Windup)
            {
                float releaseAge = Legacy ? CricketAthlete.ReleaseAge : RunupRelease;
                Bowler.BowlAge = age * CricketAthlete.ReleaseAge/releaseAge;
                if (!Legacy)
                    UpdateRunup();
                displayBall = HandBallPosition();
                if (age >= releaseAge)
                    releaseRequested = true;
            }
            else if (State == Phase.Live)
            {
                PlayBall(dt);
                if (!Legacy && State == Phase.Live && fielders.IsRunning && age >= footstep+.32f)
                {
                    footstep = age;
                    art.Footstep();
                }
            }
            else if (State == Phase.Between)
                BetweenBalls(dt);
            if (State == Phase.Live || State == Phase.Between)
                Bowler.BowlAge = Mathf.Min(.92f, Bowler.BowlAge+dt);
            Batter.Track = displayBall;
            Bowler.Track = StreetPitch.Batting + Vector3.up*.72f;
        }

        private CricketAction LegacyBowl()
        {
            int next = Match.Delivery+1;
            return new CricketAction { delivery=next, kind=CricketActionKind.Bowl,
                line=next%3==0 ? .52f : next%3==1 ? .12f : -.30f, power=.49f+((next-1)%3)*.12f };
        }

        private void UpdateRunup()
        {
            float progress = Mathf.SmoothStep(0,1,Mathf.InverseLerp(0f,.79f,age));
            Bowler.Origin.position = StreetPitch.Bowling + Vector3.left*(1.28f*(1f-progress));
            Bowler.MoveSpeed = age < .79f ? 2.5f * Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/.95f)) : 0f;
            if (age >= footstep+.26f && age < .84f)
            {
                footstep = age;
                art.Footstep();
            }
        }

        private void PlayBall(float dt)
        {
            tickDebt += dt;
            while (tickDebt >= TennisBall.StepSize && State == Phase.Live)
            {
                tickDebt -= TennisBall.StepSize;
                liveClock += TennisBall.StepSize;
                if (!humanBatting && !swinging && Ball.Velocity.x > 0f && Ball.Bounces > 0)
                {
                    float anticipation = Legacy ? (delivery % 3 == 0 ? .108f : .17f) : opponent.Anticipation(delivery);
                    if ((StreetPitch.StrikeX-Ball.Position.x)/Ball.Velocity.x < anticipation)
                        Submit(Legacy ? new CricketAction { delivery=delivery, kind=CricketActionKind.Swing,
                            line=delivery%2==0 ? -.72f : .53f, power=delivery%3==0 ? .49f : .86f } :
                            opponent.Bat(delivery,Match.Target-Match.Runs,Match.Overs*6-Match.Balls),false);
                }
                var swing = new BatSwing(swinging ? liveClock-swingAt : -1f,shotDirection,shotPower,shotStyle,lineAtContact);
                if (swinging)
                    Batter.Swing = swing;
                BallEvent result = Advance(swing);
                displayBall = Ball.Position;
                if (result != BallEvent.None)
                {
                    art.Sound(result);
                    BallChanged?.Invoke(result,Ball);
                }
                switch (result)
                {
                    case BallEvent.Bounce when !Legacy && !humanBatting && !Ball.Hit && Ball.Bounces == 1:
                        float error = Vector2.Distance(new Vector2(commandedBounce.x,commandedBounce.z),
                            new Vector2(Ball.Position.x,Ball.Position.z));
                        message = error < .18f ? $"{LengthName(bowlLength)} · on the mark" : $"{LengthName(bowlLength)} · {error:F1} m off mark";
                        break;
                    case BallEvent.Bat:
                        timing = swing.Timing;
                        message = "Clean contact";
                        break;
                    case BallEvent.Wicket: Resolve(DeliveryOutcome.Bowled); break;
                    case BallEvent.Four: Resolve(DeliveryOutcome.Four); break;
                    case BallEvent.Six: Resolve(DeliveryOutcome.Six); break;
                    case BallEvent.WallFour: Resolve(DeliveryOutcome.WallFour); break;
                    case BallEvent.House: Resolve(DeliveryOutcome.HouseOut); break;
                    case BallEvent.Roof: Resolve(DeliveryOutcome.RoofDead); break;
                }
                if (State != Phase.Live)
                    break;
                if (fielders.Field(Ball,TennisBall.StepSize,out DeliveryOutcome outcome,out int runs))
                    Resolve(outcome,runs);
                else if (!Ball.Hit && (Ball.Position.x > 39.4f || Ball.Age > 2.8f))
                    Resolve(DeliveryOutcome.Dot);
                else if (Ball.Hit && Ball.ShotAge > 4.2f)
                {
                    runs = Mathf.Clamp(Mathf.FloorToInt(Ball.ShotDistance/5f),0,3);
                    Resolve(runs > 0 ? DeliveryOutcome.Runs : DeliveryOutcome.Dot,runs);
                }
            }
        }

        private BallEvent Advance(BatSwing swing)
        {
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            BallEvent result;
            using (StepMarker.Auto())
                result = Ball.Step(TennisBall.StepSize,swing);
            PhysicsTicks += System.Diagnostics.Stopwatch.GetTimestamp() - start;
            return result;
        }

        private void Resolve(DeliveryOutcome outcome, int runs = 0)
        {
            int innings = Match.Innings;
            int previousRuns = Match.Runs;
            if (!Match.Resolve(delivery,outcome,runs))
                return;
            if (timing == ShotTiming.None && swinging)
            {
                float elapsed = liveClock - swingAt;
                timing = elapsed > .36f ? ShotTiming.TooEarly :
                    elapsed < .11f ? ShotTiming.Late : ShotTiming.Miss;
            }
            message = outcome switch
            {
                DeliveryOutcome.Bowled => "Bowled!",
                DeliveryOutcome.Caught => "Caught!",
                DeliveryOutcome.OneTip => "One tip, one hand!",
                DeliveryOutcome.HouseOut => "House on the full · out",
                DeliveryOutcome.RoofDead => "Stranded on the roof · dead ball",
                DeliveryOutcome.WallFour => "School wall · four!",
                DeliveryOutcome.Four => "Four!",
                DeliveryOutcome.Six => "Six!",
                DeliveryOutcome.Runs => runs == 1 ? "1 run" : $"{runs} runs",
                _ => "Dot ball"
            };
            State = Phase.Between;
            age = tickDebt = 0f;
            if (!Legacy)
            {
                art.Result(outcome);
                if (outcome is DeliveryOutcome.Bowled or DeliveryOutcome.Caught or DeliveryOutcome.OneTip or DeliveryOutcome.HouseOut)
                {
                    Bowler.React(CricketAthlete.Reaction.Celebrate);
                    Batter.React(CricketAthlete.Reaction.Disappointed);
                }
            }
            DeliveryResolved?.Invoke(delivery,outcome,runs);
            DeliveryCommitted?.Invoke(new StreetDeliveryEvent
            {
                delivery = delivery, outcome = outcome,
                awardedRuns = (innings == Match.Innings ? Match.Runs : Match.FirstInnings)-previousRuns,
                simulationTick = Mathf.RoundToInt(Ball.Age/TennisBall.StepSize), score = Match.Snapshot()
            });
        }

        private void BetweenBalls(float dt)
        {
            if (swinging)
                Batter.Swing = new BatSwing(Mathf.Min(.52f,Batter.Swing.Age+dt),shotDirection,shotPower,shotStyle,lineAtContact);
            if (fielders.ReturnBall(dt,out var returned))
                displayBall = returned;
            else
            {
                tickDebt += dt;
                while (tickDebt >= TennisBall.StepSize)
                {
                    tickDebt -= TennisBall.StepSize;
                    var result = Advance(default);
                    if (result == BallEvent.Wall)
                    {
                        if (!Legacy) art.Sound(result);
                        BallChanged?.Invoke(result,Ball);
                    }
                }
                displayBall = Ball.Position;
            }
            if (age < 1.62f)
                return;
            if (Match.Result != MatchResult.InProgress)
            {
                State = Phase.Finished;
                if (!Legacy && Match.Result != MatchResult.Tied)
                {
                    (Match.Result == MatchResult.Won ? human : rival).React(CricketAthlete.Reaction.Celebrate);
                    (Match.Result == MatchResult.Won ? rival : human).React(CricketAthlete.Reaction.Disappointed);
                }
            }
            else
            {
                bool changed = shownInnings != Match.Innings;
                if (changed)
                    SetInnings();
                NextBall();
                if (changed)
                    message = humanBatting ? $"Aarav XI needs {Match.Target}" : $"Lane XI needs {Match.Target}";
            }
        }

        private void LateUpdate()
        {
            if (!Active)
                return;
            if (releaseRequested && !paused)
                Release();
            Batter.Swing.Pose(out Vector3 grip,out Vector3 tip);
            if (!Legacy)
                Batter.HeldBat(ref grip,ref tip);
            art.Bat.SetPositionAndRotation(grip,Quaternion.FromToRotation(Vector3.up,tip-grip));
            bool showBall = State != Phase.Finished && State != Phase.Setup;
            art.Bat.gameObject.SetActive(State != Phase.Finished && (Legacy || !Batter.IsReacting));
            art.Ball.gameObject.SetActive(showBall);
            art.Shadow.gameObject.SetActive(showBall);
            art.Ball.position = State == Phase.Ready || State == Phase.Windup
                ? HandBallPosition() : displayBall;
            if (!paused)
                art.Ball.Rotate(120f*Time.deltaTime,440f*Time.deltaTime,0f);
            art.Shadow.position = new Vector3(displayBall.x,StreetPitch.Floor+.005f,displayBall.z);
            art.Aim.gameObject.SetActive(!humanBatting && State == Phase.Ready);
            var hand = CricketAthlete.BowlHand(CricketAthlete.ReleaseAge);
            art.Aim.position = Legacy ? StreetPitch.BounceAim(hand,PlayerBowlingLine,controls.Power) :
                StreetPitch.BounceAim(hand,PlayerBowlingLine,controls.Length);
            bool lowMotion = State == Phase.Setup ? Draft.reducedMotion : Settings.reducedMotion;
            view.Place(humanBatting,Ball,State == Phase.Live || State == Phase.Between,paused ? 0f : Time.deltaTime,!Legacy,lowMotion);
        }

        internal static string LengthName(DeliveryLength length) => length == DeliveryLength.Good ? "Good length" : length.ToString();

        private void OnGUI()
        {
            if (Active)
                hud.Draw();
        }

        internal void Exit()
        {
            if (!Active)
                return;
            Active = false;
            if (paused)
                TogglePause();
            art.Dispose();
            human.Role = CricketAthlete.Pose.Free;
            if (explorationLanding != null)
                explorationLanding.enabled = landingWasEnabled;
            if (explorationWrist != null)
                explorationWrist.enabled = wristWasEnabled;
            transform.SetPositionAndRotation(savedPosition,savedRotation);
            motor.ResetAfterActivity();
            capsule.enabled = motor.enabled = explorationInput.enabled = explorationAnimation.enabled = true;
            view.RestoreLens();
            orbit.BlendFromActivity();
            orbit.enabled = true;
            guide.CloseActivity();
        }
    }
}
