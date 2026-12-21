using System;
using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Loot;
using Dustline.Player;
using Dustline.Profile;
using Dustline.Raid;
using Dustline.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Quests
{
    // The quests inside a raid: puts the quest items into containers near their places, marks the places to reach or to
    // put something down, and writes down what the player does (kills with map, weapon and distance, searched containers,
    // heals). When the raid ends it hands the RaidReport to the QuestBook. Created by itself on every raid map scene
    // (not the tutorial, not the arena); nothing in the scenes has to know about it.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class QuestRaidDirector : MonoBehaviour
    {
        // a quest item goes into the nearest closed container this close to its place, else it lies on the ground there
        const float ContainerRadius = 9f;
        const float MarkerHeight = 2.6f;

        public static QuestRaidDirector Current { get; private set; }

        // The lines of the last raid ("Night Watch: Defeat 8 enemies 5/8"), for the result screen.
        public static List<string> LastLines { get; private set; } = new List<string>();
        // A line for the HUD when an objective moves during the raid.
        public static event Action<string> Note;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Current = null;
            LastLines = new List<string>();
            Note = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Current != null || RaidManager.Instance == null)
                return;
            RaidMap map = RaidMaps.ForScene(scene.name);
            if (map == null)
                return;
            var go = new GameObject("Quest Raid Director");
            go.AddComponent<QuestRaidDirector>().Begin(RaidManager.Instance, map.Id);
        }

        RaidManager manager;
        QuestBook book;
        string mapId;
        float startTime;
        bool ended;
        readonly RaidReport report = new RaidReport();
        readonly HashSet<LootContainer> seenOpen = new HashSet<LootContainer>();
        readonly List<Zone> zones = new List<Zone>();
        // first time a quest item that spoils was in the backpack
        readonly Dictionary<string, float> pickedUp = new Dictionary<string, float>();
        readonly Dictionary<string, int> spoilSeconds = new Dictionary<string, int>();
        PlayerHealer healer;
        float nextScan;

        // A place to reach (VISIT) or to put an item down (PLACE).
        sealed class Zone
        {
            public QuestPlace Place;
            public QuestDef Quest;
            public int Objective;
            public QuestObjective Data;
            public float Held;
            public bool Done;
            public GuideMarkers Marker;
        }

        // A quest item hidden for this raid: where it lies, until it is in the backpack.
        sealed class Find
        {
            public QuestDef Quest;
            public ItemDefinition Item;
            public Vector3 At;
            public bool Done;
            public GuideMarkers Marker;
        }

        readonly List<Find> finds = new List<Find>();

        // A spot the HUD marks on the minimap and the big map: a quest item to find or a place to reach.
        public readonly struct Waypoint
        {
            public readonly Vector3 Position;
            public readonly string Label;

            public Waypoint(Vector3 position, string label)
            {
                Position = position;
                Label = label;
            }
        }

        // The open quest spots of this raid (secret quests are found, not shown).
        public List<Waypoint> Waypoints
        {
            get
            {
                var list = new List<Waypoint>();
                foreach (Find find in finds)
                    if (!find.Done && !find.Quest.secret)
                        list.Add(new Waypoint(find.At, find.Quest.name));
                foreach (Zone zone in zones)
                    if (!zone.Done && !zone.Quest.secret)
                        list.Add(new Waypoint(new Vector3(zone.Place.x, 0f, zone.Place.z), zone.Quest.name));
                return list;
            }
        }

        void Begin(RaidManager raid, string map)
        {
            Current = this;
            manager = raid;
            mapId = map;
            report.Map = map;
            startTime = Time.time;
            LastLines = new List<string>();
            // before the HUD, so the result screen sees the quests already counted
            manager.Ended += OnEnded;
            manager.EnemyDefeated += OnEnemyDefeated;
        }

        void OnDestroy()
        {
            if (manager != null)
            {
                manager.Ended -= OnEnded;
                manager.EnemyDefeated -= OnEnemyDefeated;
            }
            if (healer != null)
                healer.Healed -= OnHealed;
            foreach (Zone zone in zones)
                if (zone.Marker != null)
                    Destroy(zone.Marker.gameObject);
            foreach (Find find in finds)
                if (find.Marker != null)
                    Destroy(find.Marker.gameObject);
            if (Current == this)
                Current = null;
        }

        // one frame later: the manager has packed the backpack and the tutorial has said whether it runs
        void Start()
        {
            book = QuestRuntime.Current;
            if (book == null || manager == null || manager.TutorialRun || GameSession.Current == null || !GameSession.Current.TutorialDone)
            {
                Destroy(gameObject);
                return;
            }

            report.Night = RaidTimeChoice.Current == RaidTime.Night;
            PlaceWork();
        }

        float Now => Time.time - startTime;

        // ----- set up -----

        void PlaceWork()
        {
            ItemCatalog items = Resources.Load<ItemCatalog>("ItemCatalog");
            var used = new HashSet<string>();
            foreach (var (quest, index, o) in book.RaidWork(mapId))
            {
                if (o.kind == QuestKinds.Fetch && items != null && items.TryGet(o.item, out ItemDefinition item))
                {
                    if (o.spoil > 0)
                        spoilSeconds[o.item] = o.spoil;
                    foreach (string placeId in o.places)
                    {
                        QuestPlace place = book.Pack.Place(placeId);
                        // one piece per place, even if two quests ask for the same item there
                        if (place == null || place.map != mapId || !used.Add(o.item + "@" + placeId))
                            continue;
                        Vector3 at = Hide(item, place);
                        finds.Add(new Find { Quest = quest, Item = item, At = at, Marker = quest.secret ? null : GuideMarkers.Create() });
                    }
                }
                else if (o.kind == QuestKinds.Visit || o.kind == QuestKinds.Place)
                {
                    // a night visit only counts in a night raid
                    if ((o.cond.Contains("night") && !report.Night) || (o.cond.Contains("day") && report.Night))
                        continue;
                    QuestPlace place = book.Pack.Place(o.place);
                    if (place == null)
                        continue;
                    var zone = new Zone { Place = place, Quest = quest, Objective = index, Data = o };
                    // secrets are found, not shown
                    if (!quest.secret)
                        zone.Marker = GuideMarkers.Create();
                    zones.Add(zone);
                }
            }
        }

        // Into the nearest closed container around the place, else on the ground at the place. Returns where it is.
        static Vector3 Hide(ItemDefinition item, QuestPlace place)
        {
            var at = new Vector3(place.x, 0f, place.z);
            LootContainer best = null;
            float bestDistance = ContainerRadius;
            foreach (LootContainer container in LootContainer.Active)
            {
                if (container == null || container.IsOpened || container.IsCorpse)
                    continue;
                Vector3 p = container.transform.position;
                float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(place.x, place.z));
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = container;
                }
            }

            if (best != null)
            {
                best.AddExtra(new ItemStack(item, 1));
                return best.transform.position;
            }
            LootPickup.SpawnDropped(item, 1, at, 0f);
            return at;
        }

        // ----- during the raid -----

        void Update()
        {
            if (ended || manager == null || book == null || manager.State != RaidState.Running)
                return;

            if (healer == null && manager.Player != null && manager.Player.TryGetComponent(out healer))
                healer.Healed += OnHealed;

            foreach (LootContainer container in LootContainer.Active)
                if (container != null && container.IsOpened && seenOpen.Add(container))
                {
                    Vector3 p = container.transform.position;
                    report.Opened.Add(new OpenRecord
                    {
                        Kind = container.Definition != null ? container.Definition.Id : "", Body = container.IsCorpse, X = p.x, Z = p.z, Time = Now
                    });
                }

            if (Time.time >= nextScan)
            {
                nextScan = Time.time + 0.5f;
                NoteSpoilers();
            }

            UpdateZones();
            UpdateFinds();
        }

        // A hidden item stays marked until it is in the backpack; the nearest one also gets the trail of chevrons
        // from the player.
        void UpdateFinds()
        {
            GridInventory pack = manager.PlayerInventory != null ? manager.PlayerInventory.Inventory : null;
            Vector3? player = manager.Player != null ? manager.Player.transform.position : (Vector3?)null;
            Find nearest = null;
            float nearestDistance = float.MaxValue;
            foreach (Find find in finds)
                if (!find.Done && find.Marker != null && player.HasValue)
                {
                    float d = Vector3.Distance(find.At, player.Value);
                    if (d < nearestDistance)
                    {
                        nearestDistance = d;
                        nearest = find;
                    }
                }
            foreach (Find find in finds)
            {
                if (find.Done)
                    continue;
                if (pack != null && pack.CountOf(find.Item) > 0)
                {
                    find.Done = true;
                    find.Marker?.Hide();
                    if (!find.Quest.secret)
                        Tell($"{find.Quest.name}: {find.Item.DisplayName} found, now extract");
                    continue;
                }
                find.Marker?.Show(find.At, MarkerHeight, 1.4f, find == nearest ? player : null);
            }
        }

        void UpdateZones()
        {
            if (manager.Player == null)
                return;
            Vector3 player = manager.Player.transform.position;
            GridInventory pack = manager.PlayerInventory != null ? manager.PlayerInventory.Inventory : null;
            ItemCatalog items = null;
            foreach (Zone zone in zones)
            {
                if (zone.Done)
                    continue;
                var center = new Vector3(zone.Place.x, 0f, zone.Place.z);
                float radius = zone.Place.w > 0f ? Mathf.Max(zone.Place.w, zone.Place.d) * 0.5f : zone.Place.r;
                zone.Marker?.Show(center, MarkerHeight, Mathf.Min(radius, 6f), null);

                bool inside = zone.Place.Contains(player.x, player.z);
                ItemDefinition item = null;
                if (zone.Data.kind == QuestKinds.Place)
                {
                    items ??= Resources.Load<ItemCatalog>("ItemCatalog");
                    if (items == null || !items.TryGet(zone.Data.item, out item) || pack == null || pack.CountOf(item) <= 0)
                        inside = false;
                }

                zone.Held = inside ? zone.Held + Time.deltaTime : 0f;
                if (zone.Held < Mathf.Max(0.3f, zone.Data.hold))
                    continue;

                zone.Done = true;
                zone.Marker?.Hide();
                if (zone.Data.kind == QuestKinds.Place)
                {
                    // everything this objective still needs, as far as the backpack has it
                    int need = Mathf.Max(1, zone.Data.count - book.Progress(zone.Quest, zone.Objective));
                    int put = Mathf.Min(need, pack.CountOf(item));
                    pack.Remove(item, put);
                    report.Placed.Add(new SpotRecord { Place = zone.Place.id, Quest = zone.Quest.id, Objective = zone.Objective, Count = put, Time = Now });
                    Tell($"{zone.Quest.name}: {(put > 1 ? put + "x " : "")}{item.DisplayName} placed");
                }
                else
                {
                    report.Visited.Add(new SpotRecord { Place = zone.Place.id, Quest = zone.Quest.id, Objective = zone.Objective, Time = Now });
                    if (!zone.Quest.secret)
                        Tell($"{zone.Quest.name}: {zone.Place.name} done, now extract");
                }
            }
        }

        // The zone the player stands in right now and how far the hold is (the HUD shows it), or null.
        public (string text, float progress)? ActiveZone
        {
            get
            {
                foreach (Zone zone in zones)
                    if (!zone.Done && zone.Held > 0f && !zone.Quest.secret)
                    {
                        float hold = Mathf.Max(0.3f, zone.Data.hold);
                        string verb = zone.Data.kind == QuestKinds.Place ? "PLACING" : "HOLDING";
                        return ($"{verb}  {zone.Place.name.ToUpperInvariant()}  {Mathf.Max(0f, hold - zone.Held):0}s", Mathf.Clamp01(zone.Held / hold));
                    }
                return null;
            }
        }

        void NoteSpoilers()
        {
            if (spoilSeconds.Count == 0 || manager.PlayerInventory == null)
                return;
            foreach (GridInventory.Entry e in manager.PlayerInventory.Inventory.Entries)
                if (e.Item != null && spoilSeconds.ContainsKey(e.Item.Id) && !pickedUp.ContainsKey(e.Item.Id))
                {
                    pickedUp[e.Item.Id] = Now;
                    Tell($"{e.Item.DisplayName}: extract within {spoilSeconds[e.Item.Id] / 60f:0.#} minutes");
                }
        }

        // Seconds left before a picked up item spoils, for the HUD (null if nothing spoils).
        public float? SpoilLeft
        {
            get
            {
                float? left = null;
                foreach (KeyValuePair<string, float> pair in pickedUp)
                {
                    float l = spoilSeconds[pair.Key] - (Now - pair.Value);
                    left = left.HasValue ? Mathf.Min(left.Value, l) : l;
                }
                return left;
            }
        }

        void OnHealed(float amount) => report.Heals++;

        void OnEnemyDefeated(RangedEnemy enemy)
        {
            if (ended || enemy == null)
                return;
            EnemyDefinition def = enemy.Definition;
            EnemyRank rank = def != null ? def.Rank : EnemyRank.Scavenger;
            Equipment gear = manager.Gear;
            WeaponDefinition weapon = gear.Weapon;
            Vector3 at = enemy.transform.position;
            Vector3 player = manager.Player != null ? manager.Player.transform.position : at;
            report.Kills.Add(new KillRecord
            {
                Raider = rank == EnemyRank.Raider,
                Boss = rank == EnemyRank.Boss,
                BossId = rank == EnemyRank.Boss ? BossId(def.DisplayName) : null,
                Elite = enemy.Tier != EnemyTier.Standard,
                WeaponId = gear.WeaponItem != null ? gear.WeaponItem.Id : null,
                WeaponClass = weapon == null ? null : weapon.WeaponClass == WeaponClass.Rifle ? "rifle" : weapon.WeaponClass == WeaponClass.Pistol ? "pistol" : "melee",
                Energy = weapon != null && weapon.AmmoType == AmmoType.Energy,
                Distance = Vector2.Distance(new Vector2(at.x, at.z), new Vector2(player.x, player.z)),
                X = at.x,
                Z = at.z,
                Time = Now
            });
            NoteMoves();
        }

        // "Scrap Warlord" -> scrap_warlord
        public static string BossId(string displayName) =>
            string.IsNullOrEmpty(displayName) ? "" : displayName.Trim().ToLowerInvariant().Replace(' ', '_');

        // tells the HUD when a running objective moved (kills); the rest tells itself
        void NoteMoves()
        {
            foreach (QuestDef q in book.TrackedOrRunning())
            {
                List<int> now = book.Preview(q, LiveReport());
                List<QuestObjective> list = book.Objectives(q);
                for (int i = 0; i < list.Count && i < now.Count; i++)
                    if ((list[i].kind == QuestKinds.Kill || list[i].kind == QuestKinds.Boss) && now[i] > book.Progress(q, i))
                    {
                        Tell($"{q.name}: {now[i]}/{list[i].count}");
                        break;
                    }
            }
        }

        static void Tell(string line) => Note?.Invoke(line);

        // The raid so far as if the player extracted now with what is in the backpack (the HUD tracker previews it).
        public RaidReport LiveReport()
        {
            RaidReport live = report.Copy();
            live.Extracted = true;
            live.Seconds = Now;
            if (manager != null && manager.PlayerInventory != null)
                foreach (GridInventory.Entry e in manager.PlayerInventory.Inventory.Entries)
                    if (e.Item != null && e.Item.Category == ItemCategory.Quest)
                        live.Brought[e.Item.Id] = live.BroughtOf(e.Item.Id) + e.Count;
            return live;
        }

        // ----- the end -----

        void OnEnded(RaidResult result)
        {
            if (ended || book == null)
                return;
            ended = true;
            report.Extracted = result.Outcome == RaidState.Extracted;
            report.Seconds = Now;
            GameState state = GameSession.Current;

            var lines = new List<string>();
            if (report.Extracted)
                foreach (ItemStack stack in result.Items)
                {
                    if (stack.Item == null || stack.Item.Category != ItemCategory.Quest)
                        continue;
                    string id = stack.Item.Id;
                    if (pickedUp.TryGetValue(id, out float at) && report.Seconds - at > spoilSeconds[id])
                    {
                        // too late: it went off on the way (masterplan 6.2, Q-QM-02-04)
                        state?.Storage.Remove(stack.Item, stack.Count);
                        lines.Add($"{stack.Item.DisplayName} spoiled on the way. Faster next time.");
                        continue;
                    }
                    report.Brought[id] = report.BroughtOf(id) + stack.Count;
                }

            lines.AddRange(book.ApplyRaid(report));
            int ready = 0;
            foreach (QuestDef q in book.Pack.quests)
                if (book.Status(q) == QuestStatus.Ready)
                    ready++;
            if (ready > 0)
                lines.Add(ready == 1 ? "A quest is done: claim it at the trader" : $"{ready} quests are done: claim them at the traders");
            LastLines = lines;

            foreach (Zone zone in zones)
                zone.Marker?.Hide();
        }
    }
}
