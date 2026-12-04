using UnityEngine;

namespace GullyVerse.Cricket
{
    internal sealed class CricketCamera
    {
        private readonly Camera lens;
        private readonly float previousFov;
        private Vector3 entryPosition;
        private Quaternion entryRotation;
        private float age;

        public CricketCamera(Camera lens)
        {
            this.lens = lens;
            previousFov = lens.fieldOfView;
            RestartBlend();
        }

        public void RestartBlend()
        {
            entryPosition = lens.transform.position;
            entryRotation = lens.transform.rotation;
            age = 0f;
        }

        public void Place(bool batting, TennisBall ball, bool live, float dt,bool refined = false,bool reducedMotion = false)
        {
            age += dt;
            Vector3 focus = batting ? new Vector3(31.9f,.72f,3.02f) : new Vector3(28.3f,.69f,3.05f);
            Vector3 desired = batting ? new Vector3(40.95f,2.22f,4.55f) : new Vector3(16.65f,2.18f,4.24f);
            if (refined)
            {
                desired = batting ? new Vector3(40.76f,2.45f,4.26f) : new Vector3(16.35f,2.40f,4.66f);
                focus.y = batting ? .69f : .77f;
            }
            if (live && ball.Hit && !reducedMotion)
                focus = Vector3.Lerp(focus, new Vector3(ball.Position.x,Mathf.Clamp(ball.Position.y,.55f,2f),ball.Position.z),
                    refined ? Mathf.SmoothStep(0,1,Mathf.InverseLerp(.10f,1.20f,ball.ShotAge))*.49f :
                    Mathf.Clamp01(ball.ShotAge * 1.4f) * .73f);
            Vector3 offset = desired - focus;
            if (Physics.SphereCast(focus,.17f,offset.normalized,out var hit,offset.magnitude,1,QueryTriggerInteraction.Ignore))
                desired = focus + offset.normalized * Mathf.Max(.35f,hit.distance - .17f);
            float entry = Mathf.SmoothStep(0f,1f,age/(reducedMotion ? .25f : .60f));
            Vector3 transition = Vector3.Lerp(entryPosition, desired, entry);
            if (Physics.CheckSphere(transition,.16f,1,QueryTriggerInteraction.Ignore))
                transition = desired;
            lens.transform.SetPositionAndRotation(transition,
                Quaternion.Slerp(entryRotation,Quaternion.LookRotation(focus-desired,Vector3.up),entry));
            lens.fieldOfView = Mathf.Lerp(previousFov,batting ? 47f : 46f,entry);
        }

        public void RestoreLens() => lens.fieldOfView = previousFov;
    }
}
