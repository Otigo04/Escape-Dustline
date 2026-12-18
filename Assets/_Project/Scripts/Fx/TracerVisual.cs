using UnityEngine;

namespace Dustline.Fx
{
    // The look of a bullet: a bright, thin core that points along the flight, and a glowing trail that fades behind it.
    // Replaces the old ball (its renderers are switched off). Detach() lets the trail fade out where the bullet ended.
    internal sealed class TracerVisual : MonoBehaviour
    {
        LineRenderer line;
        TrailRenderer trail;
        Vector3 direction;
        Vector3 start;
        float length;

        public void Setup(Material beam, Color core, Color glow, float width, float maxLength, Vector3 flightDirection)
        {
            foreach (MeshRenderer r in GetComponentsInChildren<MeshRenderer>())
                r.enabled = false;

            direction = flightDirection.normalized;
            start = transform.position;
            length = maxLength;

            var lineObject = new GameObject("Tracer Core");
            lineObject.transform.SetParent(transform, false);
            line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.sharedMaterial = beam;
            line.widthMultiplier = width;
            line.alignment = LineAlignment.View;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(glow, 0f), new GradientColorKey(core, 0.8f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.7f), new GradientAlphaKey(1f, 1f) });
            line.colorGradient = gradient;
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.25f), new Keyframe(0.85f, 1f), new Keyframe(1f, 0.7f));

            var trailObject = new GameObject("Tracer Trail");
            trailObject.transform.SetParent(transform, false);
            trail = trailObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = beam;
            trail.time = 0.14f;
            trail.minVertexDistance = 0.06f;
            trail.widthMultiplier = width * 3.2f;
            trail.alignment = LineAlignment.View;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            var trailGradient = new Gradient();
            trailGradient.SetKeys(
                new[] { new GradientColorKey(glow, 0f), new GradientColorKey(glow, 1f) },
                new[] { new GradientAlphaKey(0.75f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = trailGradient;
            trail.Clear();
        }

        void LateUpdate()
        {
            if (line == null)
                return;

            Vector3 head = transform.position;
            // right after the muzzle the tail is shorter, so the streak grows out of the gun instead of starting behind it
            float travelled = Vector3.Dot(head - start, direction);
            float l = Mathf.Clamp(travelled + 0.12f, 0.1f, length);
            line.SetPosition(0, head - direction * l);
            line.SetPosition(1, head + direction * 0.06f);
        }

        // The bullet is gone: the trail stays behind and fades, the core goes out.
        public void Detach()
        {
            if (line != null)
                line.enabled = false;
            if (trail == null)
                return;

            trail.emitting = false;
            trail.transform.SetParent(null, true);
            Destroy(trail.gameObject, trail.time + 0.05f);
        }
    }
}
