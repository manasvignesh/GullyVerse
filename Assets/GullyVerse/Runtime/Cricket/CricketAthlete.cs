using Unity.Profiling;
using UnityEngine;

namespace GullyVerse.Cricket
{
    public sealed class CricketAthlete : MonoBehaviour
    {
        internal enum Pose { Free, Batting, Bowling, Fielding }
        internal enum Reaction { None, Celebrate, Disappointed }
        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int Grounded = Animator.StringToHash("Grounded");
        private static readonly ProfilerMarker IkMarker = new("GullyVerse.Cricket.HumanoidIK");
        internal static long PoseTicks;
        internal Animator Rig { get; private set; }
        internal Transform Origin { get; private set; }
        internal Pose Role;
        internal float MoveSpeed;
        internal float BowlAge = -1f;
        internal BatSwing Swing;
        internal Vector3 Track;
        internal bool Reaching;
        internal bool Refined;
        internal Transform RightHand { get; private set; }
        private Transform leftHand;
        private Reaction reaction;
        private float reactionAt;
        internal bool IsReacting => reaction != Reaction.None && Time.time-reactionAt < 1.35f;

        private void Awake() => Rig = GetComponent<Animator>();

        internal void Bind(Transform root)
        {
            Origin = root;
            Rig.applyRootMotion = false;
            RightHand = Rig.GetBoneTransform(HumanBodyBones.RightHand);
            leftHand = Rig.GetBoneTransform(HumanBodyBones.LeftHand);
        }

        internal void React(Reaction next)
        {
            reaction = next;
            reactionAt = Time.time;
        }

        internal void HeldBat(ref Vector3 grip,ref Vector3 tip)
        {
            Vector3 axis = (tip-grip).normalized;
            Vector3 aligned = Vector3.RotateTowards(axis,leftHand.position-RightHand.position,.23f,0f).normalized;
            grip = RightHand.position + aligned*.027f;
            tip = grip + aligned*.74f;
        }

        private void Update()
        {
            if (Role == Pose.Free)
                return;
            Rig.SetFloat(Speed, MoveSpeed, .075f, Time.deltaTime);
            Rig.SetBool(Grounded,true);
        }

        public const float ReleaseAge = .48f;

        internal static Vector3 BowlHand(float age)
        {
            if (age < 0f)
                return new Vector3(20.10f,.93f,3.01f);
            if (age < ReleaseAge)
            {
                float wind = Mathf.SmoothStep(0,1,age/ReleaseAge);
                float arc = Mathf.Sin(wind * Mathf.PI);
                return new Vector3(20.10f + .19f*wind - .32f*arc, .93f + .34f*wind + .27f*arc, 3.01f - .07f*arc);
            }
            float follow = Mathf.SmoothStep(0,1,Mathf.InverseLerp(ReleaseAge,.92f,age));
            return Vector3.Lerp(new Vector3(20.29f,1.27f,3.01f), new Vector3(20.23f,.76f,3.15f),follow);
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0 || Origin == null || Role == Pose.Free)
                return;
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            using (IkMarker.Auto())
            {
                float looking = Role == Pose.Batting ? .46f : .24f;
                Rig.SetLookAtWeight(looking, .16f,.62f,.78f,.66f);
                Rig.SetLookAtPosition(Track);
                if (Refined && IsReacting)
                    ActReaction();
                else if (Role == Pose.Batting)
                {
                    Swing.Pose(out Vector3 grip, out Vector3 tip);
                    Vector3 shaft = (tip-grip).normalized;
                    if (Refined)
                    {
                        float forward = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.075f,.40f,Swing.Age));
                        float wind = Mathf.Sin(Mathf.PI*Mathf.Clamp01(Swing.Age/.14f));
                        Torso(5+wind*3,-wind*11+forward*18,-3f);
                        Elbows(.84f,.16f);
                    }
                    Hand(AvatarIKGoal.RightHand,grip-shaft*.027f,1f);
                    Hand(AvatarIKGoal.LeftHand,grip+shaft*.095f,1f);
                }
                else if (Role == Pose.Bowling)
                {
                    Vector3 shift = Refined ? Origin.position-StreetPitch.Bowling : Vector3.zero;
                    float brace = Refined && BowlAge >= 0 ? Mathf.SmoothStep(0,1,Mathf.InverseLerp(.13f,.39f,BowlAge)) : 1f;
                    Hand(AvatarIKGoal.RightHand,BowlHand(BowlAge)+shift,Refined ? Mathf.Lerp(.69f,1f,brace) : 1f);
                    float lift = BowlAge < 0f ? .05f : .33f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(BowlAge/.82f));
                    Hand(AvatarIKGoal.LeftHand, Origin.TransformPoint(new Vector3(-.24f,.92f+lift,.23f)),.8f*brace);
                    if (Refined)
                    {
                        float rotate = BowlAge < 0 ? 0 : Mathf.Sin(Mathf.PI*Mathf.Clamp01(BowlAge/.85f));
                        Torso(3+10*rotate,-14*rotate,-3*rotate);
                    }
                }
                else if (Role == Pose.Fielding)
                {
                    Vector3 local = Origin.InverseTransformPoint(Track);
                    local.x = Mathf.Clamp(local.x,.12f,.38f);
                    local.y = Mathf.Clamp(local.y,.23f,1.35f);
                    local.z = Mathf.Clamp(local.z,.14f,.52f);
                    Hand(AvatarIKGoal.RightHand,Origin.TransformPoint(local),Reaching ? .95f : 0f);
                    if (Refined && Reaching)
                    {
                        float bend = 22f * (1f-Mathf.InverseLerp(.24f,1.14f,local.y));
                        Torso(bend*.65f,0f,3f);
                    }
                }
            }
            PoseTicks += System.Diagnostics.Stopwatch.GetTimestamp() - start;
        }

        private void ActReaction()
        {
            float age = Time.time-reactionAt;
            float weight = Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.27f,age)) *
                (1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.96f,1.35f,age)));
            bool win = reaction == Reaction.Celebrate;
            float lift = win ? 1.40f + .08f*Mathf.Sin(age*12f) : 1.19f;
            float spread = win ? .32f : .15f;
            Hand(AvatarIKGoal.LeftHand,Origin.TransformPoint(new Vector3(-spread,lift,.24f)),weight);
            Hand(AvatarIKGoal.RightHand,Origin.TransformPoint(new Vector3(spread,lift,.24f)),weight);
            Torso((win ? -5f : 12f)*weight,0f,0f);
        }

        private void Torso(float lean,float turn,float roll)
        {
            Quaternion delta = Quaternion.AngleAxis(turn,Vector3.up) *
                Quaternion.AngleAxis(lean,Origin.right) * Quaternion.AngleAxis(roll,Origin.forward);
            Rig.bodyRotation = delta * Rig.bodyRotation;
        }

        private void Elbows(float height,float forward)
        {
            Rig.SetIKHintPositionWeight(AvatarIKHint.LeftElbow,.62f);
            Rig.SetIKHintPositionWeight(AvatarIKHint.RightElbow,.62f);
            Rig.SetIKHintPosition(AvatarIKHint.LeftElbow,Origin.TransformPoint(new Vector3(-.30f,height,forward)));
            Rig.SetIKHintPosition(AvatarIKHint.RightElbow,Origin.TransformPoint(new Vector3(.30f,height,forward)));
        }

        private void Hand(AvatarIKGoal hand, Vector3 point, float weight)
        {
            Rig.SetIKPositionWeight(hand,weight);
            Rig.SetIKPosition(hand,point);
        }
    }
}
