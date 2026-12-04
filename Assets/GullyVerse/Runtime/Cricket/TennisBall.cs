using UnityEngine;

namespace GullyVerse.Cricket
{
    public enum BallEvent { None, Bounce, Wall, Bat, Wicket, Four, Six, House, Roof, WallFour }

    // Match-owned simulation. Geometry and events are shared by the player, AI and replay.
    public sealed class TennisBall
    {
        public const float Radius = .064f;
        public const float GroundRetention = .92f;
        public const float StepSize = 1f / 240f;
        public Vector3 Position { get; private set; }
        public Vector3 Velocity { get; private set; }
        public bool Hit { get; private set; }
        public int Bounces { get; private set; }
        public int ShotBounces { get; private set; }
        public float Age { get; private set; }
        public float ShotAge { get; private set; }
        public float ShotDistance { get; private set; }
        public bool BoundaryReached { get; private set; }
        public bool Refined { get; set; }
        public StreetOptions Rules { get; set; }
        private bool wicketSent;
        private bool grounded;
        private Vector3 impact;
        private static readonly Bounds SweptWicket = new(StreetPitch.Wicket.center, StreetPitch.Wicket.size + Vector3.one * (Radius * 2f));

        public void Release(Vector3 position, Vector3 velocity)
        {
            Position = position;
            Velocity = velocity;
            Age = ShotAge = ShotDistance = 0f;
            Bounces = ShotBounces = 0;
            Hit = BoundaryReached = wicketSent = grounded = false;
        }

        public BallEvent Step(float dt, BatSwing swing)
        {
            Age += dt;
            if (Hit)
                ShotAge += dt;
            Vector3 start = Position;
            Vector3 velocity = Velocity;
            if (grounded)
                velocity = Vector3.MoveTowards(velocity, Vector3.zero, 3.4f * dt);
            else
                velocity.y -= 9.81f * dt;
            Vector3 end = start + velocity * dt;
            if (!Hit && !wicketSent && swing.Active && swing.Contact(start, end, out impact, out float bladeContact))
            {
                Velocity = swing.ExitVelocity(velocity, bladeContact);
                Position = impact;
                Hit = true;
                grounded = false;
                return BallEvent.Bat;
            }
            Vector3 delta = end - start;
            if (!Hit && !wicketSent && delta.sqrMagnitude > .00000001f && start.x < StreetPitch.Wicket.center.x &&
                SweptWicket.IntersectRay(new Ray(start, delta.normalized), out float distance) && distance <= delta.magnitude)
            {
                wicketSent = true;
                Position = start + delta.normalized * Mathf.Max(0, distance - .002f);
                Velocity = new Vector3(-velocity.x * .30f, Mathf.Abs(velocity.y) * .5f, velocity.z * .5f);
                return BallEvent.Wicket;
            }

            BallEvent ruling = Hit && !BoundaryReached && Refined
                ? StreetRules.Environment(Rules,start,end,ShotBounces) : BallEvent.None;
            bool scoreBoundary = Hit && !BoundaryReached && !Refined && StreetPitch.Boundary(start, end);
            var outcome = BallEvent.None;
            if (end.y < StreetPitch.Floor + Radius)
            {
                end.y = StreetPitch.Floor + Radius;
                if (velocity.y < -.60f)
                {
                    Bounces++;
                    if (Hit) ShotBounces++;
                    velocity.y *= -.58f;
                    velocity.x *= GroundRetention;
                    velocity.z *= GroundRetention;
                    outcome = BallEvent.Bounce;
                }
                else
                {
                    grounded = true;
                    velocity.y = 0;
                }
            }

            // School wall and the hidden return rails outside the marked pitch keep the ball in the activity.
            bool xWall = Reflect(ref end.x, ref velocity.x, 13.55f, 44.0f);
            bool zWall = Reflect(ref end.z, ref velocity.z, Refined && Rules.Terrace ? StreetRules.HouseRear-.15f : -1.65f, 8.60f);
            if (ruling == BallEvent.House || ruling == BallEvent.Roof || ruling == BallEvent.WallFour && end.z < 0f)
            {
                if (ruling == BallEvent.Roof)
                {
                    end.y = StreetRules.RoofY;
                    velocity = Vector3.zero;
                    grounded = true;
                }
                else
                {
                    end.z = StreetRules.HouseFront;
                    velocity.z *= -.43f;
                }
            }
            if (xWall || zWall)
                outcome = BallEvent.Wall;
            Position = end;
            Velocity = velocity;
            if (Hit)
                ShotDistance = Mathf.Max(ShotDistance, Vector2.Distance(new Vector2(end.x,end.z), new Vector2(impact.x,impact.z)));
            if (ruling != BallEvent.None)
            {
                BoundaryReached = true;
                return ruling;
            }
            if (!scoreBoundary)
                return outcome;
            BoundaryReached = true;
            return ShotBounces == 0 ? BallEvent.Six : BallEvent.Four;
        }

        private static bool Reflect(ref float position, ref float speed, float low, float high)
        {
            if (position >= low + Radius && position <= high - Radius)
                return false;
            position = Mathf.Clamp(position, low + Radius, high - Radius);
            speed *= -.61f;
            return true;
        }
    }
}
