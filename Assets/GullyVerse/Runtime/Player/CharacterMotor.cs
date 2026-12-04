using UnityEngine;

namespace GullyVerse
{
    [RequireComponent(typeof(CharacterController), typeof(CharacterInput))]
    [DefaultExecutionOrder(-10)]
    public sealed class CharacterMotor : MonoBehaviour
    {
        [SerializeField] private ThirdPersonCamera view;
        [SerializeField, Min(0.1f)] private float walkSpeed = 1.45f;
        [SerializeField, Min(0.1f)] private float runSpeed = 3.35f;
        [SerializeField, Min(0.1f)] private float sprintSpeed = 5.1f;
        [SerializeField, Min(0.1f)] private float acceleration = 13f;
        [SerializeField, Min(0.1f)] private float deceleration = 19f;
        [SerializeField, Min(0.1f)] private float turnTime = 0.09f;
        [SerializeField, Min(0.1f)] private float gravity = 20f;
        [SerializeField, Min(0.1f)] private float jumpHeight = 0.65f;
        [SerializeField] private float groundGrace = 0.09f;
        [SerializeField] private float jumpBuffer = 0.12f;

        private CharacterController controller;
        private CharacterInput input;
        private Vector3 spawnPosition;
        private Vector3 planarVelocity;
        private float verticalSpeed;
        private float angularSpeed;
        private float groundTime = float.NegativeInfinity;
        private float jumpPressedTime = float.NegativeInfinity;
        private bool jumpedSinceGrounded;
        internal bool ServerDriven { get; set; }

        public bool Grounded { get; private set; }
        public bool JumpedThisFrame { get; private set; }
        public bool LandedThisFrame { get; private set; }
        public float Speed { get; private set; }
        public float WalkSpeed => walkSpeed;
        public float RunSpeed => runSpeed;
        public float SprintSpeed => sprintSpeed;

        public void SetView(ThirdPersonCamera cameraRig) => view = cameraRig;

        internal void ResetAfterActivity()
        {
            planarVelocity = Vector3.zero;
            verticalSpeed = angularSpeed = Speed = 0f;
            groundTime = jumpPressedTime = float.NegativeInfinity;
            Grounded = jumpedSinceGrounded = JumpedThisFrame = LandedThisFrame = false;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            input = GetComponent<CharacterInput>();
            spawnPosition = transform.position;
        }

        private void Update()
        {
            if (ServerDriven) return;
            bool inspecting = view != null && view.IsInspecting;
            Move(inspecting ? Vector2.zero : input.Movement, view != null ? view.Yaw : 0f,
                input.Walk,input.Sprint,input.Jump,inspecting,Time.time,Time.deltaTime);
        }

        internal void Move(Vector2 stick,float heading,bool walk,bool sprint,bool jump,bool inspecting,float now,float dt)
        {
            JumpedThisFrame = false;
            LandedThisFrame = false;
            if (dt <= 0f) return;
            if (inspecting)
                jumpPressedTime = float.NegativeInfinity;
            else if (jump)
                jumpPressedTime = now;

            float magnitude = stick.magnitude;
            float topSpeed = walk ? walkSpeed : sprint ? sprintSpeed : runSpeed;
            Vector3 direction = Quaternion.Euler(0f,heading,0f) * new Vector3(stick.x, 0f, stick.y);
            Vector3 targetVelocity = direction * topSpeed;
            float changeRate = magnitude <= 0f || planarVelocity.sqrMagnitude > targetVelocity.sqrMagnitude
                ? deceleration : acceleration;
            planarVelocity = Vector3.MoveTowards(planarVelocity, targetVelocity, changeRate * (Grounded ? 1f : 0.58f) * dt);

            float priorYaw = transform.eulerAngles.y;
            if (magnitude > 0.05f)
            {
                float targetYaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
                float yaw = Mathf.SmoothDampAngle(priorYaw, targetYaw, ref angularSpeed, turnTime, 720f, dt);
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
            else
            {
                angularSpeed = 0f;
            }
            bool wasGrounded = Grounded;
            if (Grounded && verticalSpeed <= 0f)
                verticalSpeed = -3f;

            if (!inspecting && !jumpedSinceGrounded && now - groundTime <= groundGrace && now - jumpPressedTime <= jumpBuffer)
            {
                verticalSpeed = Mathf.Sqrt(2f * gravity * jumpHeight);
                jumpPressedTime = float.NegativeInfinity;
                jumpedSinceGrounded = true;
                JumpedThisFrame = true;
            }

            float displacementY = (verticalSpeed - 0.5f * gravity * dt) * dt;
            verticalSpeed = Mathf.Max(verticalSpeed - gravity * dt, -27f);
            Vector3 prior = transform.position;
            CollisionFlags flags = controller.Move(planarVelocity * dt + Vector3.up * displacementY);
            if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0f)
                verticalSpeed = 0f;

            Grounded = (flags & CollisionFlags.Below) != 0 && displacementY <= 0f;
            if (Grounded)
            {
                LandedThisFrame = !wasGrounded && (jumpedSinceGrounded || now - groundTime > groundGrace) && !float.IsNegativeInfinity(groundTime);
                groundTime = now;
                jumpedSinceGrounded = false;
            }

            Vector3 actual = transform.position - prior;
            actual.y = 0f;
            Speed = actual.magnitude / dt;
            if (transform.position.y < spawnPosition.y - 8f)
            {
                controller.enabled = false;
                transform.position = spawnPosition;
                controller.enabled = true;
                planarVelocity = Vector3.zero;
                verticalSpeed = 0f;
                groundTime = float.NegativeInfinity;
                Speed = 0f;
            }
        }
    }
}
