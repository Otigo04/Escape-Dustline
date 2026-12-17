using UnityEngine;

namespace Dustline.CameraRig
{
    // Shifts the camera focus a little way in a direction (where the player aims), with a slow ease
    // so starting, stopping or turning never makes the view jump. Zero direction eases back to the center.
    public class LookAhead
    {
        readonly float smoothTime;
        Vector3 offset;
        Vector3 velocity;

        public LookAhead(float smoothTime = 0.7f) => this.smoothTime = smoothTime;

        public Vector3 Offset => offset;

        // distance = how far ahead of the target the focus sits, in meters.
        public Vector3 Update(Vector3 direction, float distance, float deltaTime)
        {
            Vector3 wanted = Vector3.zero;
            Vector3 flat = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (distance > 0.001f && flat.sqrMagnitude > 0.0001f)
                wanted = flat.normalized * distance;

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
