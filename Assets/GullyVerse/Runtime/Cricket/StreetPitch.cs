using UnityEngine;

namespace GullyVerse.Cricket
{
    public sealed class StreetPitch
    {
        public const float StrikeX = 37.12f;
        public const float CentreZ = 3.05f;
        public const float Floor = .049f;
        public const float South = -.18f;
        public const float North = 6.28f;
        public const float West = 15.5f;
        public const float East = 42.4f;
        public static readonly Vector3 Batting = new(37.64f, .025f, 2.53f);
        public static readonly Vector3 Bowling = new(19.85f, .025f, 3.22f);
        public static readonly Bounds Wicket = new(new Vector3(38.16f, .282f, 3.03f), new Vector3(.22f,.55f,.73f));

        public static bool Boundary(Vector3 start, Vector3 end) =>
            start.x >= West && start.x <= East && start.z >= South && start.z <= North &&
            (end.x < West || end.x > East || end.z < South || end.z > North);

        public static Vector3 DeliveryVelocity(Vector3 release, float aim, float power)
        {
            float travel = Mathf.Lerp(1.14f, .82f, power);
            float toBounce = BounceTime(travel,power);
            float vertical = (Floor + TennisBall.Radius - release.y) / toBounce + 4.905f * toBounce;
            float vx = (StrikeX - release.x) / (toBounce + (travel - toBounce) * TennisBall.GroundRetention);
            float vz = (CentreZ + aim * .57f - release.z) * vx / (StrikeX - release.x);
            return new Vector3(vx, vertical, vz);
        }

        public static Vector3 BounceAim(Vector3 release,float aim,float power)
        {
            float time = BounceTime(Mathf.Lerp(1.14f,.82f,power),power);
            Vector3 point = release + time * DeliveryVelocity(release,aim,power);
            point.y = Floor + .008f;
            return point;
        }

        private static float BounceTime(float travel,float power) => travel * Mathf.Lerp(.60f,.80f,power);

        public static Vector3 DeliveryVelocity(Vector3 release,float aim,float power,DeliveryLength length)
        {
            if (length == DeliveryLength.Legacy)
                return DeliveryVelocity(release,aim,power);
            Vector3 bounce = BounceAim(release,aim,length);
            float before = bounce.x-release.x;
            float distance = StrikeX-release.x;
            float vx = (before+(distance-before)/TennisBall.GroundRetention)/Mathf.Lerp(1.30f,.84f,power);
            float time = before/vx;
            return new Vector3(vx, (Floor+TennisBall.Radius-release.y)/time+4.905f*time,
                (CentreZ+aim*.64f-release.z)*vx/distance);
        }

        public static Vector3 BounceAim(Vector3 release,float aim,DeliveryLength length)
        {
            float x = length switch { DeliveryLength.Full => 34.45f, DeliveryLength.Short => 29.50f, _ => 32.15f };
            float z = Mathf.LerpUnclamped(release.z,CentreZ+aim*.64f,(x-release.x)/(StrikeX-release.x));
            return new Vector3(x,Floor+.009f,z);
        }
    }

    public enum ShotTiming { None, TooEarly, Early, Good, Perfect, Late, Miss }

    public readonly struct BatSwing
    {
        public const float ImpactAge = .175f;
        public readonly float Age;
        public readonly float Direction;
        public readonly float Power;
        public readonly ShotStyle Style;
        public readonly float DeliveryLine;

        public BatSwing(float age, float direction, float power, ShotStyle style = ShotStyle.Legacy, float deliveryLine = 0f)
        {
            Age = age;
            Direction = direction;
            Power = power;
            Style = style;
            DeliveryLine = deliveryLine;
        }

        public bool Active => Age >= .095f && Age <= .295f;

        public ShotTiming Timing => Mathf.Abs(Age - ImpactAge) < (Style == ShotStyle.Legacy ? .033f : .022f) ? ShotTiming.Perfect :
            Mathf.Abs(Age - ImpactAge) < (Style == ShotStyle.Legacy ? .065f : .052f) ? ShotTiming.Good :
            Age < ImpactAge ? ShotTiming.Late : ShotTiming.Early;

        public void Pose(out Vector3 grip, out Vector3 tip)
        {
            float follow = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.065f, .36f, Age));
            grip = new Vector3(37.48f - .32f * follow, .90f + .30f * follow, 2.85f + .18f * follow);
            float turn = Mathf.Lerp(-42f, 108f, follow) * Mathf.Deg2Rad;
            Vector3 blade = new Vector3(-.37f * Mathf.Cos(turn), -.76f + .96f * follow,
                .53f * Mathf.Sin(turn) + .12f + Direction * .075f);
            if (Style != ShotStyle.Legacy)
            {
                float windup = Age < 0f ? 0f : Mathf.Sin(Mathf.PI * Mathf.Clamp01(Age/.115f));
                grip.x += .105f * windup + (Style == ShotStyle.Defend ? .065f*follow : 0f);
                grip.y += .075f * windup - (Style == ShotStyle.Defend ? .15f*follow : .038f);
                grip.z += Mathf.Clamp(DeliveryLine,-.42f,.42f)*.64f;
                blade.y += .09f * windup + (Style == ShotStyle.Loft ? .13f*follow : -.09f*follow);
                blade.z += Direction * (Mathf.InverseLerp(.195f,.42f,Age)*.32f-.075f);
            }
            tip = grip + blade.normalized * .74f;
        }

        public bool Contact(Vector3 start, Vector3 end, out Vector3 contact, out float angle)
        {
            Pose(out Vector3 grip, out Vector3 tip);
            Vector3 blade = tip - grip;
            float reach = Style == ShotStyle.Legacy ? .271f : .246f;
            angle = 0;
            for (int i = 0; i <= 10; i++)
            {
                contact = Vector3.Lerp(start, end, i / 10f);
                float length = Mathf.Clamp01(Vector3.Dot(contact - grip, blade) / blade.sqrMagnitude);
                if ((contact - grip - blade * length).sqrMagnitude <= reach * reach && length >= .11f)
                {
                    angle = length;
                    return true;
                }
            }
            contact = end;
            return false;
        }

        public Vector3 ExitVelocity(Vector3 incoming, float angle)
        {
            if (Style != ShotStyle.Legacy)
                return StreetStroke(incoming,angle);
            float timing = Timing == ShotTiming.Perfect ? 1f : Timing == ShotTiming.Good ? .77f : .44f;
            float strength = Mathf.Lerp(5.8f, 21f, timing * Power) + incoming.magnitude * .15f;
            Vector3 heading = new Vector3(-1f, 0f, Direction * .77f + (angle - .55f) * .42f).normalized;
            float lift = Mathf.Lerp(1.4f, 7.3f, timing * Power) + (angle - .55f) * 1.4f;
            return heading * strength + Vector3.up * lift;
        }

        private Vector3 StreetStroke(Vector3 incoming,float contact)
        {
            float timing = Timing switch { ShotTiming.Perfect => 1f, ShotTiming.Good => .83f, ShotTiming.Early => .54f, _ => .46f };
            float sweet = 1f-Mathf.Clamp01(Mathf.Abs(contact-.67f)*1.45f);
            float quality = Mathf.Clamp01(timing * Mathf.Lerp(.58f,1f,Power) * Mathf.Lerp(.57f,1f,sweet));
            float placement = Direction + (Timing == ShotTiming.Early ? .15f : Timing == ShotTiming.Late ? -.17f : 0) +
                (contact-.67f)*.24f;
            float spread = Style == ShotStyle.Defend ? .88f : Style == ShotStyle.Drive ? .67f : .72f;
            Vector3 heading = new Vector3(-1f,0f,placement*spread).normalized;
            float speed = Style switch
            {
                ShotStyle.Defend => Mathf.Lerp(2.3f,5.7f,quality)+incoming.x*.035f,
                ShotStyle.Drive => Mathf.Lerp(5.4f,13.7f,quality)+incoming.x*.063f,
                _ => Mathf.Lerp(6.1f,16.5f,quality)+incoming.x*.052f
            };
            float lift = Style switch
            {
                ShotStyle.Defend => Mathf.Lerp(-.6f,.34f,quality),
                ShotStyle.Drive => Mathf.Lerp(.10f,-1.22f,quality),
                _ => Mathf.Lerp(1.75f,6.48f,quality)
            };
            return heading*speed+Vector3.up*lift;
        }
    }
}
