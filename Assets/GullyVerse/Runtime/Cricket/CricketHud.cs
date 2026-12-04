using UnityEngine;
using UnityEngine.InputSystem;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace GullyVerse.Cricket
{
    internal sealed class CricketHud
    {
        internal enum Command { None, Pause, Play, Primary, Exit, Setup, Overs, Wickets, Rules, Difficulty, Order, Motion, One, Two, Three }
        private readonly CricketSession match;
        private static readonly Color Paper = new(.052f,.113f,.116f,.95f);
        private static readonly Color Trim = new(.99f,.78f,.39f);
        private GUIStyle title;
        private GUIStyle text;
        private GUIStyle heading;
        private GUIStyle button;
        private GUIStyle strongButton;
        private float lastScale;
        private int finger = -1;
        private Command held;

        public CricketHud(CricketSession match) => this.match = match;

        private static Rect Safe
        {
            get
            {
                var safe = Screen.safeArea;
                return new Rect(safe.xMin,Screen.height-safe.yMax,safe.width,safe.height);
            }
        }

        private static float Scale => Mathf.Clamp(Mathf.Min(Safe.width/820f,Safe.height/460f),.70f,1.6f);
        public Rect ActionArea => new(Safe.xMax-140*Scale,Safe.yMax-63*Scale,122*Scale,45*Scale);
        public Rect GestureArea => new(Safe.x+10*Scale,Safe.y+95*Scale,Safe.width-20*Scale,
            match.Legacy ? Safe.height-105*Scale : Safe.height-170*Scale);
        private static Rect MenuPanel => new(Safe.center.x-163*Scale,Safe.center.y-105*Scale,326*Scale,210*Scale);
        private static Rect SetupPanel => new(Safe.center.x-181*Scale,Safe.center.y-163*Scale,362*Scale,326*Scale);
        private bool MenuVisible => match.Paused || match.State == CricketSession.Phase.Finished;
        private bool Selecting => match.State == CricketSession.Phase.Setup;
        internal Rect Area(Command command) => command switch
        {
            Command.Pause => new Rect(Safe.xMax-88*Scale,Safe.y+14*Scale,72*Scale,32*Scale),
            Command.Play => ActionArea,
            Command.Primary => Selecting ? SetupRect(16,261,330) : new Rect(MenuPanel.x+16*Scale,MenuPanel.y+86*Scale,294*Scale,38*Scale),
            Command.Exit => Selecting ? SetupRect(16,301,330,21) : new Rect(MenuPanel.x+16*Scale,MenuPanel.y+135*Scale,294*Scale,37*Scale),
            Command.Setup => new Rect(MenuPanel.x+16*Scale,MenuPanel.y+177*Scale,294*Scale,26*Scale),
            Command.Overs => SetupRect(16,63,160),
            Command.Wickets => SetupRect(186,63,160),
            Command.Difficulty => SetupRect(16,106,160),
            Command.Order => SetupRect(186,106,160),
            Command.Rules => SetupRect(16,149,160),
            Command.Motion => SetupRect(186,149,160),
            Command.One => Choice(0),
            Command.Two => Choice(1),
            Command.Three => Choice(2),
            _ => default
        };

        private static Rect SetupRect(float x,float y,float width,float height = 34) =>
            new(SetupPanel.x+x*Scale,SetupPanel.y+y*Scale,width*Scale,height*Scale);

        private static Rect Choice(int index) => new(Safe.center.x+(-141+index*95)*Scale,Safe.yMax-48*Scale,90*Scale,29*Scale);

        public void ReadTouchButtons()
        {
            var screen = Touchscreen.current;
            if (screen == null)
                return;
            foreach (var touch in screen.touches)
            {
                TouchPhase phase = touch.phase.ReadValue();
                if (phase is not (TouchPhase.Began or TouchPhase.Ended or TouchPhase.Canceled))
                    continue;
                Vector2 point = touch.position.ReadValue();
                point.y = Screen.height - point.y;
                int id = touch.touchId.ReadValue();
                if (phase == TouchPhase.Began && finger < 0)
                {
                    held = At(point);
                    if (held != Command.None)
                        finger = id;
                }
                else if (id == finger && phase is TouchPhase.Ended or TouchPhase.Canceled)
                {
                    Command chosen = held;
                    finger = -1;
                    held = Command.None;
                    if (phase == TouchPhase.Ended && At(point) == chosen)
                        Execute(chosen);
                }
            }
        }

        private Command At(Vector2 point)
        {
            if (Selecting)
            {
                for (Command command=Command.Overs; command <= Command.Motion; command++)
                    if (Area(command).Contains(point))
                        return command;
                if (Area(Command.Primary).Contains(point)) return Command.Primary;
                return Area(Command.Exit).Contains(point) ? Command.Exit : Command.None;
            }
            if (Area(Command.Pause).Contains(point))
                return Command.Pause;
            if (!MenuVisible)
            {
                if (!match.Legacy)
                {
                    for (Command command=Command.One; command <= Command.Three; command++)
                        if (Area(command).Contains(point))
                            return command;
                }
                return Area(Command.Play).Contains(point) ? Command.Play : Command.None;
            }
            if (Area(Command.Primary).Contains(point))
                return Command.Primary;
            if (!match.Legacy && match.State == CricketSession.Phase.Finished && Area(Command.Setup).Contains(point))
                return Command.Setup;
            return Area(Command.Exit).Contains(point) ? Command.Exit : Command.None;
        }

        private void Execute(Command command)
        {
            switch (command)
            {
                case Command.Pause: match.TogglePause(); break;
                case Command.Play: match.Action(); break;
                case Command.Primary:
                    if (Selecting)
                    {
                        match.StartConfigured();
                        break;
                    }
                    if (match.Paused)
                        match.TogglePause();
                    if (match.State == CricketSession.Phase.Finished)
                        match.Restart();
                    break;
                case Command.Exit: match.Exit(); break;
                case Command.Setup: match.OpenSetup(); break;
                case Command.Overs: match.Draft.overs = match.Draft.overs % 5 + 1; break;
                case Command.Wickets: match.Draft.wickets = match.Draft.wickets % 5 + 1; break;
                case Command.Rules: match.Draft.rules = (StreetPreset)(((int)match.Draft.rules+1)%3); break;
                case Command.Difficulty: match.Draft.difficulty = (StreetDifficulty)(((int)match.Draft.difficulty+1)%3); break;
                case Command.Order: match.Draft.order = (BattingOrder)(((int)match.Draft.order+1)%3); break;
                case Command.Motion: match.Draft.reducedMotion = !match.Draft.reducedMotion; break;
                case Command.One:
                case Command.Two:
                case Command.Three:
                    match.Controls.SetChoice(match.HumanBatting,(int)command-(int)Command.One+1);
                    break;
            }
        }

        private void Button(Command command,string label,GUIStyle style)
        {
            Rect rect = Area(command);
            if (Application.isMobilePlatform || CricketEvidence.DrivingInput)
                GUI.Box(rect,label,style);
            else if (GUI.Button(rect,label,style))
                Execute(command);
        }

        public void Draw()
        {
            Style();
            if (Selecting)
            {
                DrawSetup();
                return;
            }
            Rect safe = Safe;
            float s = Scale;
            StreetMatch score = match.Match;
            bool closingFirst = match.DisplayedInnings == 0 && score.Innings == 1;
            int innings = closingFirst ? 0 : score.Innings;
            int balls = closingFirst ? score.FirstBalls : score.Balls;
            int runs = closingFirst ? score.FirstInnings : score.Runs;
            int wickets = closingFirst ? score.FirstWickets : score.Wickets;
            var scoreboard = new Rect(safe.x+15*s,safe.y+14*s,230*s,84*s);
            Box(scoreboard,Paper);
            Box(new Rect(scoreboard.x,scoreboard.y,4*s,scoreboard.height),Trim);
            bool aarav = innings == 0 ? score.FirstHuman : !score.FirstHuman;
            Label(scoreboard,9,5,211,20,aarav ? "NEEM GALI   /   AARAV XI" : "NEEM GALI   /   LANE XI",text);
            Label(scoreboard,9,24,211,29,$"{runs}/{wickets}    ·    {balls/6}.{balls%6} ov",title);
            string remaining = $"{Mathf.Max(0,score.Overs*6-balls)} balls left";
            string target = innings == 0 ? "" : (score.Target-runs > 0 ? $"   ·   Need {score.Target-runs}" : "   ·   Target reached");
            Label(scoreboard,9,53,218,24,remaining+target,text);
            Button(Command.Pause,"Pause",button);

            if (match.Paused || match.State == CricketSession.Phase.Finished)
            {
                DrawMenu(s);
                return;
            }
            var hint = new Rect(safe.center.x-159*s,match.Legacy ? safe.yMax-92*s : safe.y+14*s,318*s,67*s);
            Box(hint,Paper);
            string timing = match.Timing == ShotTiming.None ? "" : $"   ·   {TimingLabel(match.Timing)}";
            Label(hint,9,4,299,25,match.Message + (match.HumanBatting ? timing : ""),heading);
            bool touch = Application.isMobilePlatform || match.Controls.TouchSeen;
            if (match.HumanBatting)
            {
                if (match.State == CricketSession.Phase.Live && !match.Ball.Hit)
                    DrawTiming(new Rect(hint.x+10*s,hint.y+34*s,hint.width-20*s,8*s));
                Label(hint,9,44,299,21,touch ? "Swipe to place and swing" : "A / D aim   ·   Space swing   ·   1–3 shot",text);
            }
            else
            {
                Label(hint,9,28,265,21,$"Line {Line(match.Controls.Aim)}   ·   Power {Mathf.RoundToInt(match.Controls.Power*100)}%",text);
                Label(hint,9,47,299,20,touch ? "Drag for line and pace" : "A / D line   ·   W / S pace   ·   1–3 length",text);
            }
            if (!match.Legacy) DrawChoices();
            Button(Command.Play,match.HumanBatting ? "Swing" : "Bowl",strongButton);
            var role = new Rect(safe.x+15*s,safe.yMax-45*s,129*s,27*s);
            Box(role,Paper);
            Label(role,7,0,121,26,match.HumanBatting ? $"Batting · {Line(match.Controls.Aim)}" : "Bowling",heading);
        }

        private void DrawSetup()
        {
            Rect panel = SetupPanel;
            Box(panel,Paper);
            Box(new Rect(panel.x,panel.y,panel.width,4*Scale),Trim);
            Label(panel,16,10,330,37,"Gully Cricket",title);
            Label(panel,16,43,330,17,"SCHOOL WALL PITCH  ·  NEEM GALI",text);
            StreetOptions options = match.Draft;
            Button(Command.Overs,$"Overs  ·  {options.overs}",button);
            Button(Command.Wickets,$"Wickets  ·  {options.wickets}",button);
            Button(Command.Difficulty,options.difficulty.ToString(),button);
            Button(Command.Order,options.order == BattingOrder.Toss ? "Coin toss" : $"{options.order} first",button);
            Button(Command.Rules,$"{options.rules} rules",button);
            Button(Command.Motion,options.reducedMotion ? "Reduced motion" : "Ball follow",button);
            string line = options.rules switch
            {
                StreetPreset.Classic => "One tip, one hand · school wall = four",
                StreetPreset.Terrace => "House on the full = out · on roof = dead ball",
                _ => "Standard catches · chalk line boundaries"
            };
            Label(panel,16,193,334,23,line,heading);
            string detail = options.Terrace ? "Also classic rules · last batter gets one extra wicket" :
                "Brick wickets · up to three automatic runs on retrieval";
            Label(panel,16,221,334,23,detail,text);
            Button(Command.Primary,"Start match",strongButton);
            Button(Command.Exit,"Back to Neem Gali",button);
        }

        private void DrawChoices()
        {
            int choice = match.HumanBatting ? (int)match.Controls.Shot : (int)match.Controls.Length;
            Button(Command.One,match.HumanBatting ? "Defend" : "Full",choice == 1 ? strongButton : button);
            Button(Command.Two,match.HumanBatting ? "Drive" : "Good",choice == 2 ? strongButton : button);
            Button(Command.Three,match.HumanBatting ? "Loft" : "Short",choice == 3 ? strongButton : button);
        }

        private void DrawTiming(Rect strip)
        {
            Box(strip,new Color(.16f,.25f,.24f));
            Box(new Rect(strip.x+strip.width*.80f,strip.y,strip.width*.10f,strip.height),new Color(.33f,.67f,.43f));
            float time = (StreetPitch.StrikeX-match.Ball.Position.x)/Mathf.Max(1,match.Ball.Velocity.x);
            float point = Mathf.Clamp01(1f-time/.98f);
            Box(new Rect(strip.x+point*(strip.width-3*Scale),strip.y-2*Scale,3*Scale,strip.height+4*Scale),Trim);
        }

        private void DrawMenu(float s)
        {
            Rect panel = MenuPanel;
            Box(panel,Paper);
            Box(new Rect(panel.x,panel.y,panel.width,4*s),Trim);
            bool done = match.State == CricketSession.Phase.Finished;
            string headline = !done ? "Match paused" : match.Match.Result switch
            {
                MatchResult.Won => "Aarav XI wins",
                MatchResult.Lost => "Lane XI wins",
                _ => "Match tied"
            };
            Label(panel,16,9,292,36,headline,title);
            if (done)
            {
                var score = match.Match;
                string first = $"{score.FirstInnings}/{score.FirstWickets}";
                string second = $"{score.Runs}/{score.Wickets}";
                Label(panel,16,48,296,24,$"Aarav XI {(score.FirstHuman?first:second)}   ·   Lane XI {(score.FirstHuman?second:first)}",text);
            }
            Button(Command.Primary,done ? "Rematch" : "Resume",strongButton);
            Button(Command.Exit,"Return to Neem Gali",button);
            if (done && !match.Legacy) Button(Command.Setup,"Match settings",button);
        }

        private void Style()
        {
            float s = Scale;
            if (title != null && Mathf.Approximately(s,lastScale))
                return;
            lastScale = s;
            title = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(22*s),fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft };
            heading = new GUIStyle(title) { fontSize = Mathf.RoundToInt(14*s) };
            text = new GUIStyle(title) { fontSize = Mathf.RoundToInt(12*s),fontStyle = FontStyle.Normal };
            button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(14*s),fontStyle=FontStyle.Bold };
            strongButton = new GUIStyle(button);
            strongButton.normal.textColor = Trim;
        }

        private static string TimingLabel(ShotTiming shot) => shot == ShotTiming.TooEarly ? "Too early" : shot.ToString();
        private static string Line(float aim) => aim < -.12f ? "left" : aim > .12f ? "right" : "centre";

        private static void Label(Rect origin,float x,float y,float width,float height,string value,GUIStyle style)
        {
            float s=Scale;
            GUI.Label(new Rect(origin.x+x*s,origin.y+y*s,width*s,height*s),value,style);
        }

        private static void Box(Rect rect,Color color)
        {
            var previous=GUI.color;
            GUI.color=color;
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color=previous;
        }
    }
}
