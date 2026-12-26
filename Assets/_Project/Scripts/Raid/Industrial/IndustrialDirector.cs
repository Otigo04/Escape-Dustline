using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Loot;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // Runs the two events of a raid in the Industrial Zone (IndustrialEventPlan) and keeps its hazards together. Creates
    // itself in that scene, and with it every hazard, the vault door, the crane and the siren the scene does not have
    // yet, so an event always has its place. Nothing here is needed to finish a raid: what is missing is left out.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class IndustrialDirector : MonoBehaviour
    {
        public const string MapId = "industrial";
        public const float BlackoutSeconds = 60f;
        public const float LeakGrow = 20f, LeakSeconds = 80f, LeakPerSecond = 7f;
        public const int Taps = 3;
        public const float TapEvery = 15f, TapWarn = 2f, TapHot = 8f;
        const float LeakLootRadius = 24f;

        public static readonly Vector3 LeakPoint = new Vector3(-22f, 0f, 38f);
        static readonly int KindCount = System.Enum.GetValues(typeof(IndustrialEvent)).Length;

        static IndustrialDirector current;
        public static IndustrialDirector Current => current;

        // an event begins (true) or ends (false) at a place, for the minimap
        public event System.Action<IndustrialEvent, Vector3, bool> Changed;

        readonly List<HazardZone> zones = new List<HazardZone>();
        readonly List<Renderer> lamps = new List<Renderer>();
        readonly float[] endsAt = new float[KindCount];
        readonly bool[] running = new bool[KindCount];
        ExtractionZone[] exits = new ExtractionZone[0];
        PlannedEvent[] plan = new PlannedEvent[0];
        float[] due = new float[0];
        HazardZone slag, leak;
        FreightTrain train;
        VaultDoor vault;
        MagnetCrane crane;
        SirenSquads siren;
        EventLoot loot;
        float leakStart;
        int tapsLeft;
        float nextTap;
        bool ready;

        public IReadOnlyList<PlannedEvent> Plan => plan;
        public IReadOnlyList<HazardZone> Zones => zones;
        public bool IsRunning(IndustrialEvent kind) => running[(int)kind];

        // ---------- life ----------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Create(SceneManager.GetActiveScene());
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Create(scene);

        static void Create(Scene scene)
        {
            RaidMap map = RaidMaps.ForScene(scene.name);
            if (map == null || map.Id != MapId || Cheats.ArenaSession.Active)
                return;
            if (FindAnyObjectByType<RaidManager>() == null || FindAnyObjectByType<IndustrialDirector>() != null)
                return;
            var go = new GameObject("Industrial Director");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<IndustrialDirector>();
        }

        void Awake() => current = this;

        void OnEnable()
        {
            ForemanBoss.TapRequested += OnTapRequested;
            PowerGrid.Changed += OnPower;
        }

        void OnDisable()
        {
            ForemanBoss.TapRequested -= OnTapRequested;
            PowerGrid.Changed -= OnPower;
        }

        void Start()
        {
            // a fresh raid always has power
            PowerGrid.Set(true);
            HazardZone.ForgetHints();
            RangedEnemy.SightScale = () => PowerGrid.Sight;

            loot = new EventLoot(transform);
            Assemble();
            exits = FindObjectsByType<ExtractionZone>();
            plan = IndustrialEventPlan.Roll(RaidVariants.LastSeed);
            due = new float[plan.Length];
            for (int i = 0; i < plan.Length; i++)
                due[i] = plan[i].At;
            ready = true;
        }

        void OnDestroy()
        {
            if (current != this)
                return;
            current = null;
            PowerGrid.Set(true);
            RangedEnemy.SightScale = () => 1f;
            HazardParts.Release();
        }

        // What the scene brings is used, what it lacks is made from the layout.
        void Assemble()
        {
            zones.AddRange(FindObjectsByType<HazardZone>());
            Transform root = null;
            foreach (IndustrialLayout.Hazard hazard in IndustrialLayout.Hazards)
            {
                if (FindZone(hazard.Id) != null)
                    continue;
                if (root == null)
                    root = new GameObject("Hazards").transform;
                var go = new GameObject("Hazard " + hazard.Id);
                go.transform.SetParent(root, false);
                HazardZone zone = go.AddComponent<HazardZone>();
                zone.Setup(hazard);
                zones.Add(zone);
            }

            slag = FindZone("slag_channel");
            HazardZone track = FindZone("train");
            if (track != null && !track.TryGetComponent(out train))
                train = track.gameObject.AddComponent<FreightTrain>();

            vault = FindAnyObjectByType<VaultDoor>();
            if (vault == null)
                vault = Make<VaultDoor>("Vault Door", VaultDoor.Place);
            crane = FindAnyObjectByType<MagnetCrane>();
            if (crane == null)
                crane = Make<MagnetCrane>("Magnet Crane", MagnetCrane.Place);
            siren = FindAnyObjectByType<SirenSquads>();
            if (siren == null)
                siren = Make<SirenSquads>("Shift Siren", Vector3.zero);

            var found = new List<Transform>();
            HazardParts.AllInScene("Light_", found);
            foreach (Transform lamp in found)
                lamps.AddRange(lamp.GetComponentsInChildren<Renderer>(true));
        }

        static T Make<T>(string objectName, Vector3 at) where T : Component
        {
            var go = new GameObject(objectName);
            go.transform.position = at;
            return go.AddComponent<T>();
        }

        HazardZone FindZone(string id)
        {
            foreach (HazardZone zone in zones)
                if (zone != null && zone.Id == id)
                    return zone;
            return null;
        }

        // ---------- clock ----------

        void Update()
        {
            RaidManager manager = RaidManager.Instance;
            if (!ready || manager == null || manager.State != RaidState.Running || manager.TutorialRun)
                return;

            float now = RaidEscalation.Elapsed;
            for (int i = 0; i < plan.Length; i++)
            {
                if (now < due[i])
                    continue;
                due[i] = HazardMath.StartAt(due[i], now, AtExit() || AnyRunning());
                if (now < due[i])
                    continue;
                due[i] = float.PositiveInfinity;
                Force(plan[i].Kind);
            }

            TickLeak();
            TickTaps();
            for (int i = 0; i < KindCount; i++)
                if (running[i] && Time.time >= endsAt[i])
                    End((IndustrialEvent)i);
        }

        bool AtExit()
        {
            foreach (ExtractionZone exit in exits)
                if (exit != null && exit.PlayerInside)
                    return true;
            return false;
        }

        bool AnyRunning()
        {
            for (int i = 0; i < KindCount; i++)
                if (running[i])
                    return true;
            return false;
        }

        // Starts an event now, planned or not (cheats, tests). Does nothing while the same one is running.
        public void Force(IndustrialEvent kind)
        {
            if (!ready || running[(int)kind])
                return;

            float seconds;
            switch (kind)
            {
                case IndustrialEvent.NightFreight: seconds = StartFreight(); break;
                case IndustrialEvent.ShiftSiren: seconds = StartShift(); break;
                case IndustrialEvent.Blackout: seconds = StartBlackout(); break;
                case IndustrialEvent.ToxicLeak: seconds = StartLeak(); break;
                case IndustrialEvent.MagnetDrop: seconds = StartDrop(); break;
                default: seconds = StartTaps(); break;
            }
            // its place is missing: the raid goes on without it, and nobody is told about nothing
            if (seconds <= 0f)
                return;

            running[(int)kind] = true;
            endsAt[(int)kind] = Time.time + seconds;
            RaidEscalation.AnnounceEvent(IndustrialEventPlan.Banner(kind), EventIcons.Of(kind));
            Changed?.Invoke(kind, PlaceOf(kind), true);
        }

        void End(IndustrialEvent kind)
        {
            running[(int)kind] = false;
            if (kind == IndustrialEvent.Blackout)
                PowerGrid.Set(true);
            else if (kind == IndustrialEvent.ToxicLeak && leak != null)
            {
                zones.Remove(leak);
                Destroy(leak.gameObject);
                leak = null;
            }
            Changed?.Invoke(kind, PlaceOf(kind), false);
        }

        public static Vector3 PlaceOf(IndustrialEvent kind)
        {
            foreach (IndustrialLayout.EventSpot spot in IndustrialLayout.EventSpots)
                if (spot.Kind == kind)
                    return IndustrialLayout.World(spot.At, 0);
            return Vector3.zero;
        }

        // ---------- the six events ----------

        float StartFreight()
        {
            if (train == null || !train.Run())
                return 0f;
            train.Arrived -= OnTrainArrived;
            train.Arrived += OnTrainArrived;
            foreach (LootContainer old in freight)
                if (old != null)
                    Destroy(old.gameObject);
            freight.Clear();
            for (int i = 0; i < 2; i++)
            {
                LootContainer crate = loot.Make(EventLoot.Crate, train.CratePoint(i), Quaternion.Euler(0f, 270f, 0f), train.Wagon(i));
                if (crate != null)
                    freight.Add(crate);
            }
            return 2f * (FreightTrain.HornSeconds + FreightTrain.RunSeconds) + FreightTrain.StandSeconds + 0.5f;
        }

        // the crates of the last visit, taken away before the next one
        readonly List<LootContainer> freight = new List<LootContainer>();

        void OnTrainArrived()
        {
            EventSquads.Spawn("Squad (Freight Guard)", new[] { EnemyRoster.Riveter, EnemyRoster.Loader }, new Vector3(95f, 0f, FreightTrain.WagonA), 0.6f, SquadRoutine.Guard, null);
            EventSquads.Spawn("Squad (Freight Guard)", new[] { EnemyRoster.Riveter, EnemyRoster.Loader }, new Vector3(95f, 0f, FreightTrain.WagonB + 4f), 0.6f, SquadRoutine.Guard, null);
        }

        float StartShift()
        {
            if (siren.Running)
                return 0f;
            siren.Run(() => loot.Make(EventLoot.Weapons, SirenSquads.CasePoint, Quaternion.identity, null));
            return SirenSquads.SirenSeconds + 60f;
        }

        float StartBlackout()
        {
            PowerGrid.Set(false);
            Audio.Sfx.PlayFlat("power_down");
            return BlackoutSeconds;
        }

        void OnPower(bool on)
        {
            foreach (Renderer lamp in lamps)
                if (lamp != null)
                    lamp.forceRenderingOff = !on;
            if (on && ready)
                Audio.Sfx.PlayFlat("power_up");
        }

        float StartLeak()
        {
            if (leak != null)
                return 0f;
            leakStart = Time.time;
            var go = new GameObject("Hazard toxic_leak");
            leak = go.AddComponent<HazardZone>();
            float radius = HazardMath.LeakRadius(0f);
            leak.Setup(new IndustrialLayout.Hazard
            {
                Id = "toxic_leak", Kind = IndustrialLayout.HazardKind.Gas, Radius = radius,
                Area = new Rect(LeakPoint.x - radius, LeakPoint.z - radius, radius * 2f, radius * 2f)
            });
            leak.Override(LeakPerSecond);
            zones.Add(leak);
            Audio.Sfx.Play("gas_leak", LeakPoint);
            // the player may stand right there: then they come from around the corner
            var post = new Vector3(-22f, 0f, 56f);
            Vector3 from = EventSquads.OutOfSight(post);
            bool walk = from != post;
            EventSquads.Spawn("Squad (Gas Leak)", new[] { EnemyRoster.Gasser, EnemyRoster.Gasser }, from, 0.6f, walk ? SquadRoutine.Patrol : SquadRoutine.Guard, walk ? new[] { post } : null);
            loot.Raise(LeakPoint, LeakLootRadius, 3);
            return LeakSeconds;
        }

        void TickLeak()
        {
            if (leak == null)
                return;
            float radius = HazardMath.LeakRadius(Time.time - leakStart);
            // in steps, so the edge is not laid anew every frame
            if (radius - leak.Radius > 0.1f || radius >= 12f && leak.Radius < 12f)
                leak.Resize(radius);
        }

        float StartDrop()
        {
            if (crane == null || crane.Busy)
                return 0f;
            LootContainer crate = loot.Make(EventLoot.Crate, MagnetCrane.Place + Vector3.up * 5f, Quaternion.identity, null);
            if (!crane.Drop(crate != null ? crate.transform : null, MagnetCrane.DropPoint, () => { }))
                return 0f;
            return MagnetCrane.SwingSeconds + 3f;
        }

        float StartTaps()
        {
            if (slag == null)
                return 0f;
            tapsLeft = Taps;
            nextTap = Time.time;
            return (Taps - 1) * TapEvery + TapWarn + TapHot;
        }

        void TickTaps()
        {
            if (tapsLeft <= 0 || Time.time < nextTap)
                return;
            tapsLeft--;
            nextTap = Time.time + TapEvery;
            slag.Trigger(TapWarn, TapHot);
            ClearFoundry();
        }

        // the Foreman's own tapping, part of his fight
        void OnTapRequested()
        {
            if (slag != null)
                slag.Trigger(TapWarn, TapHot);
        }

        // Everybody in the foundry who is not fighting goes to the south side, and the way to the tower is free.
        static void ClearFoundry()
        {
            var bodies = Health.Active;
            int place = 0;
            for (int i = 0; i < bodies.Count; i++)
            {
                Health body = bodies[i];
                if (body == null || body.IsDead || body.Team != Team.Enemy || !body.TryGetComponent(out RangedEnemy enemy))
                    continue;
                Vector3 p = body.transform.position;
                if (p.x < 22f || p.x > 82f || p.z < 70f || p.z > 104f || !World.Storeys.Same(1.1f, p.y))
                    continue;
                if (enemy.Mind == null || enemy.Mind.State == MindState.Engaged || (enemy.Definition != null && enemy.Definition.Rank == EnemyRank.Boss))
                    continue;
                float x = p.x < 51f ? 30f : 70f;
                enemy.Mind.Alarm(new Vector3(x + place % 4 * 1.6f, 0f, 73f + place / 4 * 1.4f));
                place++;
            }
        }
    }

    // The crates an event brings. Copies of the map's own supply crate and weapon case, taken at the start of the raid
    // while they are closed, with a better loot table on top.
    public sealed class EventLoot
    {
        public const string Crate = "supply_crate", Weapons = "weapon_case";
        const int BonusMin = 1, BonusMax = 2;

        // What lies on top in the crates of an event. The best table holds nothing below epic: on the maps that have (almost)
        // no epics it would all turn into scrap, so there it is the table with the rare things.
        public static LootBonus BonusFor(Economy.LootLevel level)
        {
            EnemyContent content = EnemyContent.Load();
            if (content == null)
                return default;
            bool early = level != null && level.Chance(Rarity.Epic) < 0.2f;
            return new LootBonus(content.LootFor(early ? EnemyTier.Veteran : EnemyTier.Champion), BonusMin, BonusMax);
        }

        readonly Transform store;
        readonly LootBonus best;
        readonly Dictionary<string, LootContainer> templates = new Dictionary<string, LootContainer>();

        public EventLoot(Transform owner)
        {
            // switched off, so the copies in it never wake up
            var go = new GameObject("Event Loot");
            go.SetActive(false);
            go.transform.SetParent(owner, false);
            store = go.transform;
            best = BonusFor(Economy.LootLevels.Current);

            foreach (LootContainer container in LootContainer.Active)
            {
                if (container.IsCorpse || container.IsOpened || container.Definition == null)
                    continue;
                string id = container.Definition.Id;
                if ((id == Crate || id == Weapons) && !templates.ContainsKey(id))
                    templates[id] = Object.Instantiate(container, store);
            }
        }

        // Null when the map has no container to copy.
        public LootContainer Make(string id, Vector3 at, Quaternion rotation, Transform parent)
        {
            if (!templates.TryGetValue(id, out LootContainer template) && !templates.TryGetValue(id == Crate ? Weapons : Crate, out template))
                return null;
            LootContainer made = Object.Instantiate(template, at, rotation);
            made.name = "Event " + id;
            made.FromEvent = true;
            if (parent != null)
                made.transform.SetParent(parent, true);
            if (best.Active)
                made.SetBonus(best.Table, best.Min, best.Max);
            foreach (Renderer renderer in made.GetComponentsInChildren<Renderer>(true))
                renderer.renderingLayerMask |= NightFill.FillLayer;
            return made;
        }

        // A crate from the sky: worth the noise and the fight for it, so always as many of the good things as
        // the best of the other event crates.
        const int DropBonus = 2;

        public void FillDrop(LootContainer box)
        {
            if (best.Active)
                box.SetBonus(best.Table, DropBonus, DropBonus);
        }

        // The closed containers nearest to a place get the best table. Returns how many.
        public int Raise(Vector3 around, float within, int count)
        {
            if (!best.Active)
                return 0;
            var near = new List<LootContainer>();
            foreach (LootContainer container in LootContainer.Active)
                if (!container.IsOpened && !container.IsCorpse && Flat(container, around) <= within)
                    near.Add(container);
            near.Sort((a, b) => Flat(a, around).CompareTo(Flat(b, around)));
            int raised = Mathf.Min(count, near.Count);
            for (int i = 0; i < raised; i++)
            {
                near[i].SetBonus(best.Table, best.Min, best.Max);
                near[i].FromEvent = true;
            }
            return raised;
        }

        static float Flat(LootContainer container, Vector3 to)
        {
            Vector3 d = container.transform.position - to;
            return new Vector2(d.x, d.z).magnitude;
        }
    }
}
