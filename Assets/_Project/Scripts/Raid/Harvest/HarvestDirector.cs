using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Quests;
using UnityEngine;
using UnityEngine.SceneManagement;
using WarnMark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // Runs the events of a raid on Harvest Fields (HarvestEventPlan): the dust storm in every raid and two more. Creates
    // itself in that scene. Nothing here is needed to finish a raid: what is missing is left out.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class HarvestDirector : MonoBehaviour
    {
        public const float FireWarnSeconds = 6f;
        public const int FireHeat = 110;
        // longer than any field burns: it ends when the last stalk is out (Over)
        const float FireLongest = 180f;
        const float PlayerRoom = 14f;

        static readonly int KindCount = System.Enum.GetValues(typeof(HarvestEvent)).Length;
        static HarvestDirector current;
        public static HarvestDirector Current => current;

        // an event begins (true) or ends (false) at a place, for the minimap
        public event System.Action<HarvestEvent, Vector3, bool> Changed;

        readonly float[] endsAt = new float[KindCount];
        readonly bool[] running = new bool[KindCount];
        readonly Vector3[] places = new Vector3[KindCount];
        ExtractionZone[] exits = new ExtractionZone[0];
        PlannedHarvestEvent[] plan = new PlannedHarvestEvent[0];
        float[] due = new float[0];
        System.Random random;
        EventLoot loot;
        DustStorm storm;
        PivotSprinkler pivot;
        CombineRun combine;
        WarnMark fireMark;
        ParticleSystem fireSmoke;
        float fireAt = float.PositiveInfinity;
        bool ready;

        public IReadOnlyList<PlannedHarvestEvent> Plan => plan;
        public bool IsRunning(HarvestEvent kind) => running[(int)kind];
        // Where it happens, or happened last. The storm is everywhere, the combine drives.
        public Vector3 PlaceOf(HarvestEvent kind) => kind == HarvestEvent.CombineRun && combine != null ? combine.transform.position : places[(int)kind];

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
            if (map == null || map.Id != HarvestLayout.MapId || Cheats.ArenaSession.Active)
                return;
            if (FindAnyObjectByType<RaidManager>() == null || FindAnyObjectByType<HarvestDirector>() != null)
                return;
            var go = new GameObject("Harvest Director");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<HarvestDirector>();
        }

        // Static, so the question may still be asked when the director is gone.
        static bool StormOverMap() => current != null && current.storm != null && current.storm.OverMap;

        static float StormSight() => current != null && current.storm != null ? StormMath.SightAt(current.storm.Dust) : 1f;

        void Awake()
        {
            current = this;
            QuestRaidDirector.StormNow = StormOverMap;
            storm = gameObject.AddComponent<DustStorm>();
            storm.enabled = false;
            pivot = gameObject.AddComponent<PivotSprinkler>();
        }

        void Start()
        {
            RangedEnemy.SightScale = StormSight;
            loot = new EventLoot(transform);
            exits = FindObjectsByType<ExtractionZone>();
            places[(int)HarvestEvent.NightShift] = HarvestLayout.PivotCenter;

            random = new System.Random(RaidVariants.LastSeed);
            RaidClock clock = RaidEscalation.Current != null ? RaidEscalation.Current.Clock : null;
            plan = HarvestEventPlan.Roll(RaidVariants.LastSeed, clock != null ? clock.Duration : 960f);
            due = new float[plan.Length];
            for (int i = 0; i < plan.Length; i++)
                due[i] = plan[i].At;
            ready = true;
        }

        void OnDestroy()
        {
            fireMark?.Destroy();
            if (current != this)
                return;
            current = null;
            RangedEnemy.SightScale = () => 1f;
            HazardParts.Release();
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
                // the storm is everywhere, it does not wait for a player at an exit
                due[i] = HazardMath.StartAt(due[i], now, AnyRunning() || plan[i].Kind != HarvestEvent.DustStorm && AtExit());
                if (now < due[i])
                    continue;
                due[i] = float.PositiveInfinity;
                Force(plan[i].Kind);
            }

            TickFire();
            for (int i = 0; i < KindCount; i++)
                if (running[i] && (Time.time >= endsAt[i] || Over((HarvestEvent)i)))
                    End((HarvestEvent)i);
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
        public void Force(HarvestEvent kind)
        {
            if (!ready || running[(int)kind])
                return;

            float seconds;
            switch (kind)
            {
                case HarvestEvent.DustStorm: seconds = storm.Begin(); break;
                case HarvestEvent.CombineRun: seconds = StartCombine(); break;
                case HarvestEvent.FieldFire: seconds = StartFire(); break;
                case HarvestEvent.SupplyDrop: seconds = StartDrop(); break;
                default: seconds = pivot.Run(); break;
            }
            // its place is missing: the raid goes on without it, and nobody is told about nothing
            if (seconds <= 0f)
                return;

            running[(int)kind] = true;
            endsAt[(int)kind] = Time.time + seconds;
            RaidEscalation.AnnounceEvent(HarvestEventPlan.Banner(kind), EventIcons.Of(kind));
            Changed?.Invoke(kind, places[(int)kind], true);
        }

        // Done before its time.
        bool Over(HarvestEvent kind)
        {
            switch (kind)
            {
                case HarvestEvent.DustStorm: return !storm.Running;
                case HarvestEvent.CombineRun: return combine == null || !combine.Driving;
                case HarvestEvent.FieldFire: return float.IsPositiveInfinity(fireAt) && (Wheat.Grid == null || Wheat.Grid.Burning.Count == 0);
                default: return false;
            }
        }

        void End(HarvestEvent kind)
        {
            running[(int)kind] = false;
            if (kind == HarvestEvent.DustStorm)
                storm.End();
            Changed?.Invoke(kind, places[(int)kind], false);
        }

        static Vector3 PlayerPlace()
        {
            RaidManager manager = RaidManager.Instance;
            return manager != null && manager.Player != null ? manager.Player.transform.position : HarvestLayout.PlayerStart;
        }

        // ---------- the events ----------

        float StartCombine()
        {
            // the one of the last time makes room
            if (combine != null)
                Destroy(combine.gameObject);
            combine = CombineRun.Create(loot, PlayerPlace(), random.Next());
            places[(int)HarvestEvent.CombineRun] = combine.Middle;
            return CombineRun.Seconds;
        }

        // A place in the crop with some of it around, not right beside the player. The Reaper's ring is his own.
        bool PickField(float cover, float radius, out Vector3 at)
        {
            Vector3 player = PlayerPlace();
            for (int i = 0; i < 60; i++)
            {
                HarvestLayout.Field field = HarvestLayout.Fields[random.Next(HarvestLayout.Fields.Length)];
                at = new Vector3(Mathf.Lerp(field.Area.xMin, field.Area.xMax, (float)random.NextDouble()), 0f, Mathf.Lerp(field.Area.yMin, field.Area.yMax, (float)random.NextDouble()));
                if (field.Id == CropGrid.RingId || (at - player).sqrMagnitude < PlayerRoom * PlayerRoom || Wheat.Cover(at, radius) < cover)
                    continue;
                return true;
            }
            at = default;
            return false;
        }

        float StartFire()
        {
            // enough has burned in this raid already: no warning for a fire that cannot come
            if (Wheat.Grid == null || Wheat.Grid.Burnt >= Wheat.Grid.BurnMost * 0.9f || !PickField(0.8f, 4f, out Vector3 at))
                return 0f;
            places[(int)HarvestEvent.FieldFire] = at;
            fireAt = Time.time + FireWarnSeconds;
            fireMark ??= WarnMark.Disc(AbilityFx.Heat);
            FxAssets fx = FxAssets.Load();
            if (fx != null && fireSmoke == null)
                fireSmoke = AmbientParticles.Create(transform, "Smolder", at, 9f, 3.2f, 2.2f, 1.4f, new Color(0.2f, 0.17f, 0.14f, 0.55f), new Vector3(1.5f, 0.2f, 1.5f), fx.smoke, Wheat.WindDirection);
            if (fireSmoke != null)
            {
                fireSmoke.transform.position = at + Vector3.up;
                Smolder(true);
            }
            Audio.Sfx.Play("field_fire", at);
            return FireLongest;
        }

        void Smolder(bool on)
        {
            if (fireSmoke == null)
                return;
            ParticleSystem.EmissionModule emission = fireSmoke.emission;
            emission.enabled = on;
        }

        void TickFire()
        {
            if (float.IsPositiveInfinity(fireAt))
                return;
            Vector3 at = places[(int)HarvestEvent.FieldFire];
            float left = fireAt - Time.time;
            // over the crop, which would hide it
            fireMark.ShowDisc(at + Vector3.up * Wheat.TopAt(at), 2.5f, 1f - Mathf.Clamp01(left / FireWarnSeconds));
            if (left > 0f)
                return;
            fireAt = float.PositiveInfinity;
            fireMark.Hide();
            Smolder(false);
            Wheat.Ignite(at, 2.5f, FireHeat);
            CombatFx.FireBurst(at, 2.5f);
        }

        float StartDrop()
        {
            if (!PickField(0.7f, SupplyPlane.FlatRadius, out Vector3 at) || SupplyPlane.Create(loot, at) == null)
                return 0f;
            places[(int)HarvestEvent.SupplyDrop] = at;
            return SupplyPlane.Seconds;
        }
    }
}
