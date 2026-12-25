using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Dustline.Loot;
using Dustline.Player;
using Dustline.Raid;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Walks through a finished map the way the player does and writes down what would annoy him, to Logs/map-audit:
    //   SEALED    a container he cannot get close enough to
    //   INSIDE    a container that stands in something else
    //   GAP       a gap that looks open, is too narrow for him, and costs a long way round
    //   GHOST     he is stopped where nothing is drawn (an invisible wall)
    //   OPEN      he can walk through something solid that is drawn at chest height
    //   OVERLAP   two props that stand in each other
    //   INWALL    dressing that stands in the wall of a building (what has a collider and what has none)
    //   SUNK      a container that stands in something drawn
    //   LAYERS    two flat surfaces of the ground on each other that are too close: they flicker
    //   START     a start of the raid, an exit, an enemy or a reinforcement spot in a prop or cut off from the map
    //   ROOM      a room of a floor plan (HouseRooms) he does not get into
    //   DOOR      an opening of a floor plan he does not get through
    //   STAIR     a flight of stairs he gets to but not up, or that nobody has shut
    // Works on the colliders and the drawn meshes of the scene, changes nothing and never saves.
    public static class MapAudit
    {
        public static readonly string[] Scenes =
        {
            "Raid_Tutorial", "Raid", "Raid_Suburbs", "Raid_Harvest", "Raid_Industrial", "Raid_Depot", "Raid_Quarry", "Raid_Mine",
            "Raid_OldTown", "Raid_Forest", "Raid_Checkpoint", "Raid_Harbor"
        };

        public const string Folder = "Logs/map-audit";
        const float Cell = 0.2f;
        const float Step = 0.42f;
        // a gap he would try to walk into: at least this wide
        const float SlimRadius = 0.24f;
        const float LootReach = 1.6f;
        const float Detour = 9f;
        const int DrawnLayer = 31;

        [MenuItem("Dustline/Audit All Maps")]
        static void All()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            foreach (string scene in Scenes)
                Debug.Log(Run(scene));
        }

        struct Spot
        {
            public float Y;
            public bool Wide;
        }

        static readonly Vector2Int[] Around = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

        public static string Run(string sceneName)
        {
            EditorSceneManager.OpenScene($"Assets/_Project/Scenes/{sceneName}.unity");
            var text = new StringBuilder();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            // whoever moves is not part of the map
            foreach (CharacterController body in Object.FindObjectsByType<CharacterController>(FindObjectsInactive.Exclude))
                body.enabled = false;
            Collider[] solids = Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude).Where(c => c.enabled && !c.isTrigger && !(c is CharacterController)).ToArray();
            Physics.SyncTransforms();

            var spots = new Dictionary<Vector3Int, Spot>();
            Walk(player.transform.position, SlimRadius, spots);
            HashSet<Vector3Int> wide = Reach(player.transform.position, spots);
            Cross(sceneName, spots, wide, text);
            text.AppendLine($"{sceneName}: {wide.Count * Cell * Cell:0} m2 to walk on, {clock.ElapsedMilliseconds} ms");

            Containers(solids, wide, spots, text);
            Places(sceneName, spots, wide, text);
            Rooms(sceneName, spots, wide, text);
            Stairs(solids, spots, wide, text);
            Flights(sceneName, solids, spots, wide, text);
            Gaps(spots, wide, text);
            Layers(text);
            Drawn(spots, wide, text);
            InWall(text);
            Sunk(text);
            Overlaps(solids, text);
            text.AppendLine($"done in {clock.ElapsedMilliseconds} ms");

            Directory.CreateDirectory(Folder);
            File.WriteAllText($"{Folder}/{sceneName}.txt", text.ToString());
            foreach (Mesh copy in readable.Values)
                Object.DestroyImmediate(copy);
            readable.Clear();
            // the bodies are off and the drawn meshes got colliders: throw this copy of the scene away
            EditorSceneManager.OpenScene($"Assets/_Project/Scenes/{sceneName}.unity");
            return text.ToString();
        }

        // ----- walking -----

        static Vector3 At(Vector3Int key, float y) => new Vector3(key.x * Cell, y, key.z * Cell);

        // storeys lie 4 m apart, so half of that tells them apart
        static Vector3Int Key(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x / Cell), Mathf.RoundToInt(p.y / 2f), Mathf.RoundToInt(p.z / Cell));

        static bool Free(Vector3 feet, float radius)
        {
            // over the step height, so kerbs and stairs do not count
            Vector3 low = feet + Vector3.up * (0.34f + radius), high = feet + Vector3.up * (2f - radius);
            return !Physics.CheckCapsule(low, high, radius, ~(1 << DrawnLayer), QueryTriggerInteraction.Ignore);
        }

        // Ways that are no floor: the stairs into the tunnel and the leaps over the alleys (Old Tungelheim), the boats (Rust
        // Harbor). The mechanics build them when the raid starts.
        static IEnumerable<(string name, Vector3 from, Vector3 to)> Crossings(string sceneName)
        {
            if (sceneName == Raid.OldTownPlan.SceneName)
            {
                foreach (Raid.OldTownPlan.TunnelStair s in Raid.OldTownPlan.Stairs)
                    yield return ("the stair " + s.Id, s.Town, s.Below);
                foreach (Raid.OldTownPlan.Link link in Raid.OldTownPlan.Links)
                    if (link.Kind == Raid.OldTownPlan.LinkKind.Jump)
                    {
                        yield return ("the leap " + link.Id, link.From, link.To);
                        yield return ("the leap " + link.Id, link.To, link.From);
                    }
            }
            else if (sceneName == Core.SceneNames.RaidHarbor)
            {
                foreach (Raid.HarborPlan.Landing l in Raid.HarborPlan.Landings)
                    foreach (Raid.HarborPlan.Landing other in Raid.HarborPlan.Landings)
                        if (l.Id != other.Id)
                            yield return ($"the boat from {l.Id} to {other.Id}", l.Land, other.Land);
            }
        }

        // Walks on behind every crossing whose near side he gets to, until nothing new turns up.
        static void Cross(string sceneName, Dictionary<Vector3Int, Spot> spots, HashSet<Vector3Int> wide, StringBuilder text)
        {
            var left = Crossings(sceneName).ToList();
            for (int i = 0; i < left.Count; i++)
            {
                var (name, from, to) = left[i];
                if (!Stands(from, wide))
                    continue;
                left.RemoveAt(i);
                // also the ones before may be within reach now
                i = -1;
                if (Stands(to, wide))
                    continue;
                int before = wide.Count;
                Walk(to, SlimRadius, spots);
                wide.UnionWith(Reach(to, spots));
                text.AppendLine($"walked on over {name}: {(wide.Count - before) * Cell * Cell:0} m2 more");
            }
        }

        // is there a spot he gets to within a meter?
        static bool Stands(Vector3 at, HashSet<Vector3Int> wide)
        {
            const int Near = 5;
            Vector3Int middle = Key(at);
            for (int x = -Near; x <= Near; x++)
                for (int z = -Near; z <= Near; z++)
                    if (x * x + z * z <= Near * Near && wide.Contains(middle + new Vector3Int(x, 0, z)))
                        return true;
            return false;
        }

        // adds to the spots what can be walked to from here
        static void Walk(Vector3 from, float radius, Dictionary<Vector3Int, Spot> spots)
        {
            var open = new Queue<Vector3Int>();
            Vector3 start = from;
            start.y = Ground(from + Vector3.up * 0.5f, out float y) ? y : 0f;
            spots[Key(start)] = new Spot { Y = start.y, Wide = true };
            open.Enqueue(Key(start));
            while (open.Count > 0 && spots.Count < 4000000)
            {
                Vector3Int key = open.Dequeue();
                float level = spots[key].Y;
                foreach (Vector2Int d in Around)
                {
                    var next = new Vector3Int(key.x + d.x, key.y, key.z + d.y);
                    Vector3 p = At(next, level);
                    if (!Ground(p + Vector3.up * (Step + 0.02f), out float ground) || Mathf.Abs(ground - level) > Step)
                        continue;
                    p.y = ground;
                    next = Key(p);
                    if (spots.ContainsKey(next) || !Free(p, radius))
                        continue;
                    spots[next] = new Spot { Y = ground, Wide = Free(p, PlayerController.BodyRadius + PlayerController.BodySkin * 0.5f) };
                    open.Enqueue(next);
                }
            }
        }

        static bool Ground(Vector3 from, out float y)
        {
            bool hit = Physics.Raycast(from, Vector3.down, out RaycastHit h, 2f, ~(1 << DrawnLayer), QueryTriggerInteraction.Ignore);
            // a ray falls through the seam of two floors, a foot does not
            if ((!hit || h.distance > 2f * Step + 0.04f) && Physics.SphereCast(from, 0.05f, Vector3.down, out RaycastHit foot, 2f * Step, ~(1 << DrawnLayer), QueryTriggerInteraction.Ignore))
                (hit, h) = (true, foot);
            y = hit ? h.point.y : 0f;
            return hit;
        }

        static IEnumerable<Vector3Int> Beside(Vector3Int key, Dictionary<Vector3Int, Spot> spots)
        {
            float level = spots[key].Y;
            foreach (Vector2Int d in Around)
                for (int dy = -1; dy <= 1; dy++)
                {
                    var next = new Vector3Int(key.x + d.x, key.y + dy, key.z + d.y);
                    if (spots.TryGetValue(next, out Spot s) && Mathf.Abs(s.Y - level) <= Step)
                        yield return next;
                }
        }

        // the spots the player himself gets to
        static HashSet<Vector3Int> Reach(Vector3 from, Dictionary<Vector3Int, Spot> spots)
        {
            Ground(from + Vector3.up * 0.5f, out float y);
            Vector3Int start = Key(new Vector3(from.x, y, from.z));
            var seen = new HashSet<Vector3Int> { start };
            var open = new Queue<Vector3Int>(seen);
            while (open.Count > 0)
                foreach (Vector3Int next in Beside(open.Dequeue(), spots))
                    if (spots[next].Wide && seen.Add(next))
                        open.Enqueue(next);
            return seen;
        }

        static List<List<Vector3Int>> Clusters(IEnumerable<Vector3Int> of, int reach)
        {
            var left = new HashSet<Vector3Int>(of);
            var result = new List<List<Vector3Int>>();
            while (left.Count > 0)
            {
                Vector3Int first = left.First();
                left.Remove(first);
                var group = new List<Vector3Int> { first };
                for (int i = 0; i < group.Count; i++)
                    for (int x = -reach; x <= reach; x++)
                        for (int z = -reach; z <= reach; z++)
                            for (int y = -1; y <= 1; y++)
                            {
                                Vector3Int n = group[i] + new Vector3Int(x, y, z);
                                if (left.Remove(n))
                                    group.Add(n);
                            }
                result.Add(group);
            }

            return result;
        }

        static string Say(Vector3 p) => System.FormattableString.Invariant($"({p.x:0.0}, {p.y:0.0}, {p.z:0.0})");

        static string PathOf(Transform t)
        {
            string path = t.name;
            for (int i = 0; i < 3 && t.parent != null; i++)
            {
                t = t.parent;
                path = t.name + "/" + path;
            }

            return path;
        }

        // ----- the checks -----

        static void Containers(Collider[] solids, HashSet<Vector3Int> wide, Dictionary<Vector3Int, Spot> spots, StringBuilder text)
        {
            foreach (LootContainer c in Object.FindObjectsByType<LootContainer>(FindObjectsInactive.Exclude))
            {
                Collider own = c.GetComponentInChildren<Collider>();
                if (own == null)
                    continue;
                Bounds b = own.bounds;
                bool reached = false;
                int rx = Mathf.CeilToInt((b.extents.x + LootReach) / Cell), rz = Mathf.CeilToInt((b.extents.z + LootReach) / Cell);
                Vector3Int middle = Key(new Vector3(b.center.x, c.transform.position.y, b.center.z));
                for (int x = -rx; x <= rx && !reached; x++)
                    for (int z = -rz; z <= rz && !reached; z++)
                        for (int y = -1; y <= 1 && !reached; y++)
                        {
                            Vector3Int key = middle + new Vector3Int(x, y, z);
                            if (!wide.Contains(key) || Mathf.Abs(spots[key].Y - c.transform.position.y) > 1.6f)
                                continue;
                            Vector3 p = At(key, b.center.y);
                            reached = Vector3.Distance(own.ClosestPoint(p), p) < LootReach;
                        }
                if (!reached)
                    text.AppendLine($"SEALED\t{Say(c.transform.position)}\t{PathOf(c.transform)}");

                foreach (Collider other in Physics.OverlapBox(b.center, b.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (other.transform.IsChildOf(c.transform) || c.transform.IsChildOf(other.transform))
                        continue;
                    if (Physics.ComputePenetration(own, own.transform.position, own.transform.rotation, other, other.transform.position, other.transform.rotation, out Vector3 way, out float depth) && depth > 0.05f)
                        text.AppendLine($"INSIDE\t{Say(c.transform.position)}\t{PathOf(c.transform)}\t{depth:0.00} m in {PathOf(other.transform)} {Say(other.bounds.center)}, out along {Say(way * depth)}");
                }
            }
        }

        // from the way in to every room, with his real width
        static void Rooms(string sceneName, Dictionary<Vector3Int, Spot> spots, HashSet<Vector3Int> wide, StringBuilder text)
        {
            Raid.RaidMap map = Raid.RaidMaps.All.FirstOrDefault(m => m.Scene == sceneName);
            if (map == null)
                return;
            foreach (Raid.HouseRoom room in Raid.HouseRooms.Of(map.Id))
            {
                bool inside = wide.Any(k => Mathf.Abs(spots[k].Y - room.Floor) < 1f && room.Contains(At(k, 0f), -0.2f));
                if (!inside)
                    text.AppendLine($"ROOM\t{Say(room.Centre)}\t{room.Id} {room.Kind}");
                Vector3 way = Quaternion.Euler(0f, room.Door.Yaw, 0f) * Vector3.forward;
                foreach (float side in new[] { -0.7f, 0f, 0.7f })
                    if (!Near(room.Door.Position + way * side, 0.5f, 1f, spots, wide))
                    {
                        text.AppendLine($"DOOR\t{Say(room.Door.Position)}\t{room.Id} {room.Kind}, shut {(side < 0f ? "before" : side > 0f ? "behind" : "in")} the opening");
                        break;
                    }
            }
        }

        // Houses with an upper floor: the plan has a flight, so there is a ramp, and one gets from its foot to its head.
        static void Flights(string sceneName, Collider[] solids, Dictionary<Vector3Int, Spot> spots, HashSet<Vector3Int> wide, StringBuilder text)
        {
            Raid.RaidMap map = Raid.RaidMaps.All.FirstOrDefault(m => m.Scene == sceneName);
            if (map == null)
                return;
            foreach (Raid.HouseRooms.Placed house in Raid.HouseRooms.Buildings(map.Id))
            {
                if (house.Plan.Upper == null)
                    continue;
                Raid.HousePlan.Flight stair = house.Plan.Stair;
                Vector3 On(float z, float y)
                {
                    Vector2 turned = Raid.HouseRooms.ToWorld(new Vector2(stair.X, z), house.Yaw);
                    return house.Centre + new Vector3(turned.x, y, turned.y);
                }
                Vector3 foot = On(stair.Foot, 0f), head = On(stair.Head, World.Storeys.Height);
                if (!solids.OfType<BoxCollider>().Any(b => Slope(b, out Vector3 low, out Vector3 high) && Vector3.Distance(low, foot) < 0.4f && Vector3.Distance(high, head) < 0.4f))
                    text.AppendLine($"STAIR\t{Say(foot)}\t{house.Building}\tno ramp under the flight of the plan");
                if (!Near(foot, 1f, 0.8f, spots, wide))
                    text.AppendLine($"STAIR\t{Say(foot)}\t{house.Building}\tnobody gets to its foot");
                if (!Near(head, 1f, 0.8f, spots, wide))
                    text.AppendLine($"STAIR\t{Say(head)}\t{house.Building}\tnobody gets to its head");
            }
        }

        static bool Near(Vector3 at, float within, float height, Dictionary<Vector3Int, Spot> spots, HashSet<Vector3Int> wide)
        {
            int r = Mathf.CeilToInt(within / Cell);
            Vector3Int middle = Key(at);
            for (int x = -r; x <= r; x++)
                for (int z = -r; z <= r; z++)
                    for (int y = -1; y <= 1; y++)
                    {
                        Vector3Int key = middle + new Vector3Int(x, y, z);
                        if (x * x + z * z <= r * r && wide.Contains(key) && Mathf.Abs(spots[key].Y - at.y) < height)
                            return true;
                    }
            return false;
        }

        // Stairs that lead nowhere and are nailed up at the foot: they read as shut (the models have the boards).
        static readonly string[] ShutStairs = { "Cathedral", "cathedral", "SignalBox", "signal_box", "BucketWheel" };

        // Every ramp under a flight of stairs: who gets to its foot has to get to its head. And stairs that are one solid
        // block have to be shut.
        static void Stairs(Collider[] solids, Dictionary<Vector3Int, Spot> spots, HashSet<Vector3Int> wide, StringBuilder text)
        {
            foreach (BoxCollider box in solids.OfType<BoxCollider>())
            {
                string name = box.name;
                if (name.Contains("Side") || name.Contains("Rail") || name.Contains("Guard"))
                    continue;
                if (name == "COL_Stairs" || name == "COL_Stair")
                {
                    string path = PathOf(box.transform);
                    if (!ShutStairs.Any(path.Contains))
                        text.AppendLine($"STAIR\t{Say(box.bounds.center)}\t{path}\tsolid: looks like stairs, nobody gets up");
                    continue;
                }

                if (!Slope(box, out Vector3 foot, out Vector3 head) || !Near(foot, 1f, 0.8f, spots, wide))
                    continue;
                if (!Near(head, 1f, 0.8f, spots, wide))
                    text.AppendLine($"STAIR\t{Say(foot)}\t{PathOf(box.transform)}\tends at {Say(head)}, he does not get there");
            }
        }

        // the lower and the upper end of a sloped box that rises more than a metre, on its upper side
        static bool Slope(BoxCollider box, out Vector3 foot, out Vector3 head)
        {
            foot = head = default;
            Transform t = box.transform;
            var axes = new Vector3[3];
            for (int i = 0; i < 3; i++)
            {
                Vector3 unit = i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;
                axes[i] = t.TransformVector(unit * box.size[i]);
            }

            int along = 0, thick = 0;
            for (int i = 1; i < 3; i++)
            {
                if (axes[i].magnitude > axes[along].magnitude)
                    along = i;
                if (axes[i].magnitude < axes[thick].magnitude)
                    thick = i;
            }

            Vector3 run = axes[along], up = axes[thick];
            if (run.y < 0f)
                run = -run;
            if (up.y < 0f)
                up = -up;
            float angle = Vector3.Angle(run, new Vector3(run.x, 0f, run.z));
            if (run.y < 1f || angle < 12f || angle > 50f || Vector3.Angle(up, Vector3.up) > 50f)
                return false;
            Vector3 middle = t.TransformPoint(box.center) + up * 0.5f;
            foot = middle - run * 0.5f;
            head = middle + run * 0.5f;
            return true;
        }

        static void Places(string sceneName, Dictionary<Vector3Int, Spot> spots, HashSet<Vector3Int> wide, StringBuilder text)
        {
            bool Open(Vector3 at, float within)
            {
                int r = Mathf.CeilToInt(within / Cell);
                Vector3Int middle = Key(at);
                for (int x = -r; x <= r; x++)
                    for (int z = -r; z <= r; z++)
                        for (int y = -1; y <= 1; y++)
                            if (x * x + z * z <= r * r && wide.Contains(middle + new Vector3Int(x, y, z)))
                                return true;
                return false;
            }

            void Check(string what, Vector3 at, float within)
            {
                if (!Open(at, within))
                    text.AppendLine($"START\t{Say(at)}\t{what}");
            }

            Raid.RaidMap map = Raid.RaidMaps.All.FirstOrDefault(m => m.Scene == sceneName);
            if (map != null)
            {
                for (int i = 0; i < map.Spawns.Length; i++)
                    Check("start " + i, new Vector3(map.Spawns[i].x, 0f, map.Spawns[i].y), 0.25f);
                // they are moved to the NavMesh when they are used, on the storey that has one there (RaidEscalation.SampleSpot):
                // the terrace and the rim of the quarry lie higher up
                for (int i = 0; i < map.ReinforcementSpots.Length; i++)
                {
                    var spot = new Vector3(map.ReinforcementSpots[i].x, 0f, map.ReinforcementSpots[i].y);
                    if (!Enumerable.Range(0, World.Storeys.MaxFloor + 1).Any(floor => Open(spot + Vector3.up * (floor * World.Storeys.Height), 3f)))
                        text.AppendLine($"START\t{Say(spot)}\treinforcements {i}");
                }
            }
            foreach (Raid.ExtractionZone exit in Object.FindObjectsByType<Raid.ExtractionZone>(FindObjectsInactive.Exclude))
                Check(exit.name, exit.transform.position, 0.8f);
            foreach (Enemies.RangedEnemy enemy in Object.FindObjectsByType<Enemies.RangedEnemy>(FindObjectsInactive.Exclude))
                Check(enemy.name, enemy.transform.position - Vector3.up * World.Storeys.CentreHeight * enemy.transform.lossyScale.y, 0.3f);
        }

        static void Gaps(Dictionary<Vector3Int, Spot> spots, HashSet<Vector3Int> wide, StringBuilder text)
        {
            var narrow = spots.Keys.Where(k => !wide.Contains(k));
            foreach (List<Vector3Int> gap in Clusters(narrow, 1))
            {
                var pocket = gap.Count(k => spots[k].Wide);
                var rim = new HashSet<Vector3Int>(gap.SelectMany(k => Beside(k, spots)).Where(wide.Contains));
                List<List<Vector3Int>> ends = Clusters(rim, 2);
                Vector3 middle = At(gap[gap.Count / 2], spots[gap[gap.Count / 2]].Y);
                if (pocket * Cell * Cell > 1.5f)
                    text.AppendLine($"POCKET\t{Say(At(gap.First(k => spots[k].Wide), middle.y))}\t{pocket * Cell * Cell:0.0} m2 he cannot get to");
                for (int a = 0; a < ends.Count; a++)
                {
                    // where can he walk from this end without a long way round?
                    HashSet<Vector3Int> near = null;
                    for (int b = a + 1; b < ends.Count; b++)
                    {
                        near ??= Near(ends[a][0], spots, wide, Detour);
                        if (!near.Contains(ends[b][0]))
                            text.AppendLine($"GAP\t{Say(At(ends[a][0], spots[ends[a][0]].Y))} to {Say(At(ends[b][0], spots[ends[b][0]].Y))}\t{Sides(ends[a][0], ends[b][0], spots)}");
                    }
                }
            }
        }

        static HashSet<Vector3Int> Near(Vector3Int from, Dictionary<Vector3Int, Spot> spots, HashSet<Vector3Int> wide, float distance)
        {
            var seen = new HashSet<Vector3Int> { from };
            var ring = new List<Vector3Int> { from };
            for (float walked = 0f; walked < distance && ring.Count > 0; walked += Cell)
            {
                var next = new List<Vector3Int>();
                foreach (Vector3Int k in ring)
                    foreach (Vector3Int n in Beside(k, spots))
                        if (wide.Contains(n) && seen.Add(n))
                            next.Add(n);
                ring = next;
            }

            return seen;
        }

        static string Sides(Vector3Int a, Vector3Int b, Dictionary<Vector3Int, Spot> spots)
        {
            Vector3 middle = (At(a, spots[a].Y) + At(b, spots[b].Y)) * 0.5f + Vector3.up;
            return string.Join(" | ", Physics.OverlapSphere(middle, 0.6f, ~(1 << DrawnLayer), QueryTriggerInteraction.Ignore).Where(c => c.bounds.max.y > middle.y - 0.6f).Select(c => PathOf(c.transform)).Distinct().Take(5));
        }

        static readonly Dictionary<Mesh, Mesh> readable = new Dictionary<Mesh, Mesh>();

        // Imported meshes cannot be read by a collider; the editor may still look into them.
        static Mesh Readable(Mesh mesh)
        {
            if (mesh.isReadable)
                return mesh;
            if (readable.TryGetValue(mesh, out Mesh copy) && copy != null)
                return copy;
            using (Mesh.MeshDataArray data = MeshUtility.AcquireReadOnlyMeshData(mesh))
            {
                var points = new Unity.Collections.NativeArray<Vector3>(data[0].vertexCount, Unity.Collections.Allocator.Temp);
                data[0].GetVertices(points);
                copy = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };
                copy.SetVertices(points);
                var all = new List<int>();
                for (int s = 0; s < data[0].subMeshCount; s++)
                {
                    if (data[0].GetSubMesh(s).topology != MeshTopology.Triangles)
                        continue;
                    var part = new Unity.Collections.NativeArray<int>(data[0].GetSubMesh(s).indexCount, Unity.Collections.Allocator.Temp);
                    data[0].GetIndices(part, s);
                    all.AddRange(part);
                    part.Dispose();
                }
                copy.SetTriangles(all, 0);
                points.Dispose();
            }

            return readable[mesh] = copy;
        }

        // The ground from above in small cells: the two upper surfaces of different color must be a millimeter apart.
        // Looked at beside the grid (differently in x and z, or edges at 45 degrees are hit too): the maps are drawn in whole
        // and half meters, and two sheets that only meet along an edge would both lie at a point on it.
        static void Layers(StringBuilder text)
        {
            const float Fine = 0.25f, Apart = 0.0009f, Highest = 0.6f, BesideX = 0.0371f, BesideZ = 0.0793f;
            var top = new Dictionary<Vector2Int, (float y, int look, string name)>();
            var below = new Dictionary<Vector2Int, (float y, int look, string name)>();
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                if (!r.enabled || r.bounds.min.y > Highest || !r.TryGetComponent(out MeshFilter f) || f.sharedMesh == null || r.GetComponentInParent<Dustline.Combat.Health>() != null)
                    continue;
                Mesh mesh = f.sharedMesh;
                Matrix4x4 place = r.transform.localToWorldMatrix;
                using (Mesh.MeshDataArray data = MeshUtility.AcquireReadOnlyMeshData(mesh))
                {
                    int count = data[0].vertexCount;
                    var points = new Unity.Collections.NativeArray<Vector3>(count, Unity.Collections.Allocator.Temp);
                    data[0].GetVertices(points);
                    var uv = new Unity.Collections.NativeArray<Vector2>(count, Unity.Collections.Allocator.Temp);
                    bool painted = data[0].HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0);
                    if (painted)
                        data[0].GetUVs(0, uv);
                    for (int s = 0; s < data[0].subMeshCount; s++)
                    {
                        if (data[0].GetSubMesh(s).topology != MeshTopology.Triangles)
                            continue;
                        Material material = r.sharedMaterials[Mathf.Min(s, r.sharedMaterials.Length - 1)];
                        // a palette has a pixel for each color, everything else is one look
                        bool palette = painted && material != null && material.mainTexture != null && material.mainTexture.width == 32;
                        var part = new Unity.Collections.NativeArray<int>(data[0].GetSubMesh(s).indexCount, Unity.Collections.Allocator.Temp);
                        data[0].GetIndices(part, s);
                        for (int t = 0; t + 2 < part.Length; t += 3)
                        {
                            Vector3 a = place.MultiplyPoint3x4(points[part[t]]), b = place.MultiplyPoint3x4(points[part[t + 1]]), c = place.MultiplyPoint3x4(points[part[t + 2]]);
                            Vector3 up = Vector3.Cross(b - a, c - a);
                            if (up.y < 0.999f * up.magnitude || up.y < 1e-6f || a.y > Highest || a.y < -2f)
                                continue;
                            int look = material == null ? 0 : material.GetHashCode();
                            if (palette)
                                look = look * 31 + Mathf.FloorToInt(uv[part[t]].x * 32f) + 32 * Mathf.FloorToInt(uv[part[t]].y * 32f);
                            int x0 = Mathf.CeilToInt((Mathf.Min(a.x, b.x, c.x) - BesideX) / Fine), x1 = Mathf.FloorToInt((Mathf.Max(a.x, b.x, c.x) - BesideX) / Fine);
                            int z0 = Mathf.CeilToInt((Mathf.Min(a.z, b.z, c.z) - BesideZ) / Fine), z1 = Mathf.FloorToInt((Mathf.Max(a.z, b.z, c.z) - BesideZ) / Fine);
                            for (int x = x0; x <= x1; x++)
                                for (int z = z0; z <= z1; z++)
                                {
                                    float px = x * Fine + BesideX, pz = z * Fine + BesideZ;
                                    float Edge(Vector3 p, Vector3 q) => (q.z - p.z) * (px - p.x) - (q.x - p.x) * (pz - p.z);
                                    if (Edge(a, b) < 0f || Edge(b, c) < 0f || Edge(c, a) < 0f)
                                        continue;
                                    var cell = new Vector2Int(x, z);
                                    var here = (a.y, look, r.name);
                                    bool any = top.TryGetValue(cell, out var first);
                                    if (!any || a.y > first.y)
                                    {
                                        if (any && first.look != look)
                                            below[cell] = first;
                                        top[cell] = here;
                                    }
                                    else if (look != first.look && (!below.TryGetValue(cell, out var second) || a.y > second.y))
                                    {
                                        below[cell] = here;
                                    }
                                }
                        }
                        part.Dispose();
                    }
                    uv.Dispose();
                    points.Dispose();
                }
            }

            var close = new Dictionary<Vector3Int, string>();
            foreach (var pair in below)
            {
                var first = top[pair.Key];
                if (first.look != pair.Value.look && first.y - pair.Value.y < Apart)
                    close[new Vector3Int(pair.Key.x, 0, pair.Key.y)] = first.name + " / " + pair.Value.name;
            }
            foreach (List<Vector3Int> group in Clusters(close.Keys, 1).Where(g => g.Count >= 3).OrderByDescending(g => g.Count))
            {
                Vector3Int middle = group[group.Count / 2];
                text.AppendLine($"LAYERS\t{Say(new Vector3(middle.x * Fine + BesideX, 0f, middle.z * Fine + BesideZ))}\t{group.Count * Fine * Fine:0.0} m2\t{string.Join(" | ", group.Select(k => close[k]).Distinct().Take(3))}");
            }
        }

        static void Drawn(Dictionary<Vector3Int, Spot> spots, HashSet<Vector3Int> wide, StringBuilder text)
        {
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                if (!r.enabled || r.bounds.size.y < 0.3f || r.GetComponent<TextMesh>() != null || r.GetComponentInParent<Dustline.Combat.Health>() != null ||
                    !r.TryGetComponent(out MeshFilter f) || f.sharedMesh == null)
                    continue;
                var copy = new GameObject(PathOf(r.transform)) { layer = DrawnLayer };
                copy.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                copy.transform.localScale = r.transform.lossyScale;
                copy.AddComponent<MeshCollider>().sharedMesh = Readable(f.sharedMesh);
            }
            Physics.SyncTransforms();

            var ghost = new Dictionary<Vector3Int, string>();
            var through = new Dictionary<Vector3Int, string>();
            var found = new Collider[8];
            foreach (Vector3Int key in wide)
            {
                float y = spots[key].Y;
                Vector3 p = At(key, y);
                if (Physics.OverlapCapsuleNonAlloc(p + Vector3.up * 0.7f, p + Vector3.up * 1.5f, 0.08f, found, 1 << DrawnLayer) > 0)
                    through[key] = found[0].name;
                foreach (Vector2Int d in Around)
                {
                    var next = new Vector3Int(key.x + d.x, key.y, key.z + d.y);
                    if (spots.ContainsKey(next))
                        continue;
                    Vector3 q = At(next, y);
                    // stopped here by a collider, and nothing to be seen within a hand's breadth of it?
                    int n = Physics.OverlapCapsuleNonAlloc(q + Vector3.up * 0.58f, q + Vector3.up * 1.7f, SlimRadius, found, ~(1 << DrawnLayer), QueryTriggerInteraction.Ignore);
                    if (n == 0)
                        continue;
                    if (!Physics.CheckCapsule(q + Vector3.up * 0.5f, q + Vector3.up * 1.8f, SlimRadius + 0.3f, 1 << DrawnLayer))
                        ghost[next] = PathOf(found[0].transform);
                    break;
                }
            }

            Report("GHOST", ghost, 3, text);
            Report("OPEN", through, 3, text);
        }

        static void Report(string what, Dictionary<Vector3Int, string> cells, int least, StringBuilder text)
        {
            foreach (List<Vector3Int> group in Clusters(cells.Keys, 1).Where(g => g.Count >= least).OrderByDescending(g => g.Count))
                text.AppendLine($"{what}\t{Say(At(group[group.Count / 2], group[0].y * 2f))}\t{group.Count * Cell * Cell:0.00} m2\t{string.Join(" | ", group.Select(k => cells[k]).Distinct().Take(3))}");
        }

        static bool Line(Collider c) => c.name.StartsWith("COL_Hedge") || c.name.StartsWith("COL_Fence") || c.name.StartsWith("COL_Wall") || c.name.StartsWith("Wall ") || c.name.StartsWith("Lintel ");

        // Containers against what is drawn: most small props and furniture have no collider of their own.
        static void Sunk(StringBuilder text)
        {
            foreach (LootContainer c in Object.FindObjectsByType<LootContainer>(FindObjectsInactive.Exclude))
            {
                Collider own = c.GetComponentInChildren<Collider>();
                if (!(own is BoxCollider box))
                    continue;
                // a little smaller, so touching is fine; the lowest part may stand in grass
                Vector3 half = Vector3.Scale(box.size, box.transform.lossyScale) * 0.5f - new Vector3(0.07f, 0.09f, 0.07f);
                Vector3 centre = box.transform.TransformPoint(box.center) + Vector3.up * 0.08f;
                if (half.x <= 0f || half.y <= 0.02f || half.z <= 0f)
                    continue;
                string own1 = PathOf(c.transform);
                var others = Physics.OverlapBox(centre, half, box.transform.rotation, 1 << DrawnLayer).Select(o => o.name).Where(n => !n.Contains(c.name)).Distinct().ToArray();
                if (others.Length > 0)
                    text.AppendLine($"SUNK\t{Say(c.transform.position)}\t{own1}\tin {string.Join(" | ", others.Take(4))}");
            }
        }

        // The folded chunks of dressing against the walls of the buildings, triangle by triangle. DressingGuard keeps this
        // empty when a map is built; what turns up here was put down past it.
        static void InWall(StringBuilder text)
        {
            var walls = DressingGuard.BuildingWalls();
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                if (!r.enabled || !r.TryGetComponent(out MeshFilter f) || f.sharedMesh == null || !DressingGuard.IsDressing(r.transform))
                    continue;
                var near = walls.FindAll(w => w.wall.Bounds.Intersects(r.bounds));
                if (near.Count == 0)
                    continue;
                Mesh mesh = Readable(f.sharedMesh);
                Matrix4x4 place = r.localToWorldMatrix;
                Vector3[] points = System.Array.ConvertAll(mesh.vertices, v => place.MultiplyPoint3x4(v));
                int[] corners = mesh.triangles;
                foreach (var (box, wall) in near)
                {
                    // the parts of one model may touch
                    if (DressingGuard.SameModel(r.transform, box.transform))
                        continue;
                    var cells = new HashSet<Vector3Int>();
                    for (int i = 0; i + 2 < corners.Length; i += 3)
                    {
                        Vector3 a = points[corners[i]], b = points[corners[i + 1]], c = points[corners[i + 2]];
                        if (WallCut.Cuts(wall, a, b, c))
                        {
                            Vector3 middle = (a + b + c) / 3f / Cell;
                            cells.Add(new Vector3Int(Mathf.RoundToInt(middle.x), 0, Mathf.RoundToInt(middle.z)));
                        }
                    }
                    foreach (List<Vector3Int> group in Clusters(cells, 3))
                        text.AppendLine($"INWALL\t{Say(new Vector3(group[0].x * Cell, box.bounds.min.y, group[0].z * Cell))}\t{PathOf(r.transform)}\tin {PathOf(box.transform)}");
                }
            }
        }

        static void Overlaps(Collider[] solids, StringBuilder text)
        {
            var said = new HashSet<(Collider, Collider)>();
            foreach (Collider a in solids)
            {
                Bounds b = a.bounds;
                if (b.size.x * b.size.z > 30f || a is MeshCollider)
                    continue;
                foreach (Collider other in Physics.OverlapBox(b.center, b.extents, Quaternion.identity, ~(1 << DrawnLayer), QueryTriggerInteraction.Ignore))
                {
                    // the parts of one thing may touch
                    if (other == a || other is MeshCollider || other.transform.parent == a.transform.parent && other.transform.parent != null && a.name.StartsWith("COL_") ||
                        other.transform.root.name == "Raid Bounds" || a.transform.root.name == "Raid Bounds" || other.transform.IsChildOf(a.transform) || a.transform.IsChildOf(other.transform) || a.gameObject == other.gameObject || !said.Add((a, other)) || !said.Add((other, a)))
                        continue;
                    // hedges, fences and garden walls grow together at their corners
                    if (Line(a) && Line(other))
                        continue;
                    if (a.GetComponentInParent<LootContainer>() != null || other.GetComponentInParent<LootContainer>() != null)
                        continue;
                    if (Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, other, other.transform.position, other.transform.rotation, out _, out float depth) && depth > 0.15f)
                        text.AppendLine($"OVERLAP\t{Say(b.center)}\t{depth:0.00} m\t{PathOf(a.transform)} | {PathOf(other.transform)}");
                }
            }
        }
    }
}
