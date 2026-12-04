using System.Collections.Generic;
using UnityEngine;

namespace GullyVerse.Cricket
{
    internal static class StreetModelChecks
    {
        public static void Run(List<string> results)
        {
            void Check(bool value,string text) => CricketModelChecks.Require(value,text,results);
            Vector3 incoming = Vector3.right*15f;
            Vector3 Stroke(ShotStyle style,float age,float direction,float power = .9f) =>
                new BatSwing(age,direction,power,style).ExitVelocity(incoming,.66f);
            var defend = Stroke(ShotStyle.Defend,.175f,0);
            var drive = Stroke(ShotStyle.Drive,.175f,0);
            var loft = Stroke(ShotStyle.Loft,.175f,0);
            Check(defend.magnitude < drive.magnitude && drive.y < 0f && loft.y > 4f,"Street block, ground drive and loft have distinct pace and elevation");
            Check(Stroke(ShotStyle.Drive,.175f,-.8f).z < 0 && Stroke(ShotStyle.Drive,.175f,.8f).z > 0,
                "Street placement reflects the direction selected on both sides");
            float[] ages = {.095f,.135f,.175f,.263f};
            ShotTiming[] timing = {ShotTiming.Late,ShotTiming.Good,ShotTiming.Perfect,ShotTiming.Early};
            for (int i=0;i<ages.Length;i++)
                Check(new BatSwing(ages[i],0,.9f,ShotStyle.Drive).Timing == timing[i],$"{timing[i]} contact has a stable timing classification");
            Check(Stroke(ShotStyle.Drive,.175f,.2f).magnitude > Stroke(ShotStyle.Drive,.135f,.2f).magnitude &&
                  Stroke(ShotStyle.Drive,.135f,.2f).magnitude > Stroke(ShotStyle.Drive,.263f,.2f).magnitude &&
                  Stroke(ShotStyle.Drive,.175f,.2f,.9f).magnitude > Stroke(ShotStyle.Drive,.175f,.2f,.3f).magnitude,
                "Timing and selected power alter the same delivery without randomness");

            Vector3 release = new(20.27f,1.23f,3.03f);
            foreach (var length in new[] { DeliveryLength.Full, DeliveryLength.Good, DeliveryLength.Short })
            {
                Vector3 aim = StreetPitch.BounceAim(release,.25f,length);
                float measured = FirstBounce(release,StreetPitch.DeliveryVelocity(release,.25f,.62f,length));
                Check(Mathf.Abs(measured-aim.x)<.24f,$"{length} ball bounces at its marked length, x={measured:F2}");
            }
            Check(StreetPitch.DeliveryVelocity(release,0,.95f,DeliveryLength.Good).x >
                  StreetPitch.DeliveryVelocity(release,0,.2f,DeliveryLength.Good).x+4f,
                "Bowling pace changes speed independently of selected length");
            var classic = StreetOptions.Default;
            var terrace = classic;
            terrace.rules = StreetPreset.Terrace;
            var chalk = classic;
            chalk.rules = StreetPreset.Chalk;
            Check(StreetRules.Environment(classic,new Vector3(25,.7f,8.3f),new Vector3(25,.7f,8.8f),0) == BallEvent.WallFour &&
                  StreetRules.Environment(classic,new Vector3(25,3.7f,8.3f),new Vector3(25,3.7f,8.8f),0) == BallEvent.Six,
                  "School wall counts four and clearing it on the full counts six");
            Check(StreetRules.Environment(terrace,new Vector3(30,1.5f,-2.6f),new Vector3(30,1.5f,-3f),0) == BallEvent.House &&
                  StreetRules.Environment(terrace,new Vector3(30,1.5f,-2.6f),new Vector3(30,1.5f,-3f),1) == BallEvent.WallFour,
                  "Designated house distinguishes direct dismissal from a bounced four");
            Check(StreetRules.Environment(terrace,new Vector3(30,2.8f,-4f),new Vector3(30,2.4f,-4f),0) == BallEvent.Roof &&
                  StreetRules.Environment(chalk,new Vector3(30,2.8f,-4f),new Vector3(30,2.4f,-4f),0) == BallEvent.None,
                  "Only the Terrace preset converts roof contact to a dead ball");
            Check(StreetRules.Glove(classic,1,.75f) == DeliveryOutcome.OneTip &&
                  StreetRules.Glove(classic,2,.75f) == DeliveryOutcome.Runs &&
                  StreetRules.Glove(chalk,1,.75f) == DeliveryOutcome.Runs &&
                  StreetRules.Glove(chalk,0,.75f) == DeliveryOutcome.Caught,"Catch rules distinguish full, one-tip and grounded pickups");
            Check(CricketFielders.CanCollect(new Vector3(.19f,.84f,.33f),.90f,.34f,49f) &&
                  !CricketFielders.CanCollect(new Vector3(.19f,1.8f,.33f),.90f,.34f,49f) &&
                  !CricketFielders.CanCollect(new Vector3(.19f,.84f,.33f),.30f,.34f,49f) &&
                  !CricketFielders.CanCollect(new Vector3(.8f,.84f,.33f),.90f,.34f,49f),
                  "Fielder collection needs reaction time and a reachable height and distance");
            var beginner = new OpponentProfile(StreetDifficulty.Beginner);
            var normal = new OpponentProfile(StreetDifficulty.Normal);
            var expert = new OpponentProfile(StreetDifficulty.Expert);
            Check(expert.Reaction < normal.Reaction && normal.Reaction < beginner.Reaction &&
                  expert.RunSpeed > beginner.RunSpeed && expert.Bowl(1).power > normal.Bowl(1).power &&
                  normal.Bowl(1).power > beginner.Bowl(1).power && beginner.Anticipation(2)>.25f &&
                  expert.Bat(1,18,2).shot == ShotStyle.Loft && beginner.Bat(1,18,2).shot != ShotStyle.Loft,
                  "Difficulty changes reaction, run speed, bowling pace, contact timing and pressure strategy");
            var invalid = StreetOptions.Default;
            invalid.overs = 0; invalid.wickets = 30; invalid.rules = (StreetPreset)26;
            var validated = invalid.Validated();
            Check(validated.overs == 1 && validated.wickets == 5 && validated.rules == StreetPreset.Classic &&
                  terrace.EffectiveWickets == terrace.wickets+1,"Match options validate ranges and Terrace adds the last batter");
            var action = expert.Bowl(4);
            Check(action.ValidFor(4,CricketActionKind.Bowl) && !action.ValidFor(5,CricketActionKind.Bowl)
                && !action.ValidFor(4,CricketActionKind.Swing),"Actions reject wrong delivery and role");
            action.power = float.NaN;
            Check(!action.ValidFor(4,CricketActionKind.Bowl),"Actions reject nonfinite input");
            action.power = 1.01f;
            Check(!action.ValidFor(4,CricketActionKind.Bowl),"Actions reject out-of-range input");
            classic.wickets = 1;
            var match = new StreetMatch(classic,false);
            int id = match.BeginDelivery();
            Check(!match.Resolve(id,DeliveryOutcome.Runs,4) && match.Resolve(id,DeliveryOutcome.HouseOut) &&
                  match.HumanBatting && match.Target == 1,"House out is a legal counted wicket and changes correctly to a human chase");
            Check(match.Resolve(match.BeginDelivery(),DeliveryOutcome.WallFour) && match.Result == MatchResult.Won,
                "Aarav wins when reaching the target after choosing to bowl first");
            var restored = JsonUtility.FromJson<StreetMatchSnapshot>(JsonUtility.ToJson(match.Snapshot()));
            Check(restored.options.rules == StreetPreset.Classic && !restored.firstHuman && restored.innings == 1 &&
                  restored.delivery == 2 && restored.runs == 4 && restored.result == MatchResult.Won && !restored.deliveryOpen,
                "Authoritative score snapshot round trips through JSON");
        }

        private static float FirstBounce(Vector3 position,Vector3 velocity)
        {
            var ball = new TennisBall();
            ball.Release(position,velocity);
            for (int i=0;i<400;i++)
                if (ball.Step(TennisBall.StepSize,default)==BallEvent.Bounce)
                    return ball.Position.x;
            return float.NaN;
        }
    }
}
