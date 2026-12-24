using System.Collections.Generic;
using Dustline.Raid;
using Dustline.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.CameraRig
{
    // The round hole shows where the player is, not what is in the building: a plain dark lies in it over everything
    // between the walls (Resources/Fx/Shade.shader), floor, furniture, lamps, warnings on the ground, whatever mesh they
    // belong to. Who the player really sees through a door or a window is drawn after it, and so are the doors.
    // Inside, the rooms of a floor plan (BuildingCutaway.Rooms) he cannot see into stay dark the same way.
    public partial class OcclusionFader
    {
        const int MarkOrder = 1, FillOrder = 2, SeenOrder = 3;
        // the walls are no thicker, they stay outside of the dark
        public const float ShellThickness = 0.3f, RoomRim = 0.03f;
        // furniture and people end below
        public const float RoomHeight = 2.45f;
        const float ShadeDepth = 0.2f;
        const float ShadeSpeed = 6f;
        static readonly int RoundId = Shader.PropertyToID("_Round");
        static readonly int ShutId = Shader.PropertyToID("_Shut");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        // A room he cannot see into is an unlit room, not a hole in the house: the boards still show a little through a
        // dark that goes with the time of day. Who and what is in there is hidden by itself (HidesInside).
        public const float RoomDark = 0.85f;
        static readonly Color RoomByDay = new Color(0.115f, 0.12f, 0.14f), RoomByNight = new Color(0.035f, 0.04f, 0.055f);

        sealed class Shade
        {
            public GameObject Root;
            public Material Mark, Fill;
            public float Amount;
        }

        Shader shadeShader;
        Mesh shadeMesh;
        readonly List<Shade> shades = new List<Shade>();
        readonly Dictionary<GameObject, List<(Renderer renderer, int order)>> raised = new Dictionary<GameObject, List<(Renderer, int)>>();
        readonly HashSet<GameObject> stillRaised = new HashSet<GameObject>();
        readonly List<GameObject> lower = new List<GameObject>();

        // The inside of a building as a box: between the walls, from below the floor up to the top of the walls.
        public static void InnerBox(Vector3 centre, float yaw, Vector2 size, float rim, float floor, float top, out Vector3 middle, out Quaternion turn, out Vector3 scale)
        {
            float from = floor - ShadeDepth;
            middle = new Vector3(centre.x, (from + top) * 0.5f, centre.z);
            turn = Quaternion.Euler(0f, yaw, 0f);
            scale = new Vector3(Mathf.Max(0.1f, size.x - rim * 2f), Mathf.Max(0.1f, top - from), Mathf.Max(0.1f, size.y - rim * 2f));
        }

        // the walls end here, the roof begins
        static float TopOf(House house)
        {
            if (house.Storeys != null)
                return house.Storeys.transform.position.y + house.Storeys.Storeys * Storeys.Height - 0.15f;
            float top = float.MaxValue;
            for (int side = 0; side < 4; side++)
            {
                // the lowest wall: the others carry a gable
                Renderer wall = house.Cutaway.Wall((WallSide)side);
                if (wall != null)
                    top = Mathf.Min(top, wall.bounds.max.y);
            }
            float ground = GroundOf(house);
            return top < float.MaxValue ? Mathf.Max(ground + 1f, top - 0.1f) : ground + RoomHeight;
        }

        Shade NewShade(Vector3 centre, float yaw, Vector2 size, float rim, float floor, float top, bool round)
        {
            if (shadeShader == null)
                shadeShader = Resources.Load<Shader>("Fx/Shade");
            if (shadeShader == null)
                return null;
            shadeMesh ??= BoxMesh();
            InnerBox(centre, yaw, size, rim, floor, top, out Vector3 middle, out Quaternion turn, out Vector3 scale);
            var s = new Shade { Root = new GameObject("Shade") };
            s.Root.transform.SetPositionAndRotation(middle, turn);
            s.Root.transform.localScale = scale;
            s.Mark = Step(s.Root.transform, "Shade Mark", "UniversalForward", MarkOrder, round);
            s.Fill = Step(s.Root.transform, "Shade Fill", "SRPDefaultUnlit", FillOrder, round);
            s.Root.SetActive(false);
            shades.Add(s);
            return s;
        }

        // Two objects, so the order is certain: all marks, then all fills, then whoever is seen.
        Material Step(Transform parent, string stepName, string passOff, int order, bool round)
        {
            var go = new GameObject(stepName);
            go.transform.SetParent(parent, false);
            // the refresh must not take it for something that hides the player
            go.AddComponent<StaysSolid>();
            go.AddComponent<MeshFilter>().sharedMesh = shadeMesh;
            var r = go.AddComponent<MeshRenderer>();
            var material = new Material(shadeShader) { name = stepName };
            material.SetShaderPassEnabled(passOff, false);
            material.SetFloat(RoundId, round ? 1f : 0f);
            r.sharedMaterial = material;
            r.sortingOrder = order;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return material;
        }

        static Mesh BoxMesh()
        {
            var mesh = new Mesh { name = "Shade" };
            var corners = new Vector3[8];
            for (int i = 0; i < 8; i++)
                corners[i] = new Vector3((i & 1) - 0.5f, (i >> 1 & 1) - 0.5f, (i >> 2 & 1) - 0.5f);
            mesh.vertices = corners;
            mesh.triangles = new[] { 0, 2, 3, 0, 3, 1, 4, 5, 7, 4, 7, 6, 0, 4, 6, 0, 6, 2, 1, 3, 7, 1, 7, 5, 2, 6, 7, 2, 7, 3, 0, 1, 5, 0, 5, 4 };
            mesh.RecalculateBounds();
            return mesh;
        }

        static void Set(Shade s, float amount, bool shut)
        {
            if (s == null)
                return;
            s.Amount = amount;
            if (s.Root.activeSelf != amount > 0f)
                s.Root.SetActive(amount > 0f);
            if (amount <= 0f)
                return;
            s.Mark.SetFloat(FadeId, amount);
            s.Fill.SetFloat(FadeId, amount);
            s.Fill.SetFloat(ShutId, shut ? 1f : 0f);
        }

        static void SetRoom(Shade s, float amount, bool shut)
        {
            Set(s, amount, shut);
            if (s != null && amount > 0f)
                s.Fill.SetColor(ColorId, Color.Lerp(RoomByDay, RoomByNight, DayNightCycle.CurrentDarkness));
        }

        // Every frame, for each building near the player.
        void UpdateShade(House house)
        {
            bool outside = !house.PlayerInside && house.Open > 0f;
            if (outside && house.Shade == null && !house.ShadeTried)
            {
                house.ShadeTried = true;
                Vector3 centre;
                Vector2 size;
                float yaw = 0f;
                if (house.Cutaway != null)
                {
                    centre = house.Cutaway.Center;
                    size = house.Cutaway.Size;
                    yaw = house.Cutaway.Yaw;
                }
                else
                {
                    Rect r = house.Storeys.Footprint;
                    centre = new Vector3(r.center.x, 0f, r.center.y);
                    size = r.size;
                }
                house.Shade = NewShade(centre, yaw, size, ShellThickness, GroundOf(house), TopOf(house), true);
            }
            // while he sees somebody or something in there the box stays open: it is drawn into it, with bar and warnings
            Set(house.Shade, outside ? house.Open : 0f, !house.SeesInside);
            SetRoom(house.Cover, house.Aside ? RoomDark : 0f, !house.SeesInside);

            IReadOnlyList<RoomArea> rooms = RoomsOf(house);
            if (rooms.Count == 0 || !house.PlayerInside && house.RoomShades == null)
                return;
            if (house.RoomShades == null)
            {
                house.RoomShades = new Shade[rooms.Count];
                house.RoomSeen = new bool[rooms.Count];
                for (int i = 0; i < rooms.Count; i++)
                    house.RoomShades[i] = NewShade(rooms[i].centre, rooms[i].yaw, rooms[i].size, RoomRim, rooms[i].centre.y, rooms[i].centre.y + RoomHeight, false);
                LookIntoRooms(house);
            }
            for (int i = 0; i < house.RoomShades.Length; i++)
                if (house.RoomShades[i] != null)
                    SetRoom(house.RoomShades[i], house.PlayerInside ? Mathf.MoveTowards(house.RoomShades[i].Amount, house.RoomSeen[i] ? 0f : RoomDark, ShadeSpeed * Time.unscaledDeltaTime) : 0f, true);
        }

        static readonly RoomArea[] noRooms = new RoomArea[0];

        static IReadOnlyList<RoomArea> RoomsOf(House house) => house.Cutaway != null ? house.Cutaway.Rooms : noRooms;

        static int RoomAt(House house, Vector3 at, float margin)
        {
            IReadOnlyList<RoomArea> rooms = RoomsOf(house);
            for (int i = 0; i < rooms.Count; i++)
                if (rooms[i].Contains(at, margin))
                    return i;
            return -1;
        }

        void LookIntoRooms(House house)
        {
            IReadOnlyList<RoomArea> rooms = RoomsOf(house);
            for (int i = 0; i < rooms.Count; i++)
                house.RoomSeen[i] = rooms[i].Contains(target.position, 0.25f) || SeesInto(rooms[i]);
        }

        bool SeesInto(in RoomArea room)
        {
            for (int i = 0; i < SightPoints; i++)
                if (LineIsFree(SightPoint(room, i) + Vector3.up * 1.2f, null))
                    return true;
            return false;
        }

        public const int SightPoints = 6;

        // The middle of the room, four points towards its corners, and one a step behind its door.
        public static Vector3 SightPoint(in RoomArea room, int index)
        {
            if (index == 0)
                return room.centre;
            if (index == 5)
            {
                Vector3 way = room.centre - room.door;
                way.y = 0f;
                return new Vector3(room.door.x, room.centre.y, room.door.z) + Vector3.ClampMagnitude(way, 0.7f);
            }
            float x = (index & 1) == 0 ? 0.36f : -0.36f, z = index < 3 ? 0.36f : -0.36f;
            return room.centre + Quaternion.Euler(0f, room.yaw, 0f) * new Vector3(x * room.size.x, 0f, z * room.size.y);
        }

        // ----- whoever is drawn after the dark -----

        void Raise(GameObject go)
        {
            stillRaised.Add(go);
            if (raised.ContainsKey(go))
                return;
            var list = new List<(Renderer, int)>();
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                list.Add((r, r.sortingOrder));
                r.sortingOrder = SeenOrder;
            }
            raised[go] = list;
        }

        // those that were not raised again since the last call
        void LowerOthers()
        {
            lower.Clear();
            foreach (var pair in raised)
                if (!stillRaised.Contains(pair.Key))
                    lower.Add(pair.Key);
            foreach (GameObject go in lower)
            {
                foreach (var (renderer, order) in raised[go])
                    if (renderer != null)
                        renderer.sortingOrder = order;
                raised.Remove(go);
            }
            stillRaised.Clear();
        }

        void DropShades()
        {
            foreach (Shade s in shades)
            {
                if (s.Root != null)
                    Destroy(s.Root);
                Destroy(s.Mark);
                Destroy(s.Fill);
            }
            shades.Clear();
            if (shadeMesh != null)
                Destroy(shadeMesh);
        }
    }
}
