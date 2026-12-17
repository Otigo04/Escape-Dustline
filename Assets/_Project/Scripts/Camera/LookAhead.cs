using UnityEngine;

namespace Dustline.CameraRig
{
    // Shifts the camera focus a little way in the direction the target looks,
    // with a slow ease so turning around never makes the view jump.
    public class LookAhead
    {
        readonly float smoothTime;
        Vector3 offset;
        Vector3 velocity;

        public LookAhead(float smoothTime = 0.55f) => this.smoothTime = smoothTime;

        public Vector3 Offset => offset;

        // distance = how far ahead of the target the focus sits, in meters.
        public Vector3 Update(Transform target, float distance, float deltaTime)
        {
            Vector3 wanted = Vector3.zero;
            if (target != null && distance > 0.001f)
            {
                Vector3 flat = Vector3.ProjectOnPlane(target.forward, Vector3.up);
                if (flat.sqrMagnitude > 0.0001f)
                    wanted = flat.normalized * distance;
            }

            offset = Vector3.SmoothDamp(offset, wanted, ref velocity, smoothTime, Mathf.Infinity, deltaTime);
            return offset;
        }

        public void Reset()
        {
            offset = Vector3.zero;
            velocity = Vector3.zero;
        }
    }
}
