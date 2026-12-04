using GullyVerse.Cricket;
using UnityEngine;

namespace GullyVerse.Multiplayer
{
    internal sealed class LanCricket
    {
        public const int Ready = 1, Approach = 2, Live = 3, Between = 4, Finished = 5;
        private const int RewindLimit = 15;
        private static readonly Vector3 ReleasePoint = new(20.29f,1.27f,3.01f);
        private static readonly Vector3[] Stations = { new(29.7f,.025f,5.08f), new(26f,.025f,1.12f), new(22.7f,.025f,5.22f) };
        private readonly TennisBall ball = new() { Refined = true };
        private readonly Vector3[] fielders = (Vector3[])Stations.Clone();
        private readonly StreetMatch match;
        private readonly OpponentProfile fielding;
        private CricketAction bowl, swing;
        private int startTick, releaseTick, swingTick, chasing = -1;
        private float swingLine;
        private int step;
        public readonly int Id;
        public int Batter => match.BattingTeamId;
        public int Bowler => Batter == match.FirstTeamId ? match.SecondTeamId : match.FirstTeamId;
        public int Phase { get; private set; } = Ready;
        public bool IsParticipant(int seat) => seat == match.FirstTeamId || seat == match.SecondTeamId;
        public StreetOptions Options => match.Options;

        public LanCricket(int id,int first,int second,StreetOptions options)
        {
            Id = id;
            match = new StreetMatch(options,first,second);
            ball.Rules = match.Options;
            fielding = new OpponentProfile(options.difficulty);
        }

        public bool Act(int participant,int matchId,CricketAction action,int seenTick,int now)
        {
            if (matchId != Id) return false;
            if (Phase == Ready && participant == Bowler && action.ValidFor(match.Delivery+1,CricketActionKind.Bowl) &&
                action.length is DeliveryLength.Full or DeliveryLength.Good or DeliveryLength.Short)
            {
                match.BeginDelivery();
                bowl = action;
                swingTick = 0;
                releaseTick = now+57;
                startTick = now;
                Phase = Approach;
                return true;
            }
            if (Phase != Live || participant != Batter || swingTick != 0 || ball.Hit ||
                !action.ValidFor(match.Delivery,CricketActionKind.Swing) || action.shot == ShotStyle.Legacy ||
                seenTick < releaseTick || seenTick > now || now-seenTick > RewindLimit)
                return false;
            swing = action;
            swingTick = seenTick;
            swingLine = Mathf.Clamp((StreetPitch.BounceAim(ReleasePoint,bowl.line,bowl.length).z-StreetPitch.CentreZ),-.42f,.42f);
            // Re-simulate only the unresolved delivery. A committed wicket or score is immutable.
            Launch();
            return true;
        }

        private void Launch()
        {
            ball.Release(ReleasePoint,StreetPitch.DeliveryVelocity(ReleasePoint,bowl.line,bowl.power,bowl.length));
            step = 0;
            chasing = -1;
        }

        public void Delay()
        {
            if (releaseTick != 0) releaseTick++;
            if (swingTick != 0) swingTick++;
            startTick++;
        }

        public bool Advance(int tick,out StreetDeliveryEvent outcome)
        {
            outcome = default;
            if (Phase == Approach && tick >= releaseTick)
            {
                Launch();
                Phase = Live;
            }
            if (Phase == Between && tick-startTick >= 85)
            {
                Phase = match.Finished ? Finished : Ready;
                System.Array.Copy(Stations,fielders,Stations.Length);
            }
            if (Phase != Live) return false;
            int targetStep = (tick-releaseTick)*4;
            while (step < targetStep)
            {
                step++;
                float swingAge = swingTick == 0 ? -1f : (step-(swingTick-releaseTick)*4)*TennisBall.StepSize;
                BallEvent hit = ball.Step(TennisBall.StepSize,new BatSwing(swingAge,swing.line,swing.power,swing.shot,swingLine));
                switch (hit)
                {
                    case BallEvent.Wicket: return Commit(tick,DeliveryOutcome.Bowled,0,out outcome);
                    case BallEvent.Four: return Commit(tick,DeliveryOutcome.Four,0,out outcome);
                    case BallEvent.Six: return Commit(tick,DeliveryOutcome.Six,0,out outcome);
                    case BallEvent.House: return Commit(tick,DeliveryOutcome.HouseOut,0,out outcome);
                    case BallEvent.Roof: return Commit(tick,DeliveryOutcome.RoofDead,0,out outcome);
                    case BallEvent.WallFour: return Commit(tick,DeliveryOutcome.WallFour,0,out outcome);
                }
                if (Field(out var fieldOutcome,out int runs)) return Commit(tick,fieldOutcome,runs,out outcome);
                if ((!ball.Hit && (ball.Position.x > 39.4f || ball.Age > 2.8f)) || (ball.Hit && ball.ShotAge > 4.2f))
                {
                    int distanceRuns = ball.Hit ? Mathf.Clamp(Mathf.FloorToInt(ball.ShotDistance/5f),0,3) : 0;
                    return Commit(tick,distanceRuns > 0 ? DeliveryOutcome.Runs : DeliveryOutcome.Dot,distanceRuns,out outcome);
                }
            }
            return false;
        }

        private bool Field(out DeliveryOutcome kind,out int runs)
        {
            kind = DeliveryOutcome.Dot;
            runs = 0;
            if (!ball.Hit || ball.ShotAge < fielding.Reaction || ball.BoundaryReached) return false;
            Vector3 target = ball.Position + ball.Velocity*.20f;
            target.y = .025f;
            target.x = Mathf.Clamp(target.x,StreetPitch.West+.3f,StreetPitch.East-.25f);
            target.z = Mathf.Clamp(target.z,StreetPitch.South+.05f,Options.SchoolWall ? StreetRules.WallZ-.7f : StreetPitch.North-.2f);
            if (chasing < 0)
            {
                chasing = 0;
                for (int candidate = 1; candidate < fielders.Length; candidate++)
                    if ((fielders[candidate]-target).sqrMagnitude < (fielders[chasing]-target).sqrMagnitude) chasing = candidate;
            }
            fielders[chasing] = Vector3.MoveTowards(fielders[chasing],target,fielding.RunSpeed*TennisBall.StepSize);
            Vector3 offset = ball.Position-fielders[chasing];
            if (!CricketFielders.CanCollect(new Vector3(offset.x,offset.y,Mathf.Abs(offset.z)),ball.ShotAge,
                fielding.Reaction,ball.Velocity.sqrMagnitude)) return false;
            kind = StreetRules.Glove(Options,ball.ShotBounces,offset.y);
            if (kind == DeliveryOutcome.Runs)
            {
                runs = Mathf.Clamp(Mathf.FloorToInt((ball.ShotDistance+1f)/4.4f),0,3);
                if (runs == 0) kind = DeliveryOutcome.Dot;
            }
            return true;
        }

        private bool Commit(int tick,DeliveryOutcome result,int runs,out StreetDeliveryEvent outcome)
        {
            outcome = default;
            if (!match.Resolve(match.Delivery,result,runs)) return false;
            outcome = new StreetDeliveryEvent
            {
                delivery = match.Delivery, simulationTick = tick, outcome = result, score = match.Snapshot(),
                awardedRuns = result == DeliveryOutcome.Six ? 6 : result is DeliveryOutcome.Four or DeliveryOutcome.WallFour ? 4 : runs
            };
            startTick = tick;
            Phase = Between;
            return true;
        }

        public void Populate(LanMessage message)
        {
            message.match = Id;
            message.phase = Phase;
            message.delivery = match.Delivery;
            message.batter = Batter;
            message.bowler = Bowler;
            message.score = match.Snapshot();
            message.ball = Phase is Live or Between ? ball.Position : ReleasePoint;
            message.fielders = fielders;
            message.releaseTick = releaseTick;
            message.swingTick = swingTick;
            message.shot = (int)swing.shot;
            message.aim = swing.line;
            message.power = swing.power;
        }
    }
}
