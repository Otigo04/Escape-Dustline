using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using Dustline.World;
using Unity.AI.Navigation;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Makes a StoreyBuilding out of a house with a real upper floor (tools/blender/kit2/houses.py: _two_storey). In the
    // model the parts of the upper floor are called Up_*, the flight Stair*, the roof Deco_Roof* and Deco_Gable*; everything
    // else belongs to the ground floor. Only for houses whose walls run along x and z: StoreyBuilding knows no others.
    public static class TwoStoreyHouse
    {
        const string Up = "Up_";
        static readonly string[] Inside = { "Floor", "Room_", "Rail", "Wall_Partition", "Wall_DoorPost", "Deco_Rug" };

        // Where a part goes, as "L0 Wall_S": the storey and the name below it. center, yaw and size are the house.
        public static System.Func<Renderer, string> Groups(Vector3 center, float yaw, Vector2 size)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f), back = Quaternion.Inverse(turn);
            return r => Group(r.name, back * (r.bounds.center - center), size, turn);
        }

        public static string Group(string name, Vector3 local, Vector2 size, Quaternion turn)
        {
            if (name.StartsWith("Deco_Roof") || name.StartsWith("Deco_Gable"))
                return "Roof Roof";
            bool up = name.StartsWith(Up);
            string level = up ? "L1 " : "L0 ", part = up ? name.Substring(Up.Length) : name;
            if (part.StartsWith("Stair"))
                return level + "Stair";
            if (Inside.Any(part.StartsWith))
                return level + "Rooms";
            bool ends = Mathf.Abs(local.z) / size.y >= Mathf.Abs(local.x) / size.x;
            Vector3 way = turn * (ends ? new Vector3(0f, 0f, Mathf.Sign(local.z)) : new Vector3(Mathf.Sign(local.x), 0f, 0f));
            return level + "Wall_" + (Mathf.Abs(way.z) > Mathf.Abs(way.x) ? way.z > 0f ? "N" : "S" : way.x > 0f ? "E" : "W");
        }

        // Call after the parts are merged into the groups above.
        public static StoreyBuilding Assemble(GameObject house, Vector3 center, float yaw, Vector2 size)
        {
            var levels = new Dictionary<string, Transform>();
            foreach (string name in new[] { "L0", "L1", "Roof" })
            {
                Transform level = new GameObject(name).transform;
                level.SetParent(house.transform, false);
                levels[name] = level;
            }
            foreach (MeshRenderer part in house.GetComponentsInChildren<MeshRenderer>(true))
            {
                int gap = part.name.IndexOf(' ');
                if (part.transform.parent != house.transform || gap < 0 || !levels.TryGetValue(part.name.Substring(0, gap), out Transform level))
                    continue;
                part.name = part.name.Substring(gap + 1);
                part.transform.SetParent(level, true);
            }

            // the kit marks everything solid as not walkable, but these are the ways up
            foreach (BoxCollider box in house.GetComponentsInChildren<BoxCollider>(true))
                if ((box.name.StartsWith("COL_Up_Deck") || box.name.StartsWith("COL_Ramp")) && box.TryGetComponent(out NavMeshModifier modifier))
                    Object.DestroyImmediate(modifier);

            bool turned = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.5f;
            Vector2 span = turned ? new Vector2(size.y, size.x) : size;
            var building = house.AddComponent<StoreyBuilding>();
            building.Setup(new Rect(center.x - span.x * 0.5f, center.z - span.y * 0.5f, span.x, span.y), 2, false);
            return building;
        }
    }
}
