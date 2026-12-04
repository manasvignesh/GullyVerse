using System;

namespace GullyVerse.Cricket
{
    public enum DeliveryOutcome { Dot, Runs, Four, Six, Bowled, Caught, OneTip, HouseOut, RoofDead, WallFour }
    public enum MatchResult { InProgress, Won, Lost, Tied }

    public sealed class StreetMatch
    {
        public const int BallsPerOver = 6;
        public int Overs { get; }
        public int WicketLimit { get; }
        public StreetOptions Options { get; }
        public bool FirstHuman { get; }
        public bool HumanBatting => Innings == 0 ? FirstHuman : !FirstHuman;
        public int Innings { get; private set; }
        public int Runs { get; private set; }
        public int Wickets { get; private set; }
        public int Balls { get; private set; }
        public int FirstInnings { get; private set; }
        public int FirstWickets { get; private set; }
        public int FirstBalls { get; private set; }
        public int Target => Innings == 1 ? FirstInnings + 1 : 0;
        public int Delivery { get; private set; }
        public bool DeliveryOpen { get; private set; }
        public MatchResult Result { get; private set; }

        public StreetMatch(int overs = 1, int wickets = 2)
            : this(new StreetOptions { overs = overs, wickets = wickets },true) { }

        public StreetMatch(StreetOptions options, bool firstHuman)
        {
            Options = options.Validated();
            Overs = Options.overs;
            WicketLimit = Options.EffectiveWickets;
            FirstHuman = firstHuman;
        }

        public int BeginDelivery()
        {
            if (DeliveryOpen || Result != MatchResult.InProgress)
                return 0;
            DeliveryOpen = true;
            return ++Delivery;
        }

        public bool Resolve(int delivery, DeliveryOutcome outcome, int completedRuns = 0)
        {
            if (!DeliveryOpen || delivery != Delivery || (uint)outcome > (uint)DeliveryOutcome.WallFour ||
                (outcome == DeliveryOutcome.Runs && (completedRuns < 1 || completedRuns > 3)))
                return false;
            DeliveryOpen = false;
            Balls++;
            Runs += outcome switch
            {
                DeliveryOutcome.Runs => Math.Clamp(completedRuns, 1, 3),
                DeliveryOutcome.Four or DeliveryOutcome.WallFour => 4,
                DeliveryOutcome.Six => 6,
                _ => 0
            };
            if (outcome is DeliveryOutcome.Bowled or DeliveryOutcome.Caught or DeliveryOutcome.OneTip or DeliveryOutcome.HouseOut)
                Wickets++;
            bool exhausted = Wickets >= WicketLimit || Balls >= Overs * BallsPerOver;
            if (Innings == 0 && exhausted)
            {
                FirstInnings = Runs;
                FirstWickets = Wickets;
                FirstBalls = Balls;
                Innings = 1;
                Runs = Wickets = Balls = 0;
            }
            else if (Innings == 1 && (exhausted || Runs >= Target))
            {
                Result = Runs == FirstInnings ? MatchResult.Tied :
                    (Runs >= Target) == HumanBatting ? MatchResult.Won : MatchResult.Lost;
            }
            return true;
        }

        public StreetMatchSnapshot Snapshot() => new()
        {
            options = Options, firstHuman = FirstHuman, innings = Innings, balls = Balls,
            runs = Runs, wickets = Wickets, firstRuns = FirstInnings, firstWickets = FirstWickets,
            firstBalls = FirstBalls, delivery = Delivery, deliveryOpen = DeliveryOpen, result = Result
        };
    }

    [Serializable]
    public struct StreetMatchSnapshot
    {
        public StreetOptions options;
        public bool firstHuman;
        public int innings, balls, runs, wickets, firstRuns, firstWickets, firstBalls, delivery;
        public bool deliveryOpen;
        public MatchResult result;
    }

    [Serializable]
    public struct StreetDeliveryEvent
    {
        public int delivery, awardedRuns, simulationTick;
        public DeliveryOutcome outcome;
        public StreetMatchSnapshot score;
    }
}
