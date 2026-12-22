using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Puts up the models of ForestContent, and finds the parts in them and in the scene by their names.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ForestModels
    {
        static ForestContent content;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => content = null;

        // a place of the layout (x, z) as a point on the ground
        public static Vector3 Ground(Vector2 at) => new Vector3(at.x, 0f, at.y);

        // null when it is not in the content
        public static GameObject Prefab(string model)
        {
            if (content == null)
                content = ForestContent.Load();
            return content != null ? content.Get(model) : null;
        }

        // A copy without colliders to bump into, or null. solid: it keeps them.
        public static Transform Make(string model, Transform parent, Vector3 at, float yaw, bool solid = false)
        {
            GameObject prefab = Prefab(model);
            if (prefab == null)
                return null;
            Transform made = Object.Instantiate(prefab, at, Quaternion.Euler(0f, yaw, 0f), parent).transform;
            made.name = model;
            foreach (Collider c in made.GetComponentsInChildren<Collider>(true))
                c.enabled &= solid;
            foreach (Renderer r in made.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.StartsWith("COL_", System.StringComparison.Ordinal))
                    r.enabled = false;
                r.renderingLayerMask |= NightFill.FillLayer;
            }
            return made;
        }

        // Everything in the scene whose name starts like this, within a distance.
        public static void InScene(string prefix, Vector3 around, float within, List<Transform> into)
        {
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
            {
                if (!t.name.StartsWith(prefix, System.StringComparison.Ordinal))
                    continue;
                Vector3 d = t.position - around;
                if (d.x * d.x + d.z * d.z <= within * within)
                    into.Add(t);
            }
        }

        // The mesh and material of a part, or of the whole model when it is a single mesh. False when it has none.
        public static bool MeshOf(GameObject prefab, string part, out Mesh mesh, out Material material, out Matrix4x4 at)
        {
            mesh = null;
            material = null;
            at = Matrix4x4.identity;
            if (prefab == null)
                return false;
            Transform root = prefab.transform;
            foreach (MeshFilter filter in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || filter.name.StartsWith("COL_", System.StringComparison.Ordinal) || !filter.TryGetComponent(out MeshRenderer renderer) || part != null && !Under(filter.transform, part))
                    continue;
                mesh = filter.sharedMesh;
                material = renderer.sharedMaterial;
                at = root.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                return true;
            }
            return false;
        }

        static bool Under(Transform t, string part)
        {
            for (; t != null; t = t.parent)
                if (t.name.StartsWith(part, System.StringComparison.Ordinal))
                    return true;
            return false;
        }

        public static Light Lamp(Transform parent, string name, Vector3 at, Color color, float range, float intensity)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.position = at;
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            return light;
        }
    }
}
