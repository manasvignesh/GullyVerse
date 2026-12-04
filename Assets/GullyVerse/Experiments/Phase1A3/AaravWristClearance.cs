using UnityEngine;

namespace GullyVerse.Experiments
{
    [RequireComponent(typeof(Animator))]
    public sealed class AaravWristClearance : MonoBehaviour
    {
        private Animator animator;
        private Transform character;
        private Transform chest;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            character = GetComponentInParent<CharacterMotor>()?.transform;
            chest = animator.GetBoneTransform(HumanBodyBones.Chest);
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0 || character == null)
                return;

            Constrain(AvatarIKGoal.LeftHand, -1f);
            Constrain(AvatarIKGoal.RightHand, 1f);
        }

        private void Constrain(AvatarIKGoal goal, float side)
        {
            animator.SetIKPositionWeight(goal, 0f);
            Vector3 hand = character.InverseTransformPoint(animator.GetIKPosition(goal));
            Vector3 center = character.InverseTransformPoint(chest.position);
            float height = hand.y - center.y;
            if (height < -.38f || height > .075f)
                return;

            float offsetX = hand.x - center.x;
            float offsetZ = hand.z - center.z;
            float toSide = .177f - Mathf.Abs(offsetX);
            float toFront = .158f - offsetZ;
            float toBack = .124f + offsetZ;
            if (toSide <= 0f || toFront <= 0f || toBack <= 0f)
                return;

            if (toSide <= toFront && toSide <= toBack)
                hand.x = center.x + (Mathf.Abs(offsetX) > .035f ? Mathf.Sign(offsetX) : side) * .177f;
            else
                hand.z = center.z + (toFront < toBack ? .158f : -.124f);

            animator.SetIKPositionWeight(goal, 1f);
            animator.SetIKPosition(goal, character.TransformPoint(hand));
        }
    }
}

