using UnityEngine;

namespace GullyVerse
{
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(-20)]
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private CharacterInput input;
        [SerializeField] private LayerMask worldCollision = 1;
        [SerializeField, Range(1f, 8f)] private float distance = 3.15f;
        [SerializeField] private float pivotHeight = 1.15f;
        [SerializeField] private float faceHeight = 1.28f;
        [SerializeField] private float followTime = 0.075f;
        [SerializeField] private float collisionRadius = 0.19f;
        [SerializeField] private float yaw;
        [SerializeField] private float pitch = 11f;
        [SerializeField] private bool wallShoulderAssist;

        private Vector3 anchor;
        private Vector3 anchorVelocity;
        private float resolvedDistance;
        private float distanceVelocity;
        private float inspectionAngle;
        private float inspectionPitch;
        private bool faceCloseup;
        private bool placed;
        private float shoulderYaw;
        private float resumeTime;
        private Vector3 resumePosition;
        private Quaternion resumeRotation;

        public float Yaw => yaw;
        public bool IsInspecting { get; private set; }

        public void SetTarget(Transform followTarget, CharacterInput controls)
        {
            target = followTarget;
            input = controls;
            placed = false;
        }

        public void SetOrbit(float degrees, float tilt)
        {
            yaw = Mathf.Repeat(degrees, 360f);
            pitch = Mathf.Clamp(tilt, -27f, 68f);
        }

        internal void BlendFromActivity()
        {
            resumePosition = transform.position;
            resumeRotation = transform.rotation;
            resumeTime = .45f;
            placed = false;
        }

        private void Update()
        {
            if (target == null || input == null)
                return;

            if (input.Inspect)
                SetInspection(!IsInspecting);

            Vector2 look = input.LookDegrees;
            if (IsInspecting)
            {
                inspectionAngle = Mathf.Repeat(inspectionAngle + look.x, 360f);
                inspectionPitch = Mathf.Clamp(inspectionPitch - look.y, -22f, 45f);
            }
            else
            {
                yaw = Mathf.Repeat(yaw + look.x, 360f);
                pitch = Mathf.Clamp(pitch - look.y, -27f, 68f);
            }
        }

        public void SetInspection(bool active)
        {
            IsInspecting = active;
            if (active)
                SetInspectionView(180f, false);
            else
                placed = false;
        }

        public void SetInspectionView(float angle, bool face, bool snap = true)
        {
            IsInspecting = true;
            inspectionAngle = angle;
            inspectionPitch = face ? 0f : 8f;
            faceCloseup = face;
            if (snap)
                placed = false;
        }

        private void LateUpdate()
        {
            if (target == null)
                return;

            bool closeup = IsInspecting && faceCloseup;
            float height = closeup ? faceHeight : IsInspecting ? pivotHeight * 0.67f : pivotHeight;
            float desiredDistance = closeup ? 0.65f : IsInspecting ? 2.9f : distance;
            Vector3 desiredAnchor = target.position + Vector3.up * height;
            Quaternion rotation = IsInspecting
                ? Quaternion.Euler(inspectionPitch, target.eulerAngles.y + inspectionAngle, 0f)
                : Quaternion.Euler(pitch, yaw, 0f);

            if (!placed)
            {
                anchor = desiredAnchor;
                anchorVelocity = Vector3.zero;
                distanceVelocity = 0f;
                resolvedDistance = desiredDistance;
                placed = true;
            }
            anchor = Vector3.SmoothDamp(anchor, desiredAnchor, ref anchorVelocity, followTime);
            if (Physics.Linecast(desiredAnchor, anchor, worldCollision, QueryTriggerInteraction.Ignore))
            {
                anchor = desiredAnchor;
                anchorVelocity = Vector3.zero;
            }

            float normalDistance = ProbeDistance(rotation, desiredDistance, collisionRadius);
            if (wallShoulderAssist && !IsInspecting)
            {
                float aim = normalDistance < 1.16f ? FindWallShoulder(rotation, desiredDistance) : 0f;
                shoulderYaw = Mathf.MoveTowardsAngle(shoulderYaw, aim, 530f * Time.deltaTime);
                rotation = Quaternion.AngleAxis(shoulderYaw,Vector3.up) * rotation;
                desiredDistance = ProbeDistance(rotation, desiredDistance,
                    Mathf.Abs(Mathf.DeltaAngle(shoulderYaw,0f)) > 18f ? .11f : collisionRadius);
            }
            else
            {
                shoulderYaw=0;
                desiredDistance=normalDistance;
            }
            Vector3 back=rotation*Vector3.back;
            if (desiredDistance < resolvedDistance)
            {
                resolvedDistance = desiredDistance;
                distanceVelocity = 0f;
            }
            else
            {
                resolvedDistance = Mathf.SmoothDamp(resolvedDistance, desiredDistance, ref distanceVelocity, 0.17f);
            }

            Vector3 position = anchor + back * resolvedDistance;
            if (resumeTime > 0f)
            {
                resumeTime = Mathf.Max(0f,resumeTime - Time.deltaTime);
                float blend = Mathf.SmoothStep(0f,1f,1f-resumeTime/.45f);
                Vector3 candidate = Vector3.Lerp(resumePosition,position,blend);
                if (!Physics.CheckSphere(candidate,collisionRadius,worldCollision,QueryTriggerInteraction.Ignore))
                {
                    position = candidate;
                    rotation = Quaternion.Slerp(resumeRotation,rotation,blend);
                }
            }
            transform.SetPositionAndRotation(position, rotation);
        }

        private float ProbeDistance(Quaternion angle, float length, float radius)
        {
            if (Physics.SphereCast(anchor,radius,angle*Vector3.back,out var hit,length,
                    worldCollision,QueryTriggerInteraction.Ignore))
                return Mathf.Max(.05f,hit.distance-.035f);
            return length;
        }

        private float FindWallShoulder(Quaternion forward,float distance)
        {
            float sign=Mathf.DeltaAngle(0,shoulderYaw)<0 ? -1f : 1f;
            for (int turn=0;turn<2;turn++)
            {
                float offset=sign*104f;
                var rotation=Quaternion.AngleAxis(offset,Vector3.up)*forward;
                if (ProbeDistance(rotation,distance,.11f)>1.75f)
                    return offset;
                sign=-sign;
            }
            return 0f;
        }
    }
}


