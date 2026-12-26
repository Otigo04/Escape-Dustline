using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.World;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // The houses of a loaded map one can walk into, whichever way they were built (BuildingCutaway or StoreyBuilding), as a
    // turned rectangle with storeys. Nothing about rooms and furniture is known here: where somebody can stand is asked from
    // the NavMesh and the colliders of this raid, so a house that gets new walls needs nothing.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Houses
    {
        // Hook for locked rooms (Raid/Keys): true for a point nobody may stand at. Set it before the scene is loaded.
        public static System.Func<Vector3, bool> Locked;

        public static bool IsLocked(Vector3 point) => Locked != null && Locked(point);

        public sealed class House
        {
            public Vector3 Centre;
            public float Yaw;
            public Vector2 Size;
            public int Floors;
            public Transform Root;

            // a step into the doorway is not inside
            public bool Contains(Vector3 p, float margin = 0f)
            {
                Vector2 local = Local(p);
                return Mathf.Abs(local.x) <= Size.x * 0.5f + margin && Mathf.Abs(local.y) <= Size.y * 0.5f + margin;
            }

            public Vector2 Local(Vector3 p)
            {
                Vector3 turned = Quaternion.Euler(0f, -Yaw, 0f) * (p - Centre);
                return new Vector2(turned.x, turned.z);
            }

            public Vector3 World(Vector2 local, float up = 0f) => Centre + Quaternion.Euler(0f, Yaw, 0f) * new Vector3(local.x, 0f, local.y) + Vector3.up * up;

            public float Area => Size.x * Size.y;

            // from the walls, on the ground; zero inside
            public float Away(Vector3 p)
            {
                Vector2 local = Local(p);
                return new Vector2(Mathf.Max(0f, Mathf.Abs(local.x) - Size.x * 0.5f), Mathf.Max(0f, Mathf.Abs(local.y) - Size.y * 0.5f)).magnitude;
            }
        }

        public static List<House> Find()
        {
            var list = new List<House>();
            foreach (BuildingCutaway c in Object.FindObjectsByType<BuildingCutaway>())
                list.Add(new House { Centre = c.Center, Yaw = c.Yaw, Size = c.Size, Floors = 1, Root = c.transform });
            foreach (StoreyBuilding b in Object.FindObjectsByType<StoreyBuilding>())
                if (!b.IsOpenStructure)
                    list.Add(new House
                    {
                        Centre = new Vector3(b.Footprint.center.x, 0f, b.Footprint.center.y), Size = b.Footprint.size, Floors = b.Storeys, Root = b.transform
                    });
            return InOrder(list);
        }

        // Unity finds them in any order, and dice are thrown over this list: in a co-op raid every device has to have the same.
        public static List<House> InOrder(List<House> list)
        {
            static int Step(float value) => Mathf.FloorToInt((value + 0.00317f) * 100f);
            list.Sort((a, b) => Step(a.Centre.x) != Step(b.Centre.x) ? Step(a.Centre.x).CompareTo(Step(b.Centre.x))
                : Step(a.Centre.z) != Step(b.Centre.z) ? Step(a.Centre.z).CompareTo(Step(b.Centre.z))
                : string.CompareOrdinal(a.Root != null ? a.Root.name : "", b.Root != null ? b.Root.name : ""));
            return list;
        }

        // The walkable ground of a storey right at this point of the house, or beside it.
        public static bool Ground(House house, Vector2 local, int floor, out Vector3 point)
        {
            Vector3 from = house.World(local, floor * Storeys.Height + 0.1f);
            point = from;
            if (!NavMesh.SamplePosition(from, out NavMeshHit hit, 1.4f, NavMesh.AllAreas) || ArrivalPlan.Flat(hit.position, from) > 0.25f || Mathf.Abs(hit.position.y - from.y) > (floor > 0 ? 0.6f : 1.3f))
                return false;
            point = hit.position;
            return true;
        }

        // The ways in on the ground floor, as points on the wall of the house: where one can walk straight through it.
        public static List<Vector2> Openings(House house)
        {
            const float Step = 0.25f, Through = 1f;
            var list = new List<Vector2>();
            for (int s = 0; s < 4; s++)
            {
                Vector2 outwards = s == 0 ? Vector2.up : s == 1 ? Vector2.right : s == 2 ? Vector2.down : Vector2.left;
                Vector2 along = s % 2 == 0 ? Vector2.right : Vector2.up;
                float reach = (s % 2 == 0 ? house.Size.x : house.Size.y) * 0.5f, depth = (s % 2 == 0 ? house.Size.y : house.Size.x) * 0.5f;
                float from = float.NaN;
                for (float t = -reach + Step; t <= reach + Step; t += Step)
                {
                    Vector2 wall = outwards * depth + along * t;
                    bool open = t < reach && Ground(house, wall - outwards * Through, 0, out Vector3 inside) && Ground(house, wall + outwards * Through, 0, out Vector3 outside)
                        && !NavMesh.Raycast(inside, outside, out NavMeshHit _, NavMesh.AllAreas);
                    if (open && float.IsNaN(from))
                        from = t;
                    if (open || float.IsNaN(from))
                        continue;
                    list.Add(outwards * depth + along * ((from + t - Step) * 0.5f));
                    from = float.NaN;
                }
            }
            return list;
        }

        public readonly struct Spot
        {
            public readonly Vector3 At;
            public readonly Vector2 Local;
            public readonly int Floor;
            // to the nearest outer wall, and the way there in the world
            public readonly float Wall;
            public readonly Vector3 Out;

            public Spot(Vector3 at, Vector2 local, int floor, float wall, Vector3 outwards)
            {
                At = at;
                Local = local;
                Floor = floor;
                Wall = wall;
                Out = outwards;
            }
        }

        // on this grid the house is searched; no closer to its walls and ways in than this
        const float Grid = 0.75f, FromWall = 0.6f, FromDoor = 2.2f;

        // Where somebody can stand in there: free ground that is not right behind a door and not locked. In a random order.
        public static List<Spot> Spots(House house, IReadOnlyList<Vector2> doors, System.Random random)
        {
            var spots = new List<Spot>();
            Vector2 half = house.Size * 0.5f - Vector2.one * FromWall;
            Quaternion turn = Quaternion.Euler(0f, house.Yaw, 0f);
            for (int floor = 0; floor < house.Floors; floor++)
                for (float x = -half.x; x <= half.x; x += Grid)
                    for (float y = -half.y; y <= half.y; y += Grid)
                    {
                        var local = new Vector2(x, y);
                        if (floor == 0 && NearAny(local, doors, FromDoor) || !Ground(house, local, floor, out Vector3 at) || IsLocked(at) || !IsClear(at))
                            continue;
                        float side = house.Size.x * 0.5f - Mathf.Abs(x), end = house.Size.y * 0.5f - Mathf.Abs(y);
                        Vector3 way = side < end ? new Vector3(x < 0f ? -1f : 1f, 0f, 0f) : new Vector3(0f, 0f, y < 0f ? -1f : 1f);
                        spots.Insert(random.Next(spots.Count + 1), new Spot(at, local, floor, Mathf.Min(side, end), turn * way));
                    }
            return spots;
        }

        static bool NearAny(Vector2 at, IReadOnlyList<Vector2> points, float distance)
        {
            for (int i = 0; i < points.Count; i++)
                if (Vector2.Distance(points[i], at) < distance)
                    return true;
            return false;
        }

        // Nothing solid where a man would stand: crates and loose things are not part of the NavMesh.
        public static bool IsClear(Vector3 feet) => !Physics.CheckCapsule(feet + Vector3.up * 0.6f, feet + Vector3.up * 1.5f, 0.4f, ~0, QueryTriggerInteraction.Ignore);

        // narrower than this (of ground to walk on, a man's width less than the opening) it is a doorway or a gap
        const float Narrow = 0.75f, Beyond = 0.8f;

        // In or right beside an inner doorway or another narrow way: whoever stands there is in everybody's way.
        public static bool InPassage(House house, Vector3 at)
        {
            Quaternion turn = Quaternion.Euler(0f, house.Yaw, 0f);
            Vector3 x = turn * Vector3.right, z = turn * Vector3.forward;
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = at + (i == 0 ? Vector3.zero : i == 1 ? x : i == 2 ? -x : i == 3 ? z : -z) * 0.5f;
                if (i > 0 && NavMesh.Raycast(at, p, out NavMeshHit _, NavMesh.AllAreas))
                    continue;
                if (Narrows(p, x, z) || Narrows(p, z, x))
                    return true;
            }
            return false;
        }

        static bool Narrows(Vector3 at, Vector3 across, Vector3 along) =>
            Room(at, across) + Room(at, -across) < Narrow && Room(at, along) >= Beyond && Room(at, -along) >= Beyond;

        // ground to walk on in this direction, up to a metre
        static float Room(Vector3 at, Vector3 way) => NavMesh.Raycast(at, at + way, out NavMeshHit edge, NavMesh.AllAreas) ? ArrivalPlan.Flat(at, edge.position) : 1f;

        static NavMeshPath path;

        // Can one walk from this spot in the house out of it? Looked for from the inside: a room without a door is small and
        // quickly searched, and the way to the street is short, whereas a way across the whole map would hit the limit of the
        // path finding.
        public static bool LeadsOut(House house, Vector3 inside)
        {
            path ??= new NavMeshPath();
            for (int i = 0; i < 12; i++)
            {
                float t = (i % 3 - 1) * 0.35f;
                Vector2 beyond = house.Size * 0.5f + Vector2.one * 1.6f;
                Vector2 local = i < 6 ? new Vector2(t * house.Size.x, i < 3 ? beyond.y : -beyond.y) : new Vector2(i < 9 ? beyond.x : -beyond.x, t * house.Size.y);
                if (NavMesh.SamplePosition(house.World(local, 0.1f), out NavMeshHit street, 1.5f, NavMesh.AllAreas) && !house.Contains(street.position, 0.2f)
                    && NavMesh.CalculatePath(inside, street.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)
                    return true;
            }
            return false;
        }

        // Can the player walk there?
        public static bool Reaches(Vector3 start, Vector3 at)
        {
            path ??= new NavMeshPath();
            return NavMesh.SamplePosition(start, out NavMeshHit from, 2.5f, NavMesh.AllAreas) && NavMesh.CalculatePath(from.position, at, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }
    }

    // Whoever is in a house must not give himself away by a line over the roof, unless the player is in there too or in a
    // fight with him.
    public sealed class HouseHush
    {
        readonly List<Houses.House> houses;
        readonly Transform player;

        public HouseHush(List<Houses.House> all, Transform who)
        {
            houses = all;
            player = who;
        }

        public bool Hushed(RangedEnemy speaker)
        {
            if (speaker == null || player == null || speaker.IsEngaged && speaker.TargetIsPlayer)
                return false;
            Vector3 at = speaker.transform.position;
            foreach (Houses.House house in houses)
                if (house.Contains(at))
                    return !house.Contains(player.position);
            return false;
        }
    }
}
