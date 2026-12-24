using System.Collections.Generic;
using Dustline.CameraRig;
using Dustline.Characters;
using Dustline.Combat;
using Dustline.Enemies;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // The stronghold of this raid: takes a house of the map, builds the wall and the yard around it from the pieces of
    // Dustline > Build Raider Camps and moves the men in.
    public sealed partial class RaiderCamps
    {
        // fewer walls than this is no fortress
        const int FewestWalls = 4;

        readonly List<Mesh> merged = new List<Mesh>();
        Houses.House fort;

        // Returns true when there is one.
        bool PlaceFort(SquadBrain[] squads)
        {
            int men = Mathf.Min(FortPlan.Men(rules, easy, level), rules.Most - alive);
            if (men < 2 || content == null || content.Piece(FortPlanner.Wall) == null)
                return false;
            ExtractionZone[] exits = FindObjectsByType<ExtractionZone>();
            foreach (FortPlan.Site site in CampPlan.Shuffled(FortPlan.Sites(map.Id), random))
            {
                Houses.House house = houses.Find(h => h.Contains(new Vector3(site.At.x, 0f, site.At.y)));
                if (house == null || Houses.IsLocked(house.Centre) || house.Away(start) < FortPlanner.WallAt + (easy ? FortPlan.EasyFromStart : FortPlan.FromStart))
                    continue;
                List<Vector2> doors = Houses.Openings(house);
                FortPlanner.Yard yard = FortPlanner.Plan(house.Size, Remembered(p => MayBuild(house, p, exits)), doors, men, map.Difficulty > RaidDifficulty.Easy, random);
                if (doors.Count == 0 || yard.Walls < FewestWalls || yard.Posts.Count < men - FortPlan.Inside(men) || yard.Gates.Count == 0 || yard.WaysIn < 2 || !Houses.Reaches(start, On(house, yard.Gates[0])))
                    continue;
                fort = house;
                SendAway(squads, house);
                Build(site, house, yard, men, doors);
                return true;
            }
            return false;
        }

        // The planner asks for the same places again and again: every eighth of a metre is looked at once.
        static System.Func<Vector2, bool> Remembered(System.Func<Vector2, bool> ask)
        {
            var known = new Dictionary<Vector2Int, bool>();
            return p =>
            {
                Vector2Int key = Vector2Int.RoundToInt(p * 8f);
                if (!known.TryGetValue(key, out bool free))
                    known[key] = free = ask((Vector2)key / 8f);
                return free;
            };
        }

        // For whoever builds something else on the map when the raid starts: is this ground of the stronghold?
        public static bool OnFortGround(Vector3 at)
        {
            var camps = FindAnyObjectByType<RaiderCamps>();
            return camps != null && camps.fort != null && camps.fort.Away(at) < FortPlanner.WallAt + 2f;
        }

        // Open, level ground where nothing stands and nothing drives.
        bool MayBuild(Houses.House house, Vector2 local, ExtractionZone[] exits)
        {
            Vector3 at = house.World(local);
            foreach (Rect lane in FortPlan.Lanes(map.Id))
                if (lane.Contains(new Vector2(at.x, at.z)))
                    return false;
            foreach (ExtractionZone exit in exits)
                if (ArrivalPlan.Flat(exit.transform.position, at) < FortPlan.FromExit)
                    return false;
            return !ArrivalPlan.Dangerous(map.Id, at, at) && Houses.Ground(house, local, 0, out at) && Mathf.Abs(at.y - house.Centre.y) <= 1.2f && Houses.IsClear(at);
        }

        static Vector3 On(Houses.House house, Vector2 local)
        {
            Vector3 at = house.World(local);
            return NavMesh.SamplePosition(at, out NavMeshHit hit, 1.5f, NavMesh.AllAreas) && ArrivalPlan.Flat(hit.position, at) < 0.6f ? new Vector3(at.x, hit.position.y, at.z) : at;
        }

        // Scavengers do not live with raiders: their squads leave this place, as long as there are others on the map.
        void SendAway(SquadBrain[] squads, Houses.House house)
        {
            int scavengers = 0;
            var here = new List<SquadBrain>();
            foreach (SquadBrain squad in squads)
            {
                bool scav = squad != null && squad.Members.Count > 0, near = scav;
                if (!scav)
                    continue;
                foreach (RangedEnemy member in squad.Members)
                {
                    scav &= member != null && member.Definition != null && member.Definition.Rank == EnemyRank.Scavenger;
                    near &= member != null && house.Away(member.transform.position) < FortPlanner.WallAt + 2f;
                }
                if (!scav)
                    continue;
                scavengers++;
                if (near)
                    here.Add(squad);
            }
            foreach (SquadBrain squad in here)
            {
                if (scavengers-- <= 1)
                    return;
                foreach (RangedEnemy member in squad.Members)
                {
                    alive--;
                    DestroyImmediate(member.gameObject);
                }
                // only the brain: its object may carry the camp's things
                DestroyImmediate(squad);
            }
        }

        void Build(in FortPlan.Site site, Houses.House house, FortPlanner.Yard yard, int men, List<Vector2> doors)
        {
            Quaternion Turn(float yaw) => Quaternion.Euler(0f, house.Yaw + yaw, 0f);
            Transform root = new GameObject("Fort " + site.Id).transform;
            root.SetParent(transform, false);
            root.position = house.Centre;

            // every side of the wall for itself, so only the one before the player fades
            var groups = new Dictionary<string, Transform>();
            Transform Group(string title, bool fades)
            {
                if (groups.TryGetValue(title, out Transform group))
                    return group;
                group = new GameObject(title).transform;
                group.SetParent(root, false);
                if (fades)
                    group.gameObject.AddComponent<FadeGroup>();
                else
                    group.gameObject.AddComponent<StaysSolid>();
                return groups[title] = group;
            }
            int posts = 0;
            foreach (FortPlanner.Piece piece in yard.Pieces)
            {
                if (yard.Siren.HasValue && piece.Model == CampKits.Siren)
                    continue;
                GameObject prefab = content.Piece(piece.Model);
                if (prefab == null)
                    continue;
                bool wall = piece.Model == FortPlanner.Wall || piece.Model == FortPlanner.Scrap || piece.Model == FortPlanner.Gate;
                Transform parent = wall ? Group("Wall " + Mathf.RoundToInt(Mathf.Repeat(piece.Yaw, 360f) / 90f), true)
                    : piece.Model == CampKits.Watchpost ? Group("Watchpost " + posts++, true) : Group("Yard", false);
                Instantiate(prefab, On(house, piece.At), Turn(piece.Yaw), parent);
            }
            foreach (Transform group in groups.Values)
                Merge(group);

            CampSize[] loot = map.Difficulty >= RaidDifficulty.Hard ? new[] { CampSize.Large, CampSize.Medium } : new[] { CampSize.Medium, CampSize.Small };
            for (int i = 0; i < yard.Crates.Count && i < loot.Length; i++)
            {
                GameObject crate = content.Crate(loot[i]);
                if (crate == null)
                    continue;
                Vector3 at = On(house, yard.Crates[i].At);
                Instantiate(crate, at, Turn(yard.Crates[i].Yaw), root);
                Vector2 size = FortPlanner.Footprint("Crate");
                var hole = new GameObject("Crate Hole").AddComponent<NavMeshObstacle>();
                hole.transform.SetParent(root, false);
                hole.transform.SetPositionAndRotation(at, Turn(yard.Crates[i].Yaw));
                hole.shape = NavMeshObstacleShape.Box;
                hole.center = Vector3.up * 0.5f;
                hole.size = new Vector3(size.x, 1f, size.y);
                hole.carving = true;
            }
            if (yard.Fire.HasValue)
                Fire(root, On(house, yard.Fire.Value));
            // no barrels in the gates
            root.gameObject.AddComponent<ScatterBlocker>().Setup(house.Size.magnitude * 0.5f + FortPlanner.WallAt + 2f);
            Physics.SyncTransforms();

            List<SquadBrain> live = MoveIn(site, house, yard, men, doors, Turn);
            if (yard.Siren.HasValue && content.siren != null)
            {
                GameObject siren = Instantiate(content.siren, On(house, yard.Siren.Value.At), Turn(yard.Siren.Value.Yaw), root);
                siren.AddComponent<Health>();
                siren.AddComponent<CampAlarm>().Init(live, rules, true);
            }
            root.gameObject.AddComponent<FortWatch>().Init(house, live, yard.Music.HasValue ? On(house, yard.Music.Value) : house.Centre, easy);
        }

        List<SquadBrain> MoveIn(in FortPlan.Site site, Houses.House house, FortPlanner.Yard yard, int men, List<Vector2> doors, System.Func<float, Quaternion> turn)
        {
            var live = new List<SquadBrain>();
            float patience = easy ? IndoorPlan.EasyPatience : 0f;
            string title = "Squad Fort " + site.Id;
            void Add(string part, Vector3 at, SquadRoutine routine, Vector3[] round, List<RangedEnemy> squad)
            {
                if (squad.Count == 0)
                    return;
                SquadBrain brain = Squad(title + part, at, routine, round, squad);
                brain.Stays = true;
                brain.Hearing = routine == SquadRoutine.Patrol ? 1f : 0.85f;
                live.Add(brain);
            }

            // the leader and his guards in the house
            var inside = new List<RangedEnemy>();
            List<string> guards = easy ? new List<string>() : CampPlan.Men(FortPlan.Inside(men), rules, random);
            var places = new List<Vector3>();
            foreach (Houses.Spot spot in Houses.Spots(house, doors, random))
            {
                if (places.Count >= FortPlan.Inside(men))
                    break;
                if (spot.Floor > 0 || places.Exists(p => ArrivalPlan.Flat(p, spot.At) < 2f) || places.Count == 0 && !Houses.Reaches(start, spot.At))
                    continue;
                places.Add(spot.At);
                RangedEnemy man = Make(places.Count == 1 ? FortPlan.Leader(rules) : guards[places.Count - 1], spot.At, Quaternion.LookRotation(-spot.Out), " (Fort)");
                if (man == null)
                    continue;
                if (places.Count == 1 && !easy && rules.FortMen < 7)
                    man.SetTier(EnemyTier.Veteran);
                EnemyRest.Settle(man, RestPose.Stand, patience);
                inside.Add(man);
            }
            Add(" House", house.Centre, SquadRoutine.Guard, null, inside);
            int left = men - inside.Count;

            // one after the other round the house, each a squad of his own: side by side they would walk into the wall
            int walkers = yard.Round.Count >= 4 ? Mathf.Min(FortPlan.Walkers(men), left) : 0;
            for (int w = 0; w < walkers; w++)
            {
                int first = w * yard.Round.Count / walkers;
                var round = new Vector3[yard.Round.Count];
                for (int i = 0; i < round.Length; i++)
                    round[i] = On(house, yard.Round[(first + i) % round.Length]);
                RangedEnemy man = Make(CampPlan.Regular(rules, random), round[0], Quaternion.LookRotation(Vector3.ProjectOnPlane(round[1] - round[0], Vector3.up)), " (Fort)");
                if (man != null)
                {
                    left--;
                    Add(" Round " + w, round[0], SquadRoutine.Patrol, round, new List<RangedEnemy> { man });
                }
            }

            // the rest in the yard, in groups of three at most: a fight does not bring all of them at once, the alarm does
            List<string> kinds = easy ? null : CampPlan.Men(left, rules, random);
            var group = new List<RangedEnemy>();
            int number = 0;
            foreach (FortPlanner.Post post in FortPlan.Posts(yard.Posts, left))
            {
                RangedEnemy man = Make(kinds == null ? EnemyRoster.Raider : kinds[number], On(house, post.At), turn(post.Yaw), " (Fort)");
                number++;
                if (man == null)
                    continue;
                EnemyRest.Settle(man, FortPlan.Pose(post.Task), patience);
                group.Add(man);
                if (group.Count < EnemyRange.SquadMost)
                    continue;
                Add(" Yard " + number, group[0].transform.position, SquadRoutine.Guard, null, group);
                group = new List<RangedEnemy>();
            }
            if (group.Count > 0)
                Add(" Yard " + number, group[0].transform.position, SquadRoutine.Guard, null, group);
            return live;
        }

        readonly Dictionary<Mesh, Mesh> plain = new Dictionary<Mesh, Mesh>();

        // A copy with plain normals, one per kind of piece.
        Mesh Plain(Mesh packed)
        {
            if (plain.TryGetValue(packed, out Mesh copy))
                return copy;
            copy = LakeIce.Unpacked(packed);
            plain[packed] = copy;
            merged.Add(copy);
            return copy;
        }

        // The pieces of a group are drawn as one. Their boxes stay where they are.
        void Merge(Transform group)
        {
            MeshFilter[] parts = group.GetComponentsInChildren<MeshFilter>();
            if (parts.Length < 2)
                return;
            Material material = parts[0].GetComponent<MeshRenderer>().sharedMaterial;
            var all = new CombineInstance[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                Mesh mesh = parts[i].sharedMesh;
                if (mesh == null || !mesh.isReadable || mesh.subMeshCount > 1 || parts[i].GetComponent<MeshRenderer>().sharedMaterial != material)
                    return;
                // CombineMeshes leaves out meshes with packed normals: the wall would be there but not to be seen
                if (mesh.GetVertexAttributeFormat(UnityEngine.Rendering.VertexAttribute.Normal) != UnityEngine.Rendering.VertexAttributeFormat.Float32)
                    mesh = Plain(mesh);
                all[i] = new CombineInstance { mesh = mesh, transform = group.worldToLocalMatrix * parts[i].transform.localToWorldMatrix };
            }
            var one = new Mesh { name = group.name };
            one.CombineMeshes(all, true, true);
            merged.Add(one);
            foreach (MeshFilter part in parts)
                DestroyImmediate(part.gameObject);
            var look = new GameObject("Mesh");
            look.transform.SetParent(group, false);
            look.AddComponent<MeshFilter>().sharedMesh = one;
            var renderer = look.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }
    }
}
