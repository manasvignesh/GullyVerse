using System;
using UnityEngine;

namespace GullyVerse.Cricket
{
    public enum ShotStyle { Legacy, Defend, Drive, Loft }
    public enum DeliveryLength { Legacy, Full, Good, Short }
    public enum StreetDifficulty { Beginner, Normal, Expert }
    public enum StreetPreset { Chalk, Classic, Terrace }
    public enum BattingOrder { Bat, Bowl, Toss }

    [Serializable]
    public struct StreetOptions
    {
        public int overs;
        public int wickets;
        public StreetPreset rules;
        public StreetDifficulty difficulty;
        public BattingOrder order;
        public bool reducedMotion;

        public static StreetOptions Default => new()
        {
            overs = 1, wickets = 2, rules = StreetPreset.Classic, difficulty = StreetDifficulty.Normal
        };

        public StreetOptions Validated()
        {
            StreetOptions result = this;
            result.overs = Math.Clamp(overs,1,5);
            result.wickets = Math.Clamp(wickets,1,5);
            if ((uint)rules > (uint)StreetPreset.Terrace) result.rules = StreetPreset.Classic;
            if ((uint)difficulty > (uint)StreetDifficulty.Expert) result.difficulty = StreetDifficulty.Normal;
            if ((uint)order > (uint)BattingOrder.Toss) result.order = BattingOrder.Bat;
            return result;
        }

        public bool SchoolWall => rules != StreetPreset.Chalk;
        public bool OneTip => rules != StreetPreset.Chalk;
        public bool Terrace => rules == StreetPreset.Terrace;
        public int EffectiveWickets => wickets + (Terrace ? 1 : 0);
    }

    public enum CricketActionKind { Swing, Bowl }
    [Serializable]
    public struct CricketAction
    {
        public int delivery;
        public CricketActionKind kind;
        public float line;
        public float power;
        public ShotStyle shot;
        public DeliveryLength length;

        public bool ValidFor(int expected, CricketActionKind requested) =>
            delivery > 0 && delivery == expected && kind == requested &&
            line >= -1f && line <= 1f && power >= 0f && power <= 1f &&
            (uint)shot <= (uint)ShotStyle.Loft && (uint)length <= (uint)DeliveryLength.Short;
    }

    // Pitch contact volumes are deliberately independent of the rendered meshes.
    public static class StreetRules
    {
        public const float WallZ = 8.60f;
        public const float WallHeight = 3.24f;
        public const float HouseFront = -2.83f;
        public const float RoofY = 2.62f;
        public const float RoofLeft = 27.40f;
        public const float RoofRight = 33.55f;
        public const float HouseRear = -7.95f;

        public static BallEvent Environment(StreetOptions options, Vector3 from, Vector3 to, int bounces)
        {
            if (options.Terrace)
            {
                if (Crosses(from.z,to.z,HouseFront,true))
                {
                    Vector3 front = At(from,to,from.z,to.z,HouseFront);
                    if (FrontSpan(front.x) && front.y <= RoofY)
                        return bounces == 0 ? BallEvent.House : BallEvent.WallFour;
                }
                if (Crosses(from.y,to.y,RoofY,true))
                {
                    Vector3 roof = At(from,to,from.y,to.y,RoofY);
                    if (FrontSpan(roof.x) && roof.z <= HouseFront && roof.z >= HouseRear)
                        return BallEvent.Roof;
                }
                if (Crosses(from.z,to.z,HouseRear,true))
                    return bounces == 0 ? BallEvent.Six : BallEvent.Four;
            }
            if (options.SchoolWall && Crosses(from.z,to.z,WallZ-TennisBall.Radius,false))
            {
                Vector3 wall = At(from,to,from.z,to.z,WallZ-TennisBall.Radius);
                if (wall.x >= 13.5f && wall.x <= 42.9f)
                    return wall.y > WallHeight && bounces == 0 ? BallEvent.Six : BallEvent.WallFour;
            }

            bool west = Crosses(from.x,to.x,StreetPitch.West,true);
            bool east = Crosses(from.x,to.x,StreetPitch.East,false);
            bool north = !options.SchoolWall && Crosses(from.z,to.z,StreetPitch.North,false);
            bool south = !options.Terrace && Crosses(from.z,to.z,StreetPitch.South,true);
            return west || east || south || north ? (bounces == 0 ? BallEvent.Six : BallEvent.Four) : BallEvent.None;
        }

        public static DeliveryOutcome Glove(StreetOptions options,int postBatBounces,float height)
        {
            if (postBatBounces == 0 && height > .38f)
                return DeliveryOutcome.Caught;
            if (options.OneTip && postBatBounces == 1 && height >= .37f && height <= 1.38f)
                return DeliveryOutcome.OneTip;
            return DeliveryOutcome.Runs;
        }

        private static bool FrontSpan(float x) => x >= RoofLeft && x <= RoofRight;
        private static bool Crosses(float a,float b,float edge,bool down) => down ? a > edge && b <= edge : a < edge && b >= edge;
        private static Vector3 At(Vector3 from,Vector3 to,float start,float end,float edge) =>
            Vector3.LerpUnclamped(from,to,(edge-start)/(end-start));
    }

    public readonly struct OpponentProfile
    {
        private readonly StreetDifficulty difficulty;
        public OpponentProfile(StreetDifficulty difficulty) => this.difficulty = difficulty;
        public float Reaction => difficulty switch { StreetDifficulty.Beginner => .55f, StreetDifficulty.Expert => .20f, _ => .34f };
        public float RunSpeed => difficulty switch { StreetDifficulty.Beginner => 2.45f, StreetDifficulty.Expert => 3.70f, _ => 3.10f };
        public float Anticipation(int ball) => difficulty switch
        {
            StreetDifficulty.Beginner => ball % 3 == 2 ? .27f : .112f + .018f*(ball%3),
            StreetDifficulty.Expert => .174f + .014f*(ball%3-1),
            _ => .151f + .035f*(ball%3-1)
        };

        public CricketAction Bowl(int ball) => new()
        {
            delivery = ball, kind = CricketActionKind.Bowl,
            line = ((ball+1)%3-1) * (difficulty == StreetDifficulty.Beginner ? .72f : difficulty == StreetDifficulty.Expert ? .27f : .42f),
            power = (difficulty == StreetDifficulty.Beginner ? .30f : difficulty == StreetDifficulty.Expert ? .73f : .53f)+.09f*(ball%3),
            length = (DeliveryLength)(1+(ball+1)%3)
        };

        public CricketAction Bat(int ball,int need,int ballsLeft)
        {
            bool pressure = need > 0 && need > ballsLeft * 2;
            var shot = difficulty switch
            {
                StreetDifficulty.Beginner => ball%3 == 0 ? ShotStyle.Defend : ShotStyle.Drive,
                StreetDifficulty.Expert => pressure || ball%4==0 ? ShotStyle.Loft : ShotStyle.Drive,
                _ => ball%4 == 3 || pressure && ball%2==0 ? ShotStyle.Loft : ball%3 == 0 ? ShotStyle.Defend : ShotStyle.Drive
            };
            return new CricketAction
            {
                delivery = ball, kind = CricketActionKind.Swing, shot = shot,
                line = ((ball*2)%5-2)*.31f, power = difficulty == StreetDifficulty.Beginner ? .59f : .79f
            };
        }
    }
}
