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
using Dustline.World;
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

        public static QuestRaidDirector Current { get; private set; }

        // The lines of the last raid ("Night Watch: Defeat 8 enemies 5/8"), for the result screen.
        public static List<string> LastLines { get; private set; } = new List<string>();
        // the giver of each of these lines, "" where nobody speaks
        public static List<string> LastGivers { get; private set; } = new List<string>();
        // the giver of the quest the last Note was about, null for none
        public static string NoteGiver { get; private set; }
        // A line for the HUD when an objective moves during the raid.
        public static event Action<string> Note;
        // Does the dust storm run right now? Set by the HarvestDirector (condition "storm").
        public static Func<bool> StormNow;
        // Does the player stand on a wagon that is moving right now? Set by the trains of Tungelheim Depot (condition "on_train").
        public static Func<bool> OnTrainNow;
        // Is the player on board the 4:15, in the exit "the_415"? Set by the same (condition "the_415"). Has to be true still
        // while RaidManager.Extract runs: it is asked once more when the raid ends.
        public static Func<bool> In415Now;
        // Does the player ride the sled right now? Set by Blackpine Forest (condition "on_sled").
        public static Func<bool> OnSledNow;
        // Is the player in the cabin of the gondola? Set by the same (condition "last_gondola"). Like In415Now it has to be
        // true still while RaidManager.Extract runs.
        public static Func<bool> InGondolaNow;
        // Does the player ride a bucket of the ropeway right now? Set by Kestrel Quarry (condition "on_ropeway").
        public static Func<bool> OnRopewayNow;
        // How many of the four ways are blasted open? Set by the same (condition "blasts:<n>"). Asked once more when the raid
        // ends, so it has to answer still while RaidManager.Extract runs.
        public static Func<int> BlastsOpenedNow;
        // Does the player stand on a roof (or on a bridge between two roofs) right now? Set by Old Tungelheim (condition "on_roof").
        public static Func<bool> OnRoofNow;
        // How often has the town clock struck in this raid? Set by the same (conditions "bells:<n>" and "bell_rings"). Asked once
        // more when the raid ends, so it has to answer still while RaidManager.Extract runs.
        public static Func<int> BellsHeardNow;
        // Does the player ride the last tram, or has he in this raid? Set by the same (condition "rode_tram"). Once true counts
        // for the whole raid.
        public static Func<bool> RodeTramNow;
        // The five of Checkpoint Zero, all set by its border mechanics. The first four are asked every frame, and once true
        // they count for the whole raid, so it does not matter whether they answer "right now" or "in this raid".
        // Has a visa desk stamped the player's visa? (condition "visa")
        public static Func<bool> VisaStampedNow;
        // Does the luggage belt carry the player through the scanner in the wall? (condition "rode_belt")
        public static Func<bool> BeltRiddenNow;
        // Does the alarm of the wall ring? (conditions "alarm" and "no_alarm")
        public static Func<bool> AlarmRaisedNow;
        // Has the player walked over the white line on the bridge, from west to east? (condition "crossed_line")
        public static Func<bool> ZeroLineCrossedNow;
        // Does the player sit at one of the heavy guns on the wall walk? Asked at the moment an enemy falls, so it has to be
        // true still while the death of whoever the gun hits is told (condition "wall_gun").
        public static Func<bool> WallGunKillNow;
        // The seven of Rust Harbor, all set by its mechanics (HarborPaths).
        // Does the player sit in a boat right now? (condition "on_boat")
        public static Func<bool> OnBoatNow;
        // Has the player got out of the boat at this landing (HarborPlan.Landings: "market", "barge" ...)? Asked every frame for
        // every landing. Once true counts for the whole raid, so "right now" and "in this raid" are both fine. (condition "landed:<id>")
        public static Func<string, bool> BoatLandedNow;
        // The next three are asked at the moment an enemy falls, like WallGunKillNow: is it a harpoon the player mans, the water of
        // the harbor he was washed into, or a net full of fish that brings him down? (conditions "harpoon", "drowned", "fish_net")
        public static Func<bool> HarpoonKillNow;
        public static Func<bool> DrownedNow;
        public static Func<bool> FishNetKillNow;
        // Is the great tank of the aquarium broken, does the lamp of the lighthouse burn? Asked every frame, once true counts for
        // the whole raid. (conditions "tank_burst" and "lamp_lit")
        public static Func<bool> TankBurstNow;
        public static Func<bool> LampLitNow;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Current = null;
            LastLines = new List<string>();
            LastGivers = new List<string>();
            Note = null;
            StormNow = null;
            OnTrainNow = null;
            In415Now = null;
            OnSledNow = null;
            InGondolaNow = null;
            OnRopewayNow = null;
            BlastsOpenedNow = null;
            OnRoofNow = null;
            BellsHeardNow = null;
            RodeTramNow = null;
            VisaStampedNow = null;
            BeltRiddenNow = null;
            AlarmRaisedNow = null;
            ZeroLineCrossedNow = null;
            WallGunKillNow = null;
            OnBoatNow = null;
            BoatLandedNow = null;
            HarpoonKillNow = null;
            DrownedNow = null;
            FishNetKillNow = null;
            TankBurstNow = null;
            LampLitNow = null;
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
        readonly CarriedIn carriedIn = new CarriedIn();
        PlayerHealer healer;
        float nextScan;
        // how much wheat stood around the Reaper's floor at the start (0 = not known yet)
        float ringAtStart;

        // A place to reach or to do something in (VISIT), or to put an item down (PLACE).
        internal sealed class Zone
        {
            public QuestPlace Place;
            public QuestDef Quest;
            public int Objective;
            public QuestObjective Data;
            public float Held;
            public bool Done;
            // PLACE: what goes there, and how many pieces already did in this raid
            public ItemDefinition Item;
            public int Put;
            public QuestSpotMarker Marker;
            // What is to be done in a house counts in the house, not from the street through its wall (HouseOf).
            public Houses.House House;
        }

        List<Houses.House> houses;

        // The house a place is in: only being in there counts then. Null: the place is outdoors, or it cannot be told (nobody
        // can stand in there or get in), then the whole place counts as before, so no quest becomes impossible.
        internal static Houses.House HouseOf(QuestPlace place, List<Houses.House> houses)
        {
            // a yard or a street is no room, whatever stands in its middle
            if (place.w > 0f && place.d > 0f)
                return null;
            var centre = new Vector3(place.x, 0f, place.z);
            foreach (Houses.House house in houses)
                if (house.Contains(centre, -0.5f) && HasRoom(house, place))
                    return house;
            return null;
        }

        // Somewhere in there one has to be able to stand and to get to, else it could never be done.
        static bool HasRoom(Houses.House house, QuestPlace place)
        {
            const int Tries = 6;
            // a house of one floor knows the height of its ground itself (the canteen on the upper terrace)
            int floor = house.Floors > 1 ? Mathf.Max(0, place.floor) : 0;
            var spots = new List<Vector3>();
            Vector2 half = house.Size * 0.5f - Vector2.one * 0.6f;
            for (float x = -half.x; x <= half.x; x += 0.75f)
                for (float y = -half.y; y <= half.y; y += 0.75f)
                    if (Houses.Ground(house, new Vector2(x, y), floor, out Vector3 at) && place.Contains(at.x, at.z) && !Houses.IsLocked(at))
                        spots.Add(at);
            var centre = new Vector2(place.x, place.z);
            spots.Sort((a, b) => (new Vector2(a.x, a.z) - centre).sqrMagnitude.CompareTo((new Vector2(b.x, b.z) - centre).sqrMagnitude));
            // spread over all of them: a spot on a table leads nowhere
            for (int i = 0; i < Tries && i < spots.Count; i++)
                if (Houses.LeadsOut(house, spots[spots.Count <= Tries ? i : i * (spots.Count - 1) / (Tries - 1)]))
                    return true;
            return false;
        }

        // Is somebody here in the place? In a house he has to be past its wall.
        internal static bool Counts(QuestPlace place, Houses.House house, Vector3 at, float feet) =>
            place.Contains(at.x, at.z) && place.OnFloor(feet) && (house == null || house.Contains(at, -InsideBy));

        // the middle of a man in a room is further than this from the outside of its wall
        const float InsideBy = 0.2f;

        // A quest item hidden for this raid: where it lies, until it is in the backpack.
        sealed class Find
        {
            public QuestDef Quest;
            public ItemDefinition Item;
            public Vector3 At;
            public bool Done;
        }

        readonly List<Find> finds = new List<Find>();

        // Where something is to be searched or fought, or the exit to leave by: nothing to stand on, only a mark on the maps.
        sealed class Area
        {
            public QuestDef Quest;
            public int Objective;
            public QuestObjective Data;
            public QuestPlace Place;
            public bool Done;

            public bool IsExit => Data.kind == QuestKinds.Extract;
        }

        readonly List<Area> areas = new List<Area>();
        // more places than this are a riddle (the falcon caches, the hour doors), the quest text says how to find them
        const int MostSearchPlaces = 2;

        // A spot the HUD marks on the minimap and the big map: a quest item to find or a place to reach.
        public readonly struct Waypoint
        {
            public readonly Vector3 Position;
            public readonly string Label;
            // where to go first: the nearest open spot of the first marked quest
            public readonly bool Main;

            public Waypoint(Vector3 position, string label, bool main = false)
            {
                Position = position;
                Label = label;
                Main = main;
            }
        }

        // The quests whose spots are marked (MarkQuests), the main one first.
        readonly List<QuestDef> marked = new List<QuestDef>();

        // The open spots of the marked quests (secret quests are found, not shown).
        public List<Waypoint> Waypoints
        {
            get
            {
                var list = new List<Waypoint>();
                foreach (QuestDef quest in marked)
                {
                    foreach (Find find in finds)
                        if (find.Quest == quest && !find.Done)
                            list.Add(new Waypoint(find.At, quest.name, quest == marked[0]));
                    foreach (Zone zone in zones)
                        if (zone.Quest == quest && !zone.Done)
                            list.Add(new Waypoint(new Vector3(zone.Place.x, zone.Place.Height, zone.Place.z), quest.name, quest == marked[0]));
                    foreach (Area area in areas)
                        if (area.Quest == quest && IsOpen(area) && !IsInside(area))
                            list.Add(new Waypoint(new Vector3(area.Place.x, area.Place.Height, area.Place.z), quest.name, quest == marked[0]));
                }

                // of the first quest only the nearest spot leads
                Vector3 player = manager != null && manager.Player != null ? manager.Player.transform.position : Vector3.zero;
                int main = -1;
                for (int i = 0; i < list.Count; i++)
                    if (list[i].Main && (main < 0 || (list[i].Position - player).sqrMagnitude < (list[main].Position - player).sqrMagnitude))
                        main = i;
                for (int i = 0; i < list.Count; i++)
                    if (list[i].Main && i != main)
                        list[i] = new Waypoint(list[i].Position, list[i].Label);
                return list;
            }
        }

        // Only the tracked quests are marked, so the map never fills with "!" (feedback 0.6.1). If none of them has an open
        // spot on this map, the first running quest that has one.
        void MarkQuests()
        {
            marked.Clear();
            foreach (QuestDef quest in book.TrackedOrRunning())
                if (HasOpenSpot(quest) && !marked.Contains(quest))
                    marked.Add(quest);
            if (marked.Count > 0)
                return;
            foreach (SavedQuest saved in book.Save.quests)
            {
                QuestDef quest = saved.state == QuestState.Active ? book.Def(saved.id) : null;
                if (quest == null || quest.secret || !HasOpenSpot(quest))
                    continue;
                marked.Add(quest);
                return;
            }
        }

        // The exit is shown when the rest of the quest is done, before that it would lead the player home too early.
        bool IsOpen(Area area)
        {
            if (area.Done || !area.IsExit)
                return !area.Done;
            foreach (Find find in finds)
                if (find.Quest == area.Quest && !find.Done)
                    return false;
            foreach (Zone zone in zones)
                if (zone.Quest == area.Quest && !zone.Done)
                    return false;
            foreach (Area other in areas)
                if (other.Quest == area.Quest && !other.IsExit && !other.Done)
                    return false;
            return true;
        }

        // who is there needs no mark
        bool IsInside(Area area)
        {
            if (manager == null || manager.Player == null)
                return false;
            Transform player = manager.Player.transform;
            return area.Place.Contains(player.position.x, player.position.z) && area.Place.OnFloor(Storeys.Feet(player));
        }

        void UpdateAreas()
        {
            RaidReport live = null;
            foreach (Area area in areas)
            {
                if (area.Done || area.IsExit)
                    continue;
                live ??= LiveReport();
                List<int> now = book.Preview(area.Quest, live);
                if (area.Objective >= now.Count)
                    continue;
                // a series and a number of raids want only one raid's work today
                bool perRaid = area.Data.kind == QuestKinds.Streak || area.Data.kind == QuestKinds.Raids;
                area.Done = perRaid ? now[area.Objective] > book.Progress(area.Quest, area.Objective) : now[area.Objective] >= area.Data.count;
            }
        }

        bool HasOpenSpot(QuestDef quest)
        {
            foreach (Area area in areas)
                if (area.Quest == quest && IsOpen(area))
                    return true;
            foreach (Find find in finds)
                if (find.Quest == quest && !find.Done)
                    return true;
            foreach (Zone zone in zones)
                if (zone.Quest == quest && !zone.Done)
                    return true;
            return false;
        }

        void Begin(RaidManager raid, string map)
        {
            Current = this;
            manager = raid;
            mapId = map;
            report.Map = map;
            startTime = Time.time;
            LastLines = new List<string>();
            LastGivers = new List<string>();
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
            if (manager.PlayerInventory != null)
                foreach (GridInventory.Entry e in manager.PlayerInventory.Inventory.Entries)
                    if (e.Item != null && e.Item.Category == ItemCategory.Quest)
                        carriedIn.Add(e.Item.Id, e.Count);
            PlaceWork();
            MarkQuests();
        }

        float Now => Time.time - startTime;

        // ----- Harvest Fields -----

        const float RingRadius = 24f;

        bool OnFields => mapId == HarvestLayout.MapId;

        bool StormRuns => OnFields && StormNow != null && StormNow();

        bool InWheat => OnFields && manager.Player != null && Wheat.IsTall(manager.Player.transform.position);

        // At least a third of the wheat around the threshing floor is left (true if it was never seen standing).
        bool RingStands => OnFields && (ringAtStart <= 0f || Wheat.Cover(HarvestLayout.BossHome, RingRadius) >= ringAtStart / 3f);

        // ----- Tungelheim Depot -----

        bool OnDepot => mapId == DepotPlan.MapId;

        bool OnTrain => OnDepot && OnTrainNow != null && OnTrainNow();

        bool In415 => OnDepot && In415Now != null && In415Now();

        // ----- Blackpine Forest -----

        const string MarketTree = "f_market_tree";

        bool OnForest => mapId == ForestPlan.MapId;

        bool OnSled => OnForest && OnSledNow != null && OnSledNow();

        bool InGondola => OnForest && InGondolaNow != null && InGondolaNow();

        // Power for the tree of the winter market: whatever a quest puts down there switches the lights on.
        void NotePlaced(QuestPlace place)
        {
            if (OnForest && place.id == MarketTree && ForestDirector.Current != null && !ForestDirector.Current.IsRunning(ForestEvent.LightsComeOn))
                ForestDirector.Current.Force(ForestEvent.LightsComeOn);
        }

        // ----- Kestrel Quarry -----

        bool OnQuarry => mapId == QuarryPlan.MapId;

        bool OnRopeway => OnQuarry && OnRopewayNow != null && OnRopewayNow();

        int BlastsOpened => OnQuarry && BlastsOpenedNow != null ? BlastsOpenedNow() : 0;

        // ----- Old Tungelheim -----

        bool rodeTram;
        int bellsSeen;
        float bellEnds;

        bool OnOldTown => mapId == OldTownPlan.MapId;

        bool OnRoof => OnOldTown && OnRoofNow != null && OnRoofNow();

        int BellsHeard => OnOldTown && BellsHeardNow != null ? BellsHeardNow() : 0;

        bool BellRings => OnOldTown && Time.time < bellEnds;

        // Every new stroke rings for a while, and a ride on the last tram is not forgotten.
        void NoteTown()
        {
            if (!OnOldTown)
                return;
            int bells = BellsHeard;
            if (bells > bellsSeen)
                bellEnds = Time.time + OldTownPlan.BellSeconds;
            bellsSeen = bells;
            rodeTram |= RodeTramNow != null && RodeTramNow();
        }

        // ----- Checkpoint Zero -----

        bool visa, rodeBelt, alarm, crossedLine;

        bool OnCheckpoint => mapId == CheckpointPlan.MapId;

        bool AtWallGun => OnCheckpoint && WallGunKillNow != null && WallGunKillNow();

        // A stamp, a ride, an alarm and a step over the line are not forgotten.
        void NoteBorder()
        {
            if (!OnCheckpoint)
                return;
            visa |= VisaStampedNow != null && VisaStampedNow();
            rodeBelt |= BeltRiddenNow != null && BeltRiddenNow();
            alarm |= AlarmRaisedNow != null && AlarmRaisedNow();
            crossedLine |= ZeroLineCrossedNow != null && ZeroLineCrossedNow();
        }

        // ----- Rust Harbor -----

        bool OnHarbor => mapId == HarborPlan.MapId;

        bool OnBoat => OnHarbor && OnBoatNow != null && OnBoatNow();

        bool ByHarpoon => OnHarbor && HarpoonKillNow != null && HarpoonKillNow();

        bool ByWater => OnHarbor && DrownedNow != null && DrownedNow();

        bool ByFishNet => OnHarbor && FishNetKillNow != null && FishNetKillNow();

        // Where the boat has landed, the broken tank and the lamp are not forgotten.
        void NoteHarbor()
        {
            if (!OnHarbor)
                return;
            report.TankBurst |= TankBurstNow != null && TankBurstNow();
            report.LampLit |= LampLitNow != null && LampLitNow();
            if (BoatLandedNow == null)
                return;
            foreach (HarborPlan.Landing landing in HarborPlan.Landings)
                if (!report.Landed.Contains(landing.Id) && BoatLandedNow(landing.Id))
                    report.Landed.Add(landing.Id);
        }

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
                        finds.Add(new Find { Quest = quest, Item = item, At = at });
                    }
                }
                else if (o.kind == QuestKinds.Search || o.kind == QuestKinds.Kill || o.kind == QuestKinds.Streak || o.kind == QuestKinds.Raids || o.kind == QuestKinds.Extract)
                {
                    if ((o.cond.Contains("night") && !report.Night) || (o.cond.Contains("day") && report.Night))
                        continue;
                    AddArea(quest, index, o, o.place);
                    if (o.places.Count <= MostSearchPlaces)
                        foreach (string placeId in o.places)
                            AddArea(quest, index, o, placeId);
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
                    if (o.kind == QuestKinds.Place && items != null && items.TryGet(o.item, out ItemDefinition put))
                        zone.Item = put;
                    zone.House = HouseOf(place, houses ??= Houses.Find());
                    // secrets are found, not shown
                    if (!quest.secret)
                        zone.Marker = QuestSpotMarker.Create(new Vector3(place.x, place.Height, place.z), place.w > 0f ? Mathf.Max(place.w, place.d) * 0.5f : place.r);
                    zones.Add(zone);
                }
            }
        }

        void AddArea(QuestDef quest, int index, QuestObjective o, string placeId)
        {
            QuestPlace place = string.IsNullOrEmpty(placeId) ? null : book.Pack.Place(placeId);
            if (place != null && place.map == mapId)
                areas.Add(new Area { Quest = quest, Objective = index, Data = o, Place = place });
        }

        // Into the nearest closed container around the place, else on the ground at the place. Returns where it is.
        static Vector3 Hide(ItemDefinition item, QuestPlace place)
        {
            var at = new Vector3(place.x, place.Height, place.z);
            LootContainer best = null;
            float bestDistance = ContainerRadius;
            foreach (LootContainer container in LootContainer.Active)
            {
                if (container == null || container.IsOpened || container.IsCorpse)
                    continue;
                Vector3 p = container.transform.position;
                if (!place.OnFloor(p.y))
                    continue;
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

            NoteTown();
            NoteBorder();
            NoteHarbor();
            foreach (LootContainer container in LootContainer.Active)
                if (container != null && container.IsOpened && seenOpen.Add(container))
                {
                    Vector3 p = container.transform.position;
                    report.Opened.Add(new OpenRecord
                    {
                        Kind = container.Definition != null ? container.Definition.Id : "", Body = container.IsCorpse, Worn = WornNow(), Storm = StormRuns, OnTrain = OnTrain, OnRoof = OnRoof, X = p.x, Z = p.z, Time = Now
                    });
                }

            if (Time.time >= nextScan)
            {
                nextScan = Time.time + 0.5f;
                NoteSpoilers();
                UpdateAreas();
                MarkQuests();
                if (OnFields && ringAtStart <= 0f)
                    ringAtStart = Wheat.Cover(HarvestLayout.BossHome, RingRadius);
            }

            UpdateZones();
            UpdateFinds();
        }

        // A hidden item stays on the maps (yellow "!") until it is in the backpack. No arrow or trail in the world:
        // the player finds the way himself (owner: guidance like a tutorial takes the raid away).
        void UpdateFinds()
        {
            GridInventory pack = manager.PlayerInventory != null ? manager.PlayerInventory.Inventory : null;
            if (pack == null)
                return;
            foreach (Find find in finds)
            {
                // of several pieces of one kind (the dog tags) only as many are found as the backpack holds: the nearest ones
                if (find.Done || carriedIn.Found(find.Item.Id, pack.CountOf(find.Item)) <= FoundOf(find.Item) || !Nearest(find))
                    continue;
                find.Done = true;
                if (!find.Quest.secret)
                    Tell(find.Quest, LeftOf(find.Item) > 0 ? $"{find.Quest.name}: {find.Item.DisplayName} found, {LeftOf(find.Item)} left" : $"{find.Quest.name}: {find.Item.DisplayName} found, now extract");
            }
        }

        int FoundOf(ItemDefinition item)
        {
            int n = 0;
            foreach (Find find in finds)
                if (find.Done && find.Item == item)
                    n++;
            return n;
        }

        int LeftOf(ItemDefinition item)
        {
            int n = 0;
            foreach (Find find in finds)
                if (!find.Done && find.Item == item)
                    n++;
            return n;
        }

        // Is no other open spot of the same item closer to the player?
        bool Nearest(Find find)
        {
            if (manager.Player == null)
                return true;
            Vector3 player = manager.Player.transform.position;
            foreach (Find other in finds)
                if (other != find && !other.Done && other.Item == find.Item && (other.At - player).sqrMagnitude < (find.At - player).sqrMagnitude)
                    return false;
            return true;
        }

        // Marks the places and counts the seconds of those the player only has to be in. What is done with the hands waits for
        // its button (JobHere, Finish).
        void UpdateZones()
        {
            if (manager.Player == null)
                return;
            foreach (Zone zone in zones)
            {
                if (zone.Done)
                    continue;
                bool here = IsIn(zone);
                bool ready = here && ReadyFor(zone.Data);
                Mark(zone, here, ready);
                if (zone.Data.ByHand)
                    continue;

                zone.Held = ready ? zone.Held + Time.deltaTime : 0f;
                if (zone.Held >= Mathf.Max(0.3f, zone.Data.hold))
                    Visited(zone);
            }
        }

        // Only near its storey and only of the tracked quests; gone as soon as the player is there.
        void Mark(Zone zone, bool here, bool ready)
        {
            if (zone.Marker == null)
                return;
            if (!marked.Contains(zone.Quest) || ready || !zone.Place.OnFloor(Storeys.Feet(manager.Player.transform)))
                zone.Marker.Hide();
            else if (here)
                zone.Marker.ShowFaint();
            else
                zone.Marker.Show();
        }

        bool IsIn(Zone zone)
        {
            Transform player = manager.Player.transform;
            return Counts(zone.Place, zone.House, player.position, Storeys.Feet(player));
        }

        void Visited(Zone zone)
        {
            zone.Done = true;
            zone.Marker?.Hide();
            report.Visited.Add(new SpotRecord { Place = zone.Place.id, Quest = zone.Quest.id, Objective = zone.Objective, Worn = WornNow(), InWheat = InWheat, Storm = StormRuns, OnTrain = OnTrain, OnSled = OnSled, OnRopeway = OnRopeway, OnBoat = OnBoat, Blasts = BlastsOpened, OnRoof = OnRoof, BellRings = BellRings, Bells = BellsHeard, Time = Now });
            if (!zone.Quest.secret)
                Tell(zone.Quest, $"{zone.Quest.name}: {zone.Place.name} done, now extract");
        }

        // ----- work with the hands -----

        // Something to do where the player stands: what the button shows. Item is null when nothing is put down.
        public readonly struct Job
        {
            internal readonly Zone Zone;
            public readonly ItemDefinition Item;
            // pieces the objective still needs
            public readonly int Left;
            // false: the item is missing
            public readonly bool Ready;

            internal Job(Zone zone, ItemDefinition item, int left, bool ready)
            {
                Zone = zone;
                Item = item;
                Left = left;
                Ready = ready;
            }

            public bool Exists => Zone != null;
            public QuestActions.Verb Verb => QuestActions.Of(Zone.Data);
            // what it is done with or to
            public string Thing => Item != null ? Item.DisplayName : string.IsNullOrEmpty(Zone.Data.thing) ? Zone.Place.name : Zone.Data.thing;
            public Vector3 At => new Vector3(Zone.Place.x, Zone.Place.Height, Zone.Place.z);
            public bool Same(Job other) => Zone == other.Zone && Ready == other.Ready && Left == other.Left;
        }

        // The job the button offers here, Exists is false when there is none. A job without its item is only told for the
        // tracked quests: the others would nag.
        public Job JobHere()
        {
            Job best = default;
            if (!Working)
                return best;
            QuestActions.Offer bestOffer = default;
            Vector3 player = manager.Player.transform.position;
            for (int i = 0; i < zones.Count; i++)
            {
                Zone zone = zones[i];
                if (zone.Done || !zone.Data.ByHand || !IsIn(zone) || !ReadyFor(zone.Data))
                    continue;
                Job job = JobOf(zone);
                bool tracked = marked.Contains(zone.Quest);
                if (!job.Ready && !tracked)
                    continue;
                var offer = new QuestActions.Offer(job.Ready, tracked, Vector2.Distance(new Vector2(player.x, player.z), new Vector2(zone.Place.x, zone.Place.z)), i);
                if (best.Exists && !QuestActions.Before(offer, bestOffer))
                    continue;
                best = job;
                bestOffer = offer;
            }
            return best;
        }

        // Can the job still be done: the raid runs, the player is there and has the item?
        public bool CanDo(Job job) => Working && job.Exists && !job.Zone.Done && IsIn(job.Zone) && ReadyFor(job.Zone.Data) && JobOf(job.Zone).Ready;

        bool Working => !ended && book != null && manager != null && manager.State == RaidState.Running && manager.Player != null && !manager.Player.IsDead;

        Job JobOf(Zone zone)
        {
            if (zone.Data.kind != QuestKinds.Place)
                return new Job(zone, null, 1, true);
            return new Job(zone, zone.Item, LeftAt(zone), zone.Item != null && Carried(zone.Item) > 0);
        }

        int LeftAt(Zone zone) => QuestActions.Left(zone.Data.count, book.Progress(zone.Quest, zone.Objective), zone.Put);

        // in the backpack and in the safe container
        int Carried(ItemDefinition item) =>
            (manager.PlayerInventory != null ? manager.PlayerInventory.Inventory.CountOf(item) : 0) + (manager.Safe != null ? manager.Safe.CountOf(item) : 0);

        // The time is up: now it counts, and only now the items leave the backpack. False if it could not be done any more.
        public bool Finish(Job job)
        {
            if (!CanDo(job))
                return false;
            Zone zone = job.Zone;
            if (zone.Data.kind != QuestKinds.Place)
            {
                Visited(zone);
                return true;
            }

            ItemDefinition item = zone.Item;
            GridInventory pack = manager.PlayerInventory != null ? manager.PlayerInventory.Inventory : null;
            int put = QuestActions.ToPut(zone.Data.count, book.Progress(zone.Quest, zone.Objective), zone.Put, Carried(item));
            int fromPack = pack != null ? Mathf.Min(put, pack.CountOf(item)) : 0;
            if (fromPack > 0)
            {
                pack.Remove(item, fromPack);
                carriedIn.Placed(item.Id, fromPack);
            }
            if (put > fromPack)
                manager.Safe.Remove(item, put - fromPack);

            zone.Put += put;
            int left = LeftAt(zone);
            // with too few pieces the place stays open for the rest
            zone.Done = left <= 0;
            if (zone.Done)
                zone.Marker?.Hide();
            report.Placed.Add(new SpotRecord { Place = zone.Place.id, Quest = zone.Quest.id, Objective = zone.Objective, Count = put, Time = Now });
            NotePlaced(zone.Place);
            Tell(zone.Quest, $"{zone.Quest.name}: {(put > 1 ? put + "x " : "")}{item.DisplayName} done{(left > 0 ? $", {left} left" : "")}");
            return true;
        }

        // The place the player has to stay in and how far the hold is (the HUD shows it), or null.
        public (string text, float progress)? ActiveZone
        {
            get
            {
                foreach (Zone zone in zones)
                    if (!zone.Done && zone.Held > 0f && !zone.Quest.secret)
                    {
                        float hold = Mathf.Max(0.3f, zone.Data.hold);
                        return ($"HOLDING  {zone.Place.name.ToUpperInvariant()}  {Mathf.Max(0f, hold - zone.Held):0}s", Mathf.Clamp01(zone.Held / hold));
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
                    Tell(null, $"{e.Item.DisplayName}: extract within {spoilSeconds[e.Item.Id] / 60f:0.#} minutes");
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

        // A supply took effect, from the quick button or the backpack (PlayerHealer.Consume tells).
        public void NoteUse(ItemDefinition item)
        {
            if (ended || item == null)
                return;
            report.Used[item.Id] = report.UsedOf(item.Id) + 1;
            if (book == null)
                return;
            foreach (QuestDef q in book.TrackedOrRunning())
            {
                List<QuestObjective> list = book.Objectives(q);
                for (int i = 0; i < list.Count; i++)
                    if (list[i].kind == QuestKinds.Use && list[i].item == item.Id && book.Progress(q, i) + report.UsedOf(item.Id) <= list[i].count)
                        Tell(q, $"{q.name}: {item.DisplayName} {book.Progress(q, i) + report.UsedOf(item.Id)}/{list[i].count}");
            }
        }

        // The item ids of the gear on the player right now.
        string[] WornNow()
        {
            var ids = new List<string>();
            if (manager != null && manager.Gear != null)
                foreach (KeyValuePair<EquipSlot, ItemDefinition> pair in manager.Gear.All)
                    if (pair.Value != null)
                        ids.Add(pair.Value.Id);
            return ids.ToArray();
        }

        string[] BuffsNow()
        {
            var ids = new List<string>();
            if (manager != null && manager.Buffs != null)
                foreach (ActiveBuffs.Buff buff in manager.Buffs.Active)
                    if (buff.Item != null && buff.Until > Time.time)
                        ids.Add(buff.Item.Id);
            return ids.ToArray();
        }

        // a zone that asks for gear, tall crop, the dust storm, a train, the sled, the ropeway, a boat, open ways, a roof or the clock waits until it is so
        bool ReadyFor(QuestObjective o)
        {
            if ((o.cond.Contains(QuestKinds.InWheat) && !InWheat) || (o.cond.Contains(QuestKinds.Storm) && !StormRuns) ||
                (o.cond.Contains(QuestKinds.OnTrain) && !OnTrain) || (o.cond.Contains(QuestKinds.OnSled) && !OnSled) ||
                (o.cond.Contains(QuestKinds.OnRopeway) && !OnRopeway) || (o.cond.Contains(QuestKinds.OnBoat) && !OnBoat) || !QuestKinds.BlastsReached(o.cond, BlastsOpened) ||
                (o.cond.Contains(QuestKinds.OnRoof) && !OnRoof) || (o.cond.Contains(QuestKinds.BellRings) && !BellRings) || !QuestKinds.BellsReached(o.cond, BellsHeard))
                return false;
            foreach (string c in o.cond)
                if (c.StartsWith(QuestKinds.Wear, StringComparison.Ordinal))
                {
                    bool on = false;
                    foreach (KeyValuePair<EquipSlot, ItemDefinition> pair in manager.Gear.All)
                        on |= pair.Value != null && pair.Value.Id == QuestKinds.ConditionItem(c);
                    if (!on)
                        return false;
                }
            return true;
        }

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
                Worn = WornNow(),
                Buffs = BuffsNow(),
                InWheat = InWheat,
                Storm = StormRuns,
                RingStands = rank == EnemyRank.Boss && RingStands,
                OnTrain = OnTrain,
                OnSled = OnSled,
                OnRopeway = OnRopeway,
                Blasts = BlastsOpened,
                OnRoof = OnRoof,
                BellRings = BellRings,
                Bells = BellsHeard,
                WallGun = AtWallGun,
                OnBoat = OnBoat,
                Harpoon = ByHarpoon,
                Drowned = ByWater,
                FishNet = ByFishNet,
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
                        Tell(q, $"{q.name}: {now[i]}/{list[i].count}");
                        break;
                    }
            }
        }

        // where the player stands: at the end of the raid that is the exit, and the 4:15 or the gondola if he is on board
        void NoteEnd(RaidReport r)
        {
            if (manager == null || manager.Player == null)
                return;
            Vector3 at = manager.Player.transform.position;
            r.EndX = at.x;
            r.EndZ = at.z;
            r.Left415 = In415;
            r.LeftGondola = InGondola;
            r.Blasts = BlastsOpened;
            r.Bells = BellsHeard;
            r.RodeTram = rodeTram;
            NoteBorder();
            r.Visa = visa;
            r.RodeBelt = rodeBelt;
            r.Alarm = alarm;
            // without an alarm on the map nobody can keep it quiet
            r.NoAlarm = OnCheckpoint && AlarmRaisedNow != null && !alarm;
            r.CrossedLine = crossedLine;
        }

        static void Tell(QuestDef quest, string line)
        {
            NoteGiver = quest?.giver;
            Note?.Invoke(line);
        }

        // The raid so far as if the player extracted now with what is in the backpack (the HUD tracker previews it).
        public RaidReport LiveReport()
        {
            RaidReport live = report.Copy();
            live.Extracted = true;
            live.Seconds = Now;
            live.Worn = WornNow();
            NoteEnd(live);
            if (manager != null && manager.PlayerInventory != null)
                foreach (GridInventory.Entry e in manager.PlayerInventory.Inventory.Entries)
                    if (e.Item != null && e.Item.Category == ItemCategory.Quest)
                        live.Brought[e.Item.Id] = live.BroughtOf(e.Item.Id) + e.Count;
            OnlyFound(live);
            return live;
        }

        // A quest item brought from home and carried out again is no second find.
        void OnlyFound(RaidReport r)
        {
            foreach (string id in new List<string>(r.Brought.Keys))
                r.Brought[id] = carriedIn.Found(id, r.Brought[id]);
        }

        // ----- the end -----

        void OnEnded(RaidResult result)
        {
            if (ended || book == null)
                return;
            ended = true;
            report.Extracted = result.Outcome == RaidState.Extracted;
            report.Seconds = Now;
            report.Worn = WornNow();
            NoteEnd(report);
            GameState state = GameSession.Current;

            var lines = new List<string>();
            var givers = new List<string>();
            if (report.Extracted)
                foreach (ItemStack stack in result.Items)
                {
                    if (stack.Item == null || stack.Item.Category != ItemCategory.Quest)
                        continue;
                    string id = stack.Item.Id;
                    if (pickedUp.TryGetValue(id, out float at) && report.Seconds - at > spoilSeconds[id])
                    {
                        // too late: it went off on the way (masterplan 6.2, Q-QM-02-04)
                        state?.TakeOwned(stack.Item, stack.Count);
                        lines.Add($"{stack.Item.DisplayName} spoiled on the way. Faster next time.");
                        givers.Add("");
                        continue;
                    }
                    report.Brought[id] = report.BroughtOf(id) + stack.Count;
                }

            OnlyFound(report);
            lines.AddRange(book.ApplyRaid(report, givers));
            int ready = book.ReadyCount();
            if (ready > 0)
            {
                // good news first: whoever waits for the player shows his face
                QuestDef done = book.Journal(QuestStatus.Ready).Find(q => !q.secret);
                string more = ready > 1 ? $"  (+{ready - 1} more)" : "";
                lines.Insert(0, done != null ? $"Done: {done.name}. Turn it in{more}" : "A quest is done: turn it in");
                givers.Insert(0, done != null ? done.giver : "");
            }
            LastLines = lines;
            LastGivers = givers;

            foreach (Zone zone in zones)
                zone.Marker?.Hide();
        }
    }
}
