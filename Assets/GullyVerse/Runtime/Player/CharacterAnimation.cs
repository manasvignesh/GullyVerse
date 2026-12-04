using UnityEngine;

namespace GullyVerse
{
    [RequireComponent(typeof(CharacterMotor), typeof(CharacterInput))]
    public sealed class CharacterAnimation : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        private CharacterMotor motor;
        private CharacterInput input;

        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int Grounded = Animator.StringToHash("Grounded");
        private static readonly int Jump = Animator.StringToHash("Jump");
        private static readonly int Land = Animator.StringToHash("Land");
        private static readonly int Wave = Animator.StringToHash("Wave");
        private static readonly int Interact = Animator.StringToHash("Interact");

        public void SetAnimator(Animator characterAnimator) => animator = characterAnimator;

        private void Awake()
        {
            motor = GetComponent<CharacterMotor>();
            input = GetComponent<CharacterInput>();
            if (animator != null)
                animator.applyRootMotion = false;
        }

        private void Update()
        {
            if (animator == null || animator.runtimeAnimatorController == null)
                return;

            animator.SetFloat(Speed, motor.Speed, 0.075f, Time.deltaTime);
            animator.SetBool(Grounded, motor.Grounded);
            if (motor.JumpedThisFrame)
            {
                animator.ResetTrigger(Land);
                animator.SetTrigger(Jump);
            }
            if (motor.LandedThisFrame)
            {
                animator.ResetTrigger(Jump);
                animator.SetTrigger(Land);
            }
            if (motor.Grounded && motor.Speed < 0.25f)
            {
                if (input.Wave)
                    animator.SetTrigger(Wave);
                else if (input.Interact)
                    animator.SetTrigger(Interact);
            }
            else
            {
                animator.ResetTrigger(Wave);
                animator.ResetTrigger(Interact);
            }
        }
    }
}
