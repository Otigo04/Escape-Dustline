using System.Linq;
using Dustline.Raid;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Hangs the door leaves of a placed house (tools/blender/kit2/houses.py: door) on hinges. The models have them standing
    // open into the room without any collision: one walked straight through. Run it on the fresh instance, before the
    // meshes are merged; the hinge is called Anim_, so the merge leaves the leaf alone.
    public static class SwingDoorBuilder
    {
        const string Leaf = "Deco_DoorLeaf";

        // Returns how many leaves hang. center, yaw and size are the house, doors its openings (x of the middle).
        public static int Hang(GameObject building, Vector3 center, float yaw, Vector2 size, SuburbsLayout.HouseDoor[] doors)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f), back = Quaternion.Inverse(turn);
            var leaves = building.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => r.name.StartsWith(Leaf) && !r.name.StartsWith(Leaf + "_")).ToArray();
            if (leaves.Length == 0)
                return 0;
            if (PrefabUtility.IsPartOfPrefabInstance(building))
                PrefabUtility.UnpackPrefabInstance(building, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            MeshRenderer[] glass = building.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name.StartsWith(Leaf + "_")).ToArray();

            int hung = 0;
            foreach (MeshRenderer leaf in leaves)
            {
                Bounds b = LocalBounds(leaf, center, back);
                // only leaves that stand open into the room: thin across, deep along
                if (b.size.x > 0.2f || b.size.z < 0.5f || b.center.z > size.y * 0.5f)
                    continue;
                float doorX = doors.OrderBy(d => Mathf.Abs(d.X - b.center.x)).First().X;
                bool west = b.center.x < doorX;

                var hinge = new GameObject("Anim_DoorLeaf").transform;
                hinge.SetParent(building.transform, false);
                hinge.SetPositionAndRotation(center + turn * new Vector3(b.center.x, b.min.y, b.max.z), turn);
                foreach (MeshRenderer part in glass.Where(g => g != null && LocalBounds(g, center, back).Intersects(b)).Append(leaf))
                {
                    part.transform.SetParent(hinge, true);
                    GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);
                }

                // the box hangs on the hinge, so it does not depend on the axes of the model
                var solid = new GameObject("Leaf Solid");
                solid.transform.SetParent(hinge, false);
                solid.transform.SetPositionAndRotation(hinge.position, turn);
                var box = solid.AddComponent<BoxCollider>();
                Vector3 scale = solid.transform.lossyScale;
                box.center = Over(new Vector3(0f, b.size.y * 0.5f, -b.size.z * 0.5f), scale);
                box.size = Over(new Vector3(0.08f, b.size.y, b.size.z), scale);
                // it always opens, so the ways lead through it
                solid.AddComponent<NavMeshModifier>().ignoreFromBuild = true;

                // from "into the room" to "across the opening": the free edge goes to the middle of the door
                Vector3 opening = building.transform.InverseTransformPoint(center + turn * new Vector3(doorX, 1f, size.y * 0.5f));
                hinge.gameObject.AddComponent<SwingDoor>().Setup(west ? -90f : 90f, opening, box);
                hung++;
            }

            return hung;
        }

        // The leaves that stand open for good (OpenDoorLeaves) get their collision. building: fresh at its place, turned by yaw.
        public static void Solid(GameObject building, string model, float yaw)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            foreach (OpenDoorLeaves.Leaf leaf in OpenDoorLeaves.Of(model))
            {
                var go = new GameObject("COL_DoorLeaf");
                go.transform.SetParent(building.transform, false);
                go.transform.SetPositionAndRotation(building.transform.position + turn * leaf.Center, turn * Quaternion.Euler(0f, leaf.Yaw, 0f));
                go.AddComponent<BoxCollider>().size = Over(leaf.Size, go.transform.lossyScale);
                SuburbsGeometry.NotWalkable(go);
            }
        }

        static Vector3 Over(Vector3 v, Vector3 scale) => new Vector3(v.x / Mathf.Abs(scale.x), v.y / Mathf.Abs(scale.y), v.z / Mathf.Abs(scale.z));

        static Bounds LocalBounds(MeshRenderer renderer, Vector3 center, Quaternion back)
        {
            Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            Bounds own = mesh.bounds, all = default;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = own.center + Vector3.Scale(own.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1));
                Vector3 p = back * (renderer.transform.TransformPoint(corner) - center);
                if (i == 0)
                    all = new Bounds(p, Vector3.zero);
                else
                    all.Encapsulate(p);
            }
            return all;
        }
    }
}
