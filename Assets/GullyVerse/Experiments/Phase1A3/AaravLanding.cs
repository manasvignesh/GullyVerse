using UnityEngine;

namespace GullyVerse.Experiments
{
    [RequireComponent(typeof(Animator))]
    public sealed class AaravLanding : MonoBehaviour
    {
        [SerializeField] private LayerMask floorMask = 1;
        [SerializeField] private float soleClearance = 0.082f;
        [SerializeField] private float plantedTime = 0.16f;
        [SerializeField] private float releaseTime = 0.13f;

        private Animator animator;
        private CharacterMotor motor;
        private readonly Foot left = new Foot(AvatarIKGoal.LeftFoot);
        private readonly Foot right = new Foot(AvatarIKGoal.RightFoot);
        private float lastContact = float.NegativeInfinity;
        private float releaseStarted = float.PositiveInfinity;
        private static readonly int Land = Animator.StringToHash("Land");

        private void Awake()
        {
            animator = GetComponent<Animator>();
            motor = GetComponentInParent<CharacterMotor>();
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0 || motor == null)
                return;

            if (motor.JumpedThisFrame)
                lastContact = float.NegativeInfinity;

            if (motor.LandedThisFrame)
            {
                lastContact = Time.time;
                releaseStarted = float.PositiveInfinity;
                Anchor(left);
                Anchor(right);
            }

            float age = Time.time - lastContact;
            var current = animator.GetCurrentAnimatorStateInfo(0);
            bool landClip = current.shortNameHash == Land ||
                (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).shortNameHash == Land);
            bool contactWindow = !float.IsNegativeInfinity(lastContact) && age < 1.1f;
            if (contactWindow && (age < plantedTime || landClip))
                releaseStarted = float.PositiveInfinity;
            else if (float.IsPositiveInfinity(releaseStarted))
                releaseStarted = Time.time;

            float release = Mathf.Clamp01((Time.time - releaseStarted) / releaseTime);
            float weight = motor.Grounded && contactWindow
                ? (1f - Mathf.SmoothStep(0f, 1f, release))
                    * (1f - Mathf.InverseLerp(0.4f, 1.5f, motor.Speed))
                : 0f;

            if (weight < 0.001f && motor.Grounded && motor.Speed < 0.15f)
            {
                RememberStance(left);
                RememberStance(right);
            }
            Solve(left, weight);
            Solve(right, weight);
        }

        private void RememberStance(Foot foot)
        {
            if (foot.HasStance)
                return;
            foot.Stance = Quaternion.Inverse(motor.transform.rotation) * animator.GetIKRotation(foot.Goal);
            foot.HasStance = true;
        }

        private void Anchor(Foot foot)
        {
            var position = animator.GetIKPosition(foot.Goal);
            var local = motor.transform.InverseTransformPoint(position);
            local.x = foot.Goal == AvatarIKGoal.LeftFoot
                ? Mathf.Clamp(local.x, -0.22f, -0.07f)
                : Mathf.Clamp(local.x, 0.07f, 0.22f);
            local.z = Mathf.Clamp(local.z, -0.13f, 0.19f);
            position = motor.transform.TransformPoint(local);
            Vector3 ray = new Vector3(position.x, motor.transform.position.y + 0.55f, position.z);
            foot.HasFloor = Physics.Raycast(ray, Vector3.down, out var hit, 0.95f,
                floorMask, QueryTriggerInteraction.Ignore) && Vector3.Angle(hit.normal, Vector3.up) <= 48f;
            if (!foot.HasFloor)
                return;
            foot.Anchor = hit.point + hit.normal * soleClearance;
            foot.Rotation = foot.HasStance
                ? Quaternion.FromToRotation(Vector3.up, hit.normal) * motor.transform.rotation * foot.Stance
                : animator.GetIKRotation(foot.Goal);
        }

        private void Solve(Foot foot, float weight)
        {
            weight = foot.HasFloor ? weight : 0f;
            animator.SetIKPositionWeight(foot.Goal, weight);
            animator.SetIKRotationWeight(foot.Goal, weight);
            if (weight <= 0f)
                return;
            animator.SetIKPosition(foot.Goal, foot.Anchor);
            animator.SetIKRotation(foot.Goal, foot.Rotation);
        }

        private sealed class Foot
        {
            public readonly AvatarIKGoal Goal;
            public bool HasFloor;
            public Vector3 Anchor;
            public Quaternion Rotation;
            public bool HasStance;
            public Quaternion Stance;

            public Foot(AvatarIKGoal goal) => Goal = goal;
        }
    }
}

