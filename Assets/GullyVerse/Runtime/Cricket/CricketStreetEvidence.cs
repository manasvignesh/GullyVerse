using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GullyVerse.Cricket
{
    internal sealed partial class CricketEvidence
    {
        private readonly HashSet<ShotStyle> testedShots = new();
        private readonly HashSet<ShotStyle> connectedShots = new();
        private readonly HashSet<DeliveryLength> testedLengths = new();
        private int streetDecisions, pickups, commits;
        private bool orderedCommits = true;
        private bool rulePhoto, wicketPhoto, pickupPhoto;
        private int capturedContact;

        private IEnumerator RunStreet(string[] args)
        {
            bool terrace = Array.IndexOf(args,"-streetVariant") >= 0;
            bool beginner = Array.IndexOf(args,"-streetBeginner") >= 0;
            yield return Rest(25);
            yield return Capture("Spawn");
            orbit.SetOrbit(0,12);
            if (benchmark)
            {
                var controller = player.GetComponent<CharacterController>();
                controller.enabled = false;
                player.transform.position = new Vector3(21f,.08f,3.18f);
                controller.enabled = true;
            }
            else
            {
                yield return Walk(new Vector2(0,4),14f,Key.LeftShift);
                yield return Walk(new Vector2(21,3.18f),9f,Key.LeftShift);
            }
            yield return Rest(12);
            Check(guide.Nearby?.Id == "neem-gali.cricket.street-01","Exploration still reaches the existing cricket site");
            yield return Capture("Prompt");
            Vector3 entered = player.transform.position;
            yield return Keypress(Key.E);
            match = player.GetComponent<CricketSession>();
            Check(match != null && match.Active && match.State == CricketSession.Phase.Setup && !player.enabled,
                "Pitch interaction opens match setup in the neighbourhood scene");
            if (terrace || beginner)
            {
                yield return Tap(CricketHud.Command.Rules);
                yield return Tap(CricketHud.Command.Difficulty);
            }
            if (terrace)
            {
                yield return Tap(CricketHud.Command.Overs);
                yield return Tap(CricketHud.Command.Order);
                yield return Tap(CricketHud.Command.Motion);
            }
            if (beginner)
            {
                yield return Tap(CricketHud.Command.Rules);
                yield return Tap(CricketHud.Command.Difficulty);
                yield return Tap(CricketHud.Command.Wickets);
            }
            yield return RestFor(.64f);
            yield return Capture("Match setup");
            yield return Tap(CricketHud.Command.Primary);
            Check(match.Match != null && match.Match.Innings == 0 && match.HumanBatting != terrace &&
                match.Settings.rules == (terrace ? StreetPreset.Terrace : beginner ? StreetPreset.Chalk : StreetPreset.Classic) &&
                match.Settings.difficulty == (terrace ? StreetDifficulty.Expert : beginner ? StreetDifficulty.Beginner : StreetDifficulty.Normal),
                $"Setup starts {match.Settings.rules}/{match.Settings.difficulty} in the selected batting order");
            if (terrace)
                Check(match.Match.Overs == 2 && match.Match.WicketLimit == match.Settings.wickets+1 && match.Settings.reducedMotion,
                    "Two-over Terrace match enables last-batter wicket and fixed ball camera");
            var start = match.Match.Snapshot();
            match.BallChanged += OnBall;
            match.BallChanged += WatchStreetContact;
            match.DeliveryResolved += OnResolved;
            match.DeliveryResolved += WatchStreetRuling;
            match.ActionAccepted += WatchAction;
            match.DeliveryCommitted += value =>
            {
                commits++;
                orderedCommits &= value.delivery == commits && value.score.delivery == commits &&
                    !value.score.deliveryOpen && value.awardedRuns >= 0 && value.awardedRuns <= 6;
            };
            physicsAtStart = CricketSession.PhysicsTicks;
            poseAtStart = CricketAthlete.PoseTicks;
            using var drawTimer = ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count",1);
            using var triangleTimer = ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count",1);
            int readyId = -1;
            int swung = -1;
            int lastInning = 0;
            bool rolesBatted = false, rolesBowled = false, marker = false, invalid = false, pausedOnce = false;
            var picturedShots = new HashSet<ShotStyle>();
            var picturedLengths = new HashSet<DeliveryLength>();
            float begin = Time.time;
            while (match.State != CricketSession.Phase.Finished && Time.time-begin < 150f)
            {
                if (match.Match.Innings != lastInning)
                {
                    lastInning = match.Match.Innings;
                    Check(match.Match.Target == match.Match.FirstInnings+1,"Street chase tracks the target correctly");
                }
                int pending = match.Match.Delivery+1;
                if (match.State == CricketSession.Phase.Ready && readyId != pending)
                {
                    readyId = pending;
                    int ball = match.Match.Balls;
                    if (match.HumanBatting)
                    {
                        if (!rolesBatted)
                        {
                            rolesBatted = true;
                            yield return RestFor(.59f);
                            Check(match.HumanTorsoHeight > .25f,"Aarav remains upright in the batting stance after Humanoid IK");
                            yield return Capture("Batting camera");
                        }
                        ShotStyle desired = ball%4 == 0 ? ShotStyle.Defend : ball%4 == 1 ? ShotStyle.Drive : ShotStyle.Loft;
                        yield return Tap(desired == ShotStyle.Defend ? CricketHud.Command.One :
                            desired == ShotStyle.Drive ? CricketHud.Command.Two : CricketHud.Command.Three);
                        float target = desired == ShotStyle.Loft ? (terrace ? -1f : .84f) : desired == ShotStyle.Drive ? .42f : 0f;
                        yield return SetLine(target);
                        if (desired == ShotStyle.Loft)
                        {
                            yield return Keypress(Key.W);
                            yield return Keypress(Key.W);
                        }
                    }
                    else
                    {
                        if (!rolesBowled)
                        {
                            rolesBowled = true;
                            yield return RestFor(.72f);
                            yield return Capture("Bowling camera");
                        }
                        var choice = (CricketHud.Command)((int)CricketHud.Command.One+ball%3);
                        yield return Tap(choice);
                        if (!marker)
                        {
                            marker = true;
                            yield return Swipe(new Vector2(Screen.width*.40f,Screen.height*.52f),
                                new Vector2(Screen.width*.47f,Screen.height*.58f),9);
                            var release = CricketAthlete.BowlHand(CricketAthlete.ReleaseAge);
                            Vector3 centre = StreetPitch.BounceAim(release,0,match.Controls.Length);
                            var lens = orbit.GetComponent<Camera>();
                            Check(lens.WorldToScreenPoint(match.AimPoint).x > lens.WorldToScreenPoint(centre).x+1f,
                                "Length selector and rightward touch aim update the real bounce marker");
                        }
                        yield return Keypress(ball%2 == 0 ? Key.S : Key.W);
                        yield return Capture($"Bowling {match.Controls.Length}");
                        yield return Tap(CricketHud.Command.Play);
                        if (match.State == CricketSession.Phase.Ready)
                            yield return Keypress(Key.Space);
                        if (match.State == CricketSession.Phase.Ready)
                            readyId = -1;
                    }
                }
                if (match.HumanBatting && match.State == CricketSession.Phase.Live && !match.Ball.Hit &&
                    match.Ball.Velocity.x > 1f && swung != match.Match.Delivery)
                {
                    if (!invalid)
                    {
                        invalid = true;
                        Check(!match.Submit(new CricketAction {kind=CricketActionKind.Swing, delivery=match.Match.Delivery+1, power=.7f},true)
                              && !match.Submit(new CricketAction {kind=CricketActionKind.Swing, delivery=match.Match.Delivery, power=.7f},false),
                            "The live session rejects stale or wrong-role commands before mutating the match");
                    }
                    float until = (36.98f-match.Ball.Position.x)/match.Ball.Velocity.x;
                    if (until <= .177f && match.Match.Balls != 4)
                    {
                        swung = match.Match.Delivery;
                        yield return Keypress(Key.Space);
                    }
                }
                if (capturedContact != contacts)
                {
                    capturedContact = contacts;
                    if (match.HumanBatting && picturedShots.Add(match.LiveShot))
                    {
                        Check(match.HumanTorsoHeight > .20f,$"{match.LiveShot} contact preserves an upright Humanoid torso");
                        yield return Capture($"Contact {match.LiveShot}");
                    }
                }
                if (!rulePhoto && streetDecisions > 0)
                {
                    rulePhoto = true;
                    yield return Capture("Street rule");
                }
                if (!pickupPhoto && pickups > 0)
                {
                    pickupPhoto = true;
                    yield return Capture("Fielding");
                }
                if (!wicketPhoto && wickets > 0)
                {
                    wicketPhoto = true;
                    yield return Capture("Wicket");
                }
                if (!pausedOnce && resolved == 1)
                {
                    pausedOnce = true;
                    yield return Tap(CricketHud.Command.Pause);
                    Check(match.Paused,"Street match pauses through its touchscreen control");
                    yield return Tap(CricketHud.Command.Primary);
                }
                if (match.Paused)
                {
                    results.Add("INPUT  Resuming an interrupted scripted match");
                    yield return Keypress(Key.Escape);
                    Check(!match.Paused,"Paused match resumes without advancing a delivery");
                }
                if (benchmark && match.State is CricketSession.Phase.Windup or CricketSession.Phase.Live or CricketSession.Phase.Between)
                    Sample(drawTimer,triangleTimer);
                else
                    priorFrame = 0;
                yield return Frame();
            }
            Check(match.State == CricketSession.Phase.Finished && match.Match.Result != MatchResult.InProgress &&
                  rolesBatted && rolesBowled,$"Complete street match {match.Match.FirstInnings}/{match.Match.FirstWickets} to {match.Match.Runs}/{match.Match.Wickets}: {match.Match.Result}");
            Check(match.Releases == resolved && resolved == match.Match.Delivery && commits == resolved && orderedCommits,
                "Street deliveries and ordered single score commits agree");
            Check(contacts > 0 && bounced >= resolved-1 && maxReleaseOffset < .05f,
                $"Observed {contacts} contacts, {bounced} bounces, {wickets} brick impacts and {streetDecisions} street rulings. Release offset {maxReleaseOffset:F3} m");
            if (!terrace && !beginner)
            {
                Check(testedShots.Count == 3 && testedLengths.Count == 3 &&
                      connectedShots.Contains(ShotStyle.Defend) && connectedShots.Contains(ShotStyle.Drive) && connectedShots.Contains(ShotStyle.Loft),
                    "All three human shot styles make actual contact and all three bowling lengths are released");
                Check(pickups > 0,"A fielder gathers or catches a real struck ball");
                Check(streetDecisions > 0,"A street-specific decision resolves an actual delivery");
            }
            results.Add($"SUMMARY  Pickups {pickups}, human contact styles {string.Join(", ",connectedShots)}, human lengths {string.Join(", ",testedLengths)}");
            yield return Capture("Result");
            if (benchmark) SaveProfile();
            yield return RestFor(.85f);
            yield return Tap(CricketHud.Command.Primary);
            Check(match.Match.Delivery == 0 && match.Match.Runs == 0 && match.Match.FirstHuman == start.firstHuman &&
                match.Settings.rules == start.options.rules,"Rematch preserves settings and order with a cleared score");
            yield return Tap(CricketHud.Command.Pause);
            yield return Tap(CricketHud.Command.Exit);
            yield return RestFor(.59f);
            Check(!match.Active && player.enabled && orbit.enabled && Vector3.Distance(entered,player.transform.position) < .12f,
                "Street exit restores the exploration camera, control and entry position");
            yield return Walk(new Vector2(19,3.18f),4f);
            yield return Capture("Return");
            yield return Rest(34);
            Finish(0);
        }

        private IEnumerator SetLine(float target)
        {
            for (int i=0;i<6 && Mathf.Abs(match.Controls.Aim-target)>.10f;i++)
                yield return Keypress(match.Controls.Aim > target ? Key.A : Key.D);
        }

        private void WatchAction(CricketAction action)
        {
            if (action.kind == CricketActionKind.Swing && match.HumanBatting) testedShots.Add(action.shot);
            if (action.kind == CricketActionKind.Bowl && !match.HumanBatting) testedLengths.Add(action.length);
            results.Add(FormattableString.Invariant(
                $"INPUT  Delivery {action.delivery}: {action.kind}, {action.shot}/{action.length}, line={action.line:F2}, power={action.power:F2}"));
        }

        private void WatchStreetContact(BallEvent kind,TennisBall ball)
        {
            if (kind == BallEvent.Bat && match.HumanBatting)
                connectedShots.Add(match.LiveShot);
        }

        private void WatchStreetRuling(int id,DeliveryOutcome outcome,int runs)
        {
            if (outcome is DeliveryOutcome.OneTip or DeliveryOutcome.HouseOut or DeliveryOutcome.RoofDead or DeliveryOutcome.WallFour)
                streetDecisions++;
            pickups = match.FieldedBalls;
        }
    }
}
