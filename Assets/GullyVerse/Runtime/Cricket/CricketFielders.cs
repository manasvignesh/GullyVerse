using UnityEngine;

namespace GullyVerse.Cricket
{
    internal sealed class CricketFielders
    {
        private readonly CricketAthlete[] players;
        private readonly Vector3[] spots =
        {
            new(29.7f,.025f,5.08f), new(26.0f,.025f,1.12f), new(22.7f,.025f,5.22f)
        };
        private int chasing = -1;
        private float returnAge = -1f;
        private Vector3 picked;
        private StreetOptions settings;
        private OpponentProfile profile;
        private bool legacy;
        public int Collections { get; private set; }
        public bool IsRunning => chasing >= 0 && players[chasing].MoveSpeed > 1.45f;

        public CricketFielders(CricketAthlete[] players) => this.players = players;

        public void BeginMatch() => Collections = 0;

        public void Prepare(StreetOptions options,bool classicFixture)
        {
            settings = options;
            profile = new OpponentProfile(options.difficulty);
            legacy = classicFixture;
            foreach (var player in players)
                player.Refined = !legacy;
        }

        public void Reset(bool snap)
        {
            chasing = -1;
            returnAge = -1f;
            for (int i=0;i<players.Length;i++)
            {
                if (snap)
                    players[i].Origin.SetPositionAndRotation(spots[i],Quaternion.Euler(0,87,0));
                players[i].MoveSpeed = 0;
                players[i].Role = CricketAthlete.Pose.Fielding;
                players[i].Reaching = false;
                players[i].Track = StreetPitch.Batting;
            }
        }

        public void ReturnToSpots(float dt)
        {
            if (legacy) return;
            for (int i=0;i<players.Length;i++)
                Move(players[i],spots[i],2.55f,dt);
        }

        public bool Field(TennisBall ball,float dt,out DeliveryOutcome outcome,out int runs)
        {
            if (legacy)
            {
                bool pickedUp = LegacyField(ball,dt,out bool caught,out runs);
                if (caught) runs = 0;
                outcome = caught ? DeliveryOutcome.Caught : runs > 0 ? DeliveryOutcome.Runs : DeliveryOutcome.Dot;
                return pickedUp;
            }
            outcome = DeliveryOutcome.Dot;
            runs = 0;
            if (!ball.Hit || ball.ShotAge < profile.Reaction || ball.BoundaryReached)
                return false;
            float fall = Mathf.Clamp((ball.Velocity.y+Mathf.Sqrt(Mathf.Max(0,ball.Velocity.y*ball.Velocity.y+
                19.62f*(ball.Position.y-.72f))))/9.81f,.06f,.58f);
            Vector3 target = ball.Position + ball.Velocity*fall;
            target.y = .025f;
            target.x = Mathf.Clamp(target.x,StreetPitch.West+.3f,StreetPitch.East-.25f);
            target.z = Mathf.Clamp(target.z,StreetPitch.South+.05f,settings.SchoolWall ? StreetRules.WallZ-.7f : StreetPitch.North-.2f);
            if (chasing < 0)
            {
                float best = float.MaxValue;
                for (int i=0;i<players.Length;i++)
                {
                    float travel = (target-players[i].Origin.position).sqrMagnitude;
                    if (travel >= best) continue;
                    best = travel;
                    chasing = i;
                }
            }
            var fielder = players[chasing];
            Move(fielder,target,profile.RunSpeed,dt);
            fielder.Track = ball.Position;
            Vector3 relative = fielder.Origin.InverseTransformPoint(ball.Position);
            float height = relative.y;
            float reach = new Vector2(relative.x,relative.z).magnitude;
            fielder.Reaching = reach < 1.20f && height < 1.45f;
            if (reach < 1.15f)
            {
                Vector3 look = ball.Position - fielder.Origin.position;
                look.y = 0;
                if (look.sqrMagnitude > .002f)
                    fielder.Origin.rotation = Quaternion.RotateTowards(fielder.Origin.rotation,Quaternion.LookRotation(look),420f*dt);
            }
            if (!CanCollect(relative,ball.ShotAge,profile.Reaction,ball.Velocity.sqrMagnitude))
                return false;
            outcome = StreetRules.Glove(settings,ball.ShotBounces,height);
            runs = outcome == DeliveryOutcome.Runs ? Mathf.Clamp(Mathf.FloorToInt((ball.ShotDistance+1f)/4.4f),0,3) : 0;
            if (outcome == DeliveryOutcome.Runs && runs == 0) outcome = DeliveryOutcome.Dot;
            picked = ball.Position;
            returnAge = 0f;
            Collections++;
            return true;
        }

        internal static bool CanCollect(Vector3 local,float age,float reaction,float squaredSpeed)
        {
            float reach = new Vector2(local.x,local.z).sqrMagnitude;
            return age >= reaction+.14f && local.y >= .04f && local.y <= 1.39f &&
                reach <= .63f*.63f && local.z >= (squaredSpeed > 36f ? -.16f : -.44f);
        }

        private static void Move(CricketAthlete player,Vector3 target,float speed,float dt)
        {
            Vector3 offset = target-player.Origin.position;
            offset.y = 0;
            float distance = offset.magnitude;
            float desired = distance < .13f ? 0 : Mathf.Min(speed,distance*5f);
            player.MoveSpeed = Mathf.MoveTowards(player.MoveSpeed,desired,dt*9f);
            if (distance >= .04f)
            {
                player.Origin.position = Vector3.MoveTowards(player.Origin.position,target,dt*player.MoveSpeed);
                player.Origin.rotation = Quaternion.RotateTowards(player.Origin.rotation,Quaternion.LookRotation(offset),dt*330f);
            }
        }

        private bool LegacyField(TennisBall ball, float dt, out bool caught, out int runs)
        {
            caught = false;
            runs = 0;
            if (!ball.Hit || ball.ShotAge < .15f || ball.BoundaryReached)
                return false;
            Vector3 target = ball.Position + ball.Velocity * .16f;
            target.y = .025f;
            target.x = Mathf.Clamp(target.x,StreetPitch.West+.2f,StreetPitch.East-.2f);
            target.z = Mathf.Clamp(target.z,StreetPitch.South+.2f,StreetPitch.North-.2f);
            if (chasing < 0)
            {
                float shortest = float.MaxValue;
                for (int i = 0; i < players.Length; i++)
                {
                    float distance = (target - players[i].Origin.position).sqrMagnitude;
                    if (distance < shortest)
                    {
                        shortest = distance;
                        chasing = i;
                    }
                }
            }
            CricketAthlete fielder = players[chasing];
            Vector3 delta = target - fielder.Origin.position;
            fielder.Track = ball.Position;
            fielder.MoveSpeed = delta.magnitude > .32f ? 3.45f : 0f;
            if (fielder.MoveSpeed > 0f)
            {
                fielder.Origin.position = Vector3.MoveTowards(fielder.Origin.position,target,dt*fielder.MoveSpeed);
                fielder.Origin.rotation = Quaternion.RotateTowards(fielder.Origin.rotation, Quaternion.LookRotation(delta),dt*500f);
            }
            Vector3 local = fielder.Origin.InverseTransformPoint(ball.Position);
            float reach = new Vector2(local.x,local.z).magnitude;
            fielder.Reaching = reach < 1.5f && local.y < 1.6f;
            if (reach > .78f || local.y > 1.56f || ball.ShotAge < .32f)
                return false;
            fielder.Reaching = true;
            picked = ball.Position;
            returnAge = 0f;
            caught = ball.ShotBounces == 0 && local.y > .40f;
            runs = Mathf.Clamp(Mathf.FloorToInt((ball.ShotDistance+1.5f)/4.3f),0,3);
            return true;
        }

        public bool ReturnBall(float dt, out Vector3 position)
        {
            position = default;
            if (returnAge < 0f)
                return false;
            returnAge += dt;
            var player = players[chasing];
            player.MoveSpeed = 0;
            player.Reaching = true;
            if (returnAge <= .18f)
            {
                position = player.RightHand.position;
                picked = position;
                return true;
            }
            float t = Mathf.Clamp01((returnAge-.18f)/.70f);
            position = Vector3.Lerp(picked,new Vector3(20.1f,.93f,3.01f),t) + Vector3.up*(Mathf.Sin(Mathf.PI*t)*1.25f);
            if (!legacy)
            {
                player.Track = t < .30f ? picked + Vector3.up*.32f : position;
                player.Reaching = t < .3f;
            }
            return true;
        }
    }
}
