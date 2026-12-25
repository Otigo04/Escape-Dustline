using System.Collections;
using System.Collections.Generic;
using Dustline.CameraRig;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // Locks the rooms of KeyPlan when a raid starts and hides the keys of the map. The doors are not part of the scenes: every
    // opening is measured in the loaded map, so a lock follows its house. A room is only locked if its key exists, its walls
    // really close it and nobody has to start in there; else it simply stays open.
    // What stands in a locked room is switched off until the door opens: nobody reaches or sees it through the wall.
    // Works on the loaded scene like RaiderCamps: after every Awake, before the quests hide their things.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    [DefaultExecutionOrder(-200)]
    public sealed class KeyDirector : MonoBehaviour
    {
        const float LevelWithin = 0.45f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Create(SceneManager.GetActiveScene());
        }

        // The camps and forts ask before they put anybody or anything there, whichever of the two comes first.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void TellTheCamps() => Houses.Locked = InLockedHouse;

        static bool InLockedHouse(Vector3 point)
        {
            RaidMap map = RaidMaps.ForScene(SceneManager.GetActiveScene().name);
            if (map == null)
                return false;
            foreach (LockedRoom room in KeyPlan.On(map.Id))
                foreach (LockPlace place in LockPlan.Of(room))
                    if (!place.Hut && place.Contains(point, 0.3f))
                        return true;
            return false;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Create(scene);

        static void Create(Scene scene)
        {
            RaidMap map = RaidMaps.ForScene(scene.name);
            if (map == null || Cheats.ArenaSession.Active || FindAnyObjectByType<RaidManager>() == null || FindAnyObjectByType<KeyDirector>() != null)
                return;
            var go = new GameObject("Locked Rooms");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<KeyDirector>().Place(map);
        }

        sealed class Closed
        {
            public LockedRoom Room;
            public LockPlace Place;
            public readonly List<LockedDoor> Doors = new List<LockedDoor>();
            public readonly List<GameObject> Things = new List<GameObject>();
        }

        // an opening as it really is
        struct Hole
        {
            public Vector3 Position;
            public float Yaw, Width, Height;
        }

        RaidMap map;
        System.Random random;
        ItemCatalog items;
        KeyContent content;
        Vector3 start;
        bool ready;
        readonly List<Closed> closed = new List<Closed>();
        static readonly RaycastHit[] hits = new RaycastHit[32];
        static readonly Collider[] touched = new Collider[32];

        void Place(RaidMap raidMap)
        {
            map = raidMap;
            random = new System.Random(System.Environment.TickCount ^ 0x4B31);
            items = Resources.Load<ItemCatalog>("ItemCatalog");
            content = KeyContent.Load();
            var player = FindAnyObjectByType<Player.PlayerController>();
            if (items == null || player == null)
                return;
            start = player.transform.position;
            ready = true;
            Physics.SyncTransforms();

            foreach (LockedRoom room in KeyPlan.On(map.Id))
            {
                // before Dustline > Build Keys has run nobody could open it
                if (!items.TryGet(room.Key, out ItemDefinition _))
                    continue;
                string why = "no place";
                bool done = false;
                foreach (LockPlace place in LockPlan.Of(room))
                    if (done = Lock(room, place, out why))
                        break;
                if (!done)
                    Debug.LogWarning($"[Keys] {map.Id}: {room.Key} stays open, {why}");
            }
            Evict();
            Debug.Log($"[Keys] {map.Id}: {closed.Count} locked rooms");
        }

        // Before the other Starts: every enemy is there now, also those of the camps, and none has begun to think.
        void Start()
        {
            if (!ready)
                return;
            Evict();
            HideKeys();
            StartCoroutine(CheckClosed());
        }

        // ----- locking -----

        bool Lock(LockedRoom room, LockPlace place, out string why)
        {
            why = null;
            if (place.Contains(start, 0.5f))
                why = "the raid starts in it";
            foreach (ExtractionZone exit in FindObjectsByType<ExtractionZone>(FindObjectsInactive.Include))
                if (place.Contains(exit.transform.position, 0.5f))
                    why = "there is an exit in it";
            foreach (RangedEnemy enemy in FindObjectsByType<RangedEnemy>())
                if (enemy.Definition != null && enemy.Definition.Rank == EnemyRank.Boss && place.Contains(enemy.transform.position))
                    why = "the boss is in it";
            if (why != null)
                return false;

            var holes = new List<Hole>();
            if (place.Hut)
            {
                if (!HutFits(place))
                {
                    why = "no room for the hut";
                    return false;
                }
                RoomDoor door = place.Doors[0];
                holes.Add(new Hole { Position = door.Position, Yaw = door.Yaw, Width = door.Width, Height = LockPlan.HutHeight - 0.5f });
            }
            else
                foreach (RoomDoor door in place.Doors)
                {
                    if (!Measure(door, out Hole hole))
                    {
                        why = $"no walls beside the door at {door.Position}";
                        return false;
                    }
                    holes.Add(hole);
                }
            if (holes.Count == 0)
            {
                why = "no door known";
                return false;
            }

            var lockUp = new Closed { Room = room, Place = place };
            Transform root = QuarryModels.Empty("Locked " + room.Key, transform, place.Centre);
            if (place.Hut)
                BuildHut(root, place, room.Rarity);
            foreach (Hole hole in holes)
            {
                // the plain door that hangs there makes room
                foreach (SwingDoor old in FindObjectsByType<SwingDoor>())
                    if (LockRules.Near(hole.Position, old.transform.position, hole.Width * 0.5f + 0.6f))
                        old.gameObject.SetActive(false);
                var door = QuarryModels.Empty("Locked Door", root, hole.Position, hole.Yaw).gameObject.AddComponent<LockedDoor>();
                door.Build(room, hole.Width, hole.Height, () => Open(lockUp));
                lockUp.Doors.Add(door);
                // a door on an upper storey comes and goes with its floor, or it hangs in the air over whoever stands below
                if (StoreyBuilding.At(hole.Position) != null)
                    FloorTracker.Keep(door.gameObject);
            }
            SwitchOff(lockUp);
            Strongboxes(lockUp, holes);
            closed.Add(lockUp);
            return true;
        }

        void Open(Closed room)
        {
            foreach (LockedDoor door in room.Doors)
                door.Release();
            foreach (GameObject thing in room.Things)
                if (thing != null)
                    thing.SetActive(true);
        }

        // The crates and loose things that stand in the room already.
        void SwitchOff(Closed room)
        {
            foreach (LootContainer container in new List<LootContainer>(LootContainer.Active))
                if (container != null && room.Place.Contains(container.transform.position))
                {
                    container.BehindLock = true;
                    room.Things.Add(container.gameObject);
                }
            foreach (LootPickup pickup in new List<LootPickup>(LootPickup.Active))
                if (pickup != null && room.Place.Contains(pickup.transform.position))
                    room.Things.Add(pickup.gameObject);
            foreach (GameObject thing in room.Things)
                thing.SetActive(false);
        }

        // ----- the opening -----

        // Looks for the two jambs and the lintel around the place the layout names. The wall may stand a bit further in or out
        // than the outline of the house.
        static bool Measure(in RoomDoor door, out Hole hole)
        {
            hole = default;
            Quaternion turn = Quaternion.Euler(0f, door.Yaw, 0f);
            Vector3 right = turn * Vector3.right, into = turn * Vector3.forward, floor = door.Position;
            if (NavMesh.SamplePosition(floor, out NavMeshHit ground, 1f, NavMesh.AllAreas) && Mathf.Abs(ground.position.y - floor.y) < 0.6f)
                floor.y = ground.position.y;

            float reach = door.Width * 0.5f + 1f, best = float.MaxValue;
            // from the middle of the wall outwards; a narrower place only counts if it is clearly narrower
            for (int i = 0; i < 17; i++)
            {
                // a house on stilts has its wall a whole step behind its outline: only look there if nothing is nearer
                if (i == 11 && best < float.MaxValue)
                    break;
                float depth = (i + 1) / 2 * 0.15f * (i % 2 == 0 ? -1f : 1f);
                Vector3 from = floor + into * depth + Vector3.up * 1.25f;
                if (!Wall(from, right, reach, out float a) || !Wall(from, -right, reach, out float b))
                    continue;
                float width = a + b;
                if (width < 0.9f || width < door.Width * 0.55f || width > door.Width * 1.6f || width > best - 0.08f)
                    continue;
                best = width;
                hole.Position = floor + into * depth + right * ((a - b) * 0.5f);
                hole.Width = width;
            }
            if (best == float.MaxValue)
                return false;

            hole.Yaw = door.Yaw;
            Vector3 middle = hole.Position + Vector3.up;
            hole.Height = Wall(middle, Vector3.up, 2.6f, out float up) ? Mathf.Clamp(1f + up, 1.9f, 3.4f) : 2.4f;
            // one has to be able to stand on both sides
            return NavMesh.SamplePosition(hole.Position + into, out NavMeshHit _, 0.8f, NavMesh.AllAreas)
                && NavMesh.SamplePosition(hole.Position - into, out NavMeshHit _, 0.8f, NavMesh.AllAreas);
        }

        // The nearest thing that stays: no people, no crates, nothing that breaks, no leaf of a door.
        static bool Wall(Vector3 from, Vector3 way, float reach, out float distance)
        {
            distance = reach;
            bool found = false;
            int count = Physics.RaycastNonAlloc(from, way, hits, reach, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (hits[i].distance < distance && Stays(hits[i].collider))
                {
                    distance = hits[i].distance;
                    found = true;
                }
            return found;
        }

        static bool Stays(Collider c) =>
            !(c is CharacterController) && c.GetComponentInParent<Health>() == null && c.GetComponentInParent<LootContainer>() == null
            && c.GetComponentInParent<Destructible>() == null && c.GetComponentInParent<SwingDoor>() == null && c.GetComponentInParent<LootPickup>() == null;

        // Some ways into a house are not in the layouts (a broken wall). Then the lock is only for show: say so in the log.
        IEnumerator CheckClosed()
        {
            yield return new WaitForSeconds(1.5f);
            var path = new NavMeshPath();
            foreach (Closed room in closed)
            {
                LockedDoor door = room.Doors[0];
                if (!door.IsLocked)
                    continue;
                Vector3 into = door.transform.forward;
                if (NavMesh.SamplePosition(door.Place + into * 1.1f, out NavMeshHit inside, 0.7f, NavMesh.AllAreas)
                    && NavMesh.SamplePosition(door.Place - into * 1.2f, out NavMeshHit outside, 0.7f, NavMesh.AllAreas)
                    && NavMesh.CalculatePath(outside.position, inside.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)
                    Debug.LogWarning($"[Keys] {map.Id}: {room.Room.Key} has another way in, {path.corners.Length} corners");
            }
        }

        // ----- the hut -----

        // Level ground, nothing on it, and a way around it.
        static bool HutFits(LockPlace place)
        {
            if (RaiderCamps.OnFortGround(place.Centre))
                return false;
            float x = LockPlan.HutWidth * 0.5f + LockPlan.HutWall + LockPlan.HutRoom, z = LockPlan.HutDepth * 0.5f + LockPlan.HutWall + LockPlan.HutRoom;
            for (int i = -2; i <= 2; i++)
                for (int k = -2; k <= 2; k++)
                {
                    Vector3 point = place.At(i * 0.5f * x, k * 0.5f * z);
                    if (!NavMesh.SamplePosition(point, out NavMeshHit hit, 0.7f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - place.Centre.y) > LevelWithin
                        || ArrivalPlan.Flat(hit.position, point) > 0.35f)
                        return false;
                }
            int count = Physics.OverlapBoxNonAlloc(place.Centre + Vector3.up * 1.6f, new Vector3(x - 0.6f, 1.2f, z - 0.6f), touched, Quaternion.Euler(0f, place.Yaw, 0f), ~0, QueryTriggerInteraction.Ignore);
            // people walk away or are sent away (Evict)
            for (int i = 0; i < count; i++)
                if (touched[i].GetComponentInParent<RangedEnemy>() == null)
                    return false;
            return true;
        }

        static void BuildHut(Transform root, LockPlace place, Rarity rarity)
        {
            const float W = LockPlan.HutWidth, D = LockPlan.HutDepth, T = LockPlan.HutWall, H = LockPlan.HutHeight;
            bool stone = rarity >= Rarity.Rare;
            Color wall = stone ? new Color(0.5f, 0.48f, 0.44f) : new Color(0.44f, 0.33f, 0.23f), dark = stone ? new Color(0.34f, 0.33f, 0.31f) : new Color(0.28f, 0.2f, 0.14f);
            Transform hut = QuarryModels.Empty("Hut", root, place.Centre, place.Yaw);
            hut.gameObject.AddComponent<FadeGroup>();
            var blocker = hut.gameObject.AddComponent<ScatterBlocker>();
            blocker.Setup(3.4f);

            void Wall(Vector3 center, Vector3 size)
            {
                Transform part = QuarryModels.Empty("Wall", hut, hut.TransformPoint(center), place.Yaw);
                part.gameObject.AddComponent<BoxCollider>().size = size;
                QuarryModels.Block(part, Vector3.zero, size);
                HazardParts.Box(part, "Stones", Vector3.zero, size, wall);
                if (center.y < H * 0.6f)
                    HazardParts.Box(part, "Foot", new Vector3(0f, 0.2f - size.y * 0.5f, 0f), new Vector3(size.x + 0.08f, 0.4f, size.z + 0.08f), dark);
            }
            float side = (W + T) * 0.5f, front = -(D + T) * 0.5f, beside = (W + T * 2f - LockPlan.HutDoor) * 0.5f;
            Wall(new Vector3(-side, H * 0.5f, 0f), new Vector3(T, H, D));
            Wall(new Vector3(side, H * 0.5f, 0f), new Vector3(T, H, D));
            Wall(new Vector3(0f, H * 0.5f, -front), new Vector3(W + T * 2f, H, T));
            foreach (float s in new[] { -1f, 1f })
                Wall(new Vector3(s * (LockPlan.HutDoor + beside) * 0.5f, H * 0.5f, front), new Vector3(beside, H, T));
            // over the door, no obstacle: one walks below it
            HazardParts.Box(hut, "Beam", new Vector3(0f, H - 0.25f, front), new Vector3(LockPlan.HutDoor, 0.5f, T), dark);
            // the roof falls to the back
            HazardParts.Box(hut, "Roof", new Vector3(0f, H + 0.08f, 0f), new Vector3(W + T * 2f + 0.5f, 0.16f, D + T * 2f + 0.5f), dark);
            HazardParts.Box(hut, "Roof Top", new Vector3(0f, H + 0.2f, 0.2f), new Vector3(W + T * 2f + 0.1f, 0.1f, D + T * 2f - 0.2f), wall);
            HazardParts.Box(hut, "Floor", new Vector3(0f, 0.015f, 0f), new Vector3(W, 0.03f, D), dark);
        }

        // ----- what lies in there -----

        void Strongboxes(Closed room, List<Hole> doors)
        {
            if (content == null)
                return;
            List<string> kinds = KeyPlan.Strongboxes(room.Room);
            var spots = Spots(room, doors, kinds.Count);
            LootTable tier = content.Tier(KeyPlan.Tier(room.Room));
            int extra = KeyPlan.Extra(room.Room);
            var placed = new List<LootContainer>();
            var without = new List<LootContainer>();
            foreach (string kind in kinds)
            {
                GameObject prefab = content.Container(kind);
                if (prefab == null)
                {
                    Debug.LogWarning($"[Keys] {map.Id}: no prefab for {kind} in {room.Room.Key}");
                    continue;
                }
                if (spots.Count == 0)
                {
                    without.Add(prefab.GetComponent<LootContainer>());
                    continue;
                }
                (Vector3 at, float yaw) = spots[0];
                spots.RemoveAt(0);
                GameObject box = Instantiate(prefab, at, Quaternion.Euler(0f, yaw, 0f));
                SceneManager.MoveGameObjectToScene(box, gameObject.scene);
                box.name = "Strongbox " + kind;
                var container = box.GetComponent<LootContainer>();
                container.BehindLock = true;
                if (tier != null)
                    container.SetBonus(tier, extra, extra);
                room.Things.Add(box);
                box.SetActive(false);
                placed.Add(container);
            }

            // A small back room has no ground for all of them: what the others would hold lies in the ones that stand there.
            if (placed.Count == 0)
                foreach (GameObject thing in room.Things)
                    if (thing != null && thing.TryGetComponent(out LootContainer standing))
                        placed.Add(standing);
            if (without.Count > 0 && placed.Count == 0)
                Debug.LogWarning($"[Keys] {map.Id}: no place for any strongbox in {room.Room.Key}");
            else
                for (int i = 0; i < without.Count; i++)
                    foreach (GridInventory.Entry e in ContainerLoot.Roll(without[i].Definition.Table, without[i].Definition.MinItems, without[i].Definition.MaxItems, random,
                        bonus: tier != null ? new LootBonus(tier, extra, extra) : default, level: Economy.LootLevels.Current, source: Economy.LootSource.Locked,
                        odds: Economy.LootControl.OddsFor(without[i].Definition, Economy.LootSource.Locked)).Items)
                        placed[i % placed.Count].AddExtra(e.Stack);

            // the first box stands farthest from the door
            if (placed.Count > 0)
            {
                ItemDefinition prize = KeyPlan.PickPrize(room.Room, content.tiers, (float)random.NextDouble());
                if (prize != null)
                    placed[0].AddExtra(new ItemStack(prize, 1));
            }
        }

        // Free places along the walls, the ones far from the doors first, not too close to each other. The box looks into the room.
        // A furnished house has few of them: then also those with an inner wall or a piece of furniture at their back.
        static List<(Vector3, float)> Spots(Closed room, List<Hole> doors, int wanted)
        {
            const float FromWall = 0.75f, FromDoor = 1.5f, Step = 0.4f, Free = 1.2f;
            // first with room for the biggest box, then closer together: a small room still gets its boxes
            float apart = 1.55f, wide = 0.78f, deep = 0.5f;
            var found = new List<(Vector3 at, float yaw, float far)>();
            var spots = new List<(Vector3, float)>();
            LockPlace place = room.Place;
            Vector2 half = place.Hut ? new Vector2(LockPlan.HutWidth, LockPlan.HutDepth) * 0.5f : place.Size * 0.5f - Vector2.one * 0.3f;

            void Try(Vector3 at, float yaw, bool inside)
            {
                if (!NavMesh.SamplePosition(at, out NavMeshHit hit, 0.35f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - doors[0].Position.y) > LevelWithin)
                    return;
                at.y = hit.position.y;
                float far = float.MaxValue;
                foreach (Hole door in doors)
                    far = Mathf.Min(far, ArrivalPlan.Flat(at, door.Position));
                if (far < FromDoor)
                    return;
                Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
                if (Physics.CheckBox(at + Vector3.up * 0.65f, new Vector3(wide, 0.45f, deep), turn, ~0, QueryTriggerInteraction.Ignore))
                    return;
                if (inside)
                {
                    // never in the way: something behind it, and the ground before it stays free to walk on
                    Vector3 front = turn * Vector3.forward, middle = at + Vector3.up * 0.5f;
                    if (!Wall(middle, -front, 0.8f, out float _) || Wall(middle, front, 0.35f + Free, out float _)
                        || !NavMesh.SamplePosition(at + front * 1f, out NavMeshHit _, 0.3f, NavMesh.AllAreas))
                        return;
                }
                foreach (GameObject thing in room.Things)
                    if (thing != null && ArrivalPlan.Flat(thing.transform.position, at) < apart)
                        return;
                found.Add((at, yaw, far));
            }

            void Pick()
            {
                found.Sort((a, b) => b.far.CompareTo(a.far));
                foreach (var (at, yaw, _) in found)
                    if (!spots.Exists(s => ArrivalPlan.Flat(s.Item1, at) < apart))
                        spots.Add((at, yaw));
                found.Clear();
            }

            foreach (bool roomy in new[] { true, false })
            {
                if (!roomy)
                    (apart, wide, deep) = (1.35f, 0.5f, 0.35f);
                for (int side = 0; side < 4; side++)
                {
                    bool alongX = side < 2;
                    float sign = side % 2 == 0 ? 1f : -1f, length = (alongX ? half.x : half.y) - FromWall, off = (alongX ? half.y : half.x) - FromWall;
                    if (length < 0f || off < 0f)
                        continue;
                    // looks away from its wall
                    float yaw = place.Yaw + (alongX ? sign > 0f ? 180f : 0f : sign > 0f ? 270f : 90f);
                    for (float t = -length; t <= length + 0.01f; t += Step)
                        Try(alongX ? place.At(t, sign * off) : place.At(sign * off, t), yaw, false);
                }
                Pick();
                if (spots.Count >= wanted)
                    return spots;
            }

            for (float x = FromWall - half.x; x <= half.x - FromWall; x += Step)
                for (float z = FromWall - half.y; z <= half.y - FromWall; z += Step)
                    for (int side = 0; side < 4; side++)
                        Try(place.At(x, z), place.Yaw + side * 90f, true);
            Pick();
            return spots;
        }

        // ----- enemies -----

        // Nobody starts behind a lock: whoever stands in there goes out in front of the door.
        void Evict()
        {
            if (closed.Count == 0)
                return;
            bool moved = false;
            foreach (RangedEnemy enemy in FindObjectsByType<RangedEnemy>())
                foreach (Closed room in closed)
                {
                    // (a hut is put up around whoever stands there, also in the middle of its walls)
                    if (!room.Place.Contains(enemy.transform.position, room.Place.Hut ? LockPlan.HutWall + 0.5f : 0.2f))
                        continue;
                    Transform door = room.Doors[0].transform;
                    bool placed = false;
                    for (int i = 0; i < 9; i++)
                    {
                        // beside each other, then further away
                        Vector3 wish = door.position - door.forward * (1.8f + i / 3 * 1.4f) + door.right * ((i % 3 - 1) * 1.4f);
                        if (!NavMesh.SamplePosition(wish, out NavMeshHit hit, 0.7f, NavMesh.AllAreas) || room.Place.Contains(hit.position, 0.4f)
                            || Physics.CheckSphere(hit.position + Vector3.up * 1f, 0.4f, ~0, QueryTriggerInteraction.Ignore))
                            continue;
                        enemy.transform.position = hit.position + Vector3.up * (Storeys.CentreHeight * enemy.transform.lossyScale.y);
                        Physics.SyncTransforms();
                        moved = placed = true;
                        break;
                    }
                    if (!placed)
                        Debug.LogWarning($"[Keys] {map.Id}: no place before the door of {room.Room.Key} for {enemy.name}");
                    break;
                }
            if (moved)
                Physics.SyncTransforms();
        }

        // ----- the keys -----

        void HideKeys()
        {
            var crates = new List<LootContainer>();
            foreach (LootContainer container in LootContainer.Active)
                if (container != null && !container.IsOpened && !container.IsCorpse && !container.BehindLock)
                    crates.Add(container);
            var people = new List<RangedEnemy>();
            RangedEnemy boss = null;
            foreach (RangedEnemy enemy in FindObjectsByType<RangedEnemy>())
                if (enemy.Definition != null && enemy.Definition.Corpse != null)
                {
                    if (enemy.Definition.Rank == EnemyRank.Boss)
                        boss = enemy;
                    else
                        people.Add(enemy);
                }

            // also for rooms that stay open this time: the key is for the next raid
            KeyRing ring = Save.GameSession.Current.Keys;
            foreach (LockedRoom room in KeyPlan.On(map.Id))
            {
                float chance = KeyPlan.Chance(room.Rarity);
                // whoever has a fresh one finds the others less often
                if (ring.UsesLeft(room.Key) >= KeyRing.UsesOf(room.Rarity))
                    chance *= 0.5f;
                if (!items.TryGet(room.Key, out ItemDefinition key) || random.NextDouble() >= chance)
                    continue;
                KeyHolder holder = KeyPlan.Holder(room.Rarity, boss != null, random);
                if (holder == KeyHolder.Body && people.Count == 0)
                    holder = KeyHolder.Crate;
                if (holder == KeyHolder.Boss)
                    Carry(boss, key);
                else if (holder == KeyHolder.Body)
                    Carry(people[random.Next(people.Count)], key);
                else if (crates.Count > 0)
                    crates[random.Next(crates.Count)].AddExtra(new ItemStack(key, 1));
            }
        }

        // It lies on his body. RangedEnemy turns him into a container in the moment he dies, so the key follows a frame later.
        void Carry(RangedEnemy enemy, ItemDefinition key)
        {
            var health = enemy.GetComponent<Health>();
            if (health == null)
                return;
            health.Died += dead =>
            {
                if (dead != null && this != null && isActiveAndEnabled)
                    StartCoroutine(Drop(dead.gameObject, dead.transform.position, key));
            };
        }

        static IEnumerator Drop(GameObject dead, Vector3 at, ItemDefinition key)
        {
            yield return null;
            if (dead != null && dead.TryGetComponent(out LootContainer body) && !body.IsOpened)
                body.AddExtra(new ItemStack(key, 1));
            else
                LootPickup.SpawnDropped(key, 1, at, 0f);
        }
    }
}
