using System.Collections.Generic;
using Dustline.Combat;
using Dustline.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Raid
{
    // Finds what the scene builder placed (by the name of its model) and the small things all parts of the depot share:
    // moving a body, putting it beside a track, text in the world.
    public static class DepotParts
    {
        // the middle of a body above its feet, at scale 1
        public const float Middle = 1.1f;
        const float SideRoom = 0.85f;

        // The roots of all placed pieces whose name starts like this, not the parts of the same name inside them.
        public static List<Transform> All(string prefix)
        {
            var found = new List<Transform>();
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
                if (Is(t, prefix) && (t.parent == null || !Is(t.parent, prefix)))
                    found.Add(t);
            return found;
        }

        public static bool Is(Transform t, string prefix) => t.name.StartsWith(prefix, System.StringComparison.Ordinal);

        // All children, at any depth, whose name starts like this.
        public static void Children(Transform root, string prefix, List<Transform> into)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t != root && Is(t, prefix))
                    into.Add(t);
        }

        public static Bounds BoundsOf(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                return new Bounds(root.position, Vector3.one);
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers)
                b.Encapsulate(r.bounds);
            return b;
        }

        public static float Feet(Transform body) => body.position.y - Middle * body.lossyScale.y;

        // Stands on the ground, not on a wagon or the platform.
        public static bool OnGround(Transform body) => Feet(body) < 0.6f;

        public static void Move(Transform body, Vector3 to)
        {
            body.TryGetComponent(out CharacterController controller);
            bool on = controller != null && controller.enabled;
            if (on)
                controller.enabled = false;
            body.position = to;
            if (on)
                controller.enabled = true;
        }

        // Puts a body on the ground next to something that lies along x (z: its middle), on the side it is on if there is
        // room there, else on the other one. Returns the side.
        public static float PutBeside(Transform body, float z, float halfWidth, float side = 0f)
        {
            Vector3 p = body.position;
            if (side == 0f)
                side = p.z < z ? -1f : 1f;
            float out_ = halfWidth + SideRoom;
            float y = Middle * body.lossyScale.y + 0.05f;
            var beside = new Vector3(p.x, y, z + side * out_);
            var other = new Vector3(p.x, y, z - side * out_);
            if (Blocked(beside) && !Blocked(other))
            {
                side = -side;
                beside = other;
            }
            Move(body, beside);
            return side;
        }

        public static bool Blocked(Vector3 at) => Physics.CheckSphere(at + Vector3.up * 0.1f, 0.35f, ~0, QueryTriggerInteraction.Ignore);

        // Text in the world, flat, reads from the side the camera is on. One draw call.
        public static TextMesh Text(Transform parent, string name, Vector3 at, Quaternion rotation, float height, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, rotation);
            var text = go.AddComponent<TextMesh>();
            Font font = GameFont.Legacy;
            text.font = font;
            text.fontSize = 96;
            // a capital is about 0.7 of the font size, and ten units of character size are one meter
            text.characterSize = height * 10f / (96f * 0.7f);
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = color;
            var renderer = go.GetComponent<MeshRenderer>();
            if (font != null)
                renderer.sharedMaterial = font.material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return text;
        }

        // The direction the camera looks: text turned like this can be read.
        public static Quaternion Facing => Camera.main != null ? Camera.main.transform.rotation : Quaternion.Euler(45f, 45f, 0f);
    }
}
