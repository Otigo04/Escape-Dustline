using System.Collections.Generic;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Plans the clutter inside one placed building (InteriorPlanner): what the model already has inside (beds, pews,
    // counters) and the containers are kept free, the rest goes along the walls. Call on the fresh instance, before its
    // meshes are merged. The spots stand on the lowered floor (MapFloor.StandHeight); the builder places them with the dressing.
    public static class InteriorDressing
    {
        const float ContainerRoom = 1.7f;
        const float TallestInside = 2.6f;

        public static List<PropSpot> Plan(GameObject building, Vector3 center, float yaw, Vector2 size, string theme, IEnumerable<Vector3> containers, string seedKey, bool valeriaKit = true, IList<float> doorXs = null)
        {
            Quaternion toLocal = Quaternion.Euler(0f, -yaw, 0f);
            float hx = size.x * 0.5f - 0.3f, hz = size.y * 0.5f - 0.3f;
            var blocked = new List<Rect>();
            foreach (MeshRenderer r in building.GetComponentsInChildren<MeshRenderer>(true))
            {
                string n = r.name;
                if (n.StartsWith("COL_") || n.StartsWith("Floor") || n.StartsWith("Wall") && !n.Contains("Partition") || n.StartsWith("Deco_Roof") || n.StartsWith("Deco_Gable"))
                    continue;
                Bounds b = r.bounds;
                if (b.size.y < 0.06f || b.min.y > TallestInside)
                    continue;
                Rect local = LocalRect(b, center, toLocal);
                // only what stands in the room, not the windows and frames on the walls
                if (Mathf.Abs(local.center.x) > hx || Mathf.Abs(local.center.y) > hz)
                    continue;
                blocked.Add(local);
            }

            foreach (Vector3 c in containers)
            {
                Vector3 l = toLocal * (c - center);
                blocked.Add(new Rect(l.x - ContainerRoom * 0.5f, l.z - ContainerRoom * 0.5f, ContainerRoom, ContainerRoom));
            }

            int count = InteriorPlanner.CountFor(size);
            List<InteriorPlanner.Piece> wanted = InteriorPlanner.Pieces(theme, count + 2, name => ValeriaKit.Info(name).Size);
            // the Suburbs builder only knows the Suburbs kit (no hay there)
            if (!valeriaKit)
                wanted.RemoveAll(p => !SuburbsKit.Props.ContainsKey(p.Name));
            var random = new System.Random(StableHash(seedKey));
            var spots = new List<PropSpot>();
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            foreach (InteriorPlanner.Placement p in InteriorPlanner.Plan(size, blocked, wanted, random, doorXs))
            {
                if (spots.Count >= count)
                    break;
                Vector3 world = center + turn * new Vector3(p.Center.x, 0f, p.Center.y);
                // the barrels fill less of their room than planned: up to the wall, or a gap stays behind them that nobody fits into
                if (p.Name == "Barrels_Group")
                    world += Quaternion.Euler(0f, yaw + p.Yaw, 0f) * Vector3.back * 0.4f;
                world.y = MapFloor.StandHeight(true);
                spots.Add(new PropSpot(p.Name, world, yaw + p.Yaw));
            }

            return spots;
        }

        static Rect LocalRect(Bounds b, Vector3 center, Quaternion toLocal)
        {
            float xMin = float.MaxValue, xMax = float.MinValue, zMin = float.MaxValue, zMax = float.MinValue;
            foreach (float x in new[] { b.min.x, b.max.x })
            foreach (float z in new[] { b.min.z, b.max.z })
            {
                Vector3 l = toLocal * (new Vector3(x, 0f, z) - new Vector3(center.x, 0f, center.z));
                xMin = Mathf.Min(xMin, l.x);
                xMax = Mathf.Max(xMax, l.x);
                zMin = Mathf.Min(zMin, l.z);
                zMax = Mathf.Max(zMax, l.z);
            }

            return new Rect(xMin, zMin, xMax - xMin, zMax - zMin);
        }

        // the same number on every machine and every run (string.GetHashCode may differ between runtimes)
        public static int StableHash(string text)
        {
            unchecked
            {
                int hash = 17;
                foreach (char ch in text)
                    hash = hash * 31 + ch;
                return hash;
            }
        }
    }
}
