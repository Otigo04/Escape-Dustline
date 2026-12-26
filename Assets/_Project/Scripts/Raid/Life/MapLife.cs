using System.Collections.Generic;
using Dustline.Combat;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // Life on every raid map (LifePlan): things to use, a supply plane, animals and birds overhead. Nobody in it fights.
    // Creates itself in the scenes of the raid maps, not in the tutorial. Nothing here is needed to finish a raid: without
    // LifeContent or without a free place it is left out.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class MapLife : MonoBehaviour
    {
        const float ThingRadius = 1.1f, ThingsApart = 26f, AnimalRadius = 0.5f, AnimalsApart = 14f;
        // per frame, so the start of a raid does not stutter
        const int TriesPerFrame = 12, MostFrames = 40;
        const float DropRadius = 1.3f, DropFrom = 9f, DropTo = 24f;
        const int DropTries = 80;

        RaidMap map;
        LifePlan plan;
        LifeContent content;
        LifePlaces places;
        EventLoot loot;
        BirdFlight birds;
        System.Random random;
        readonly List<UsefulThing> things = new List<UsefulThing>();
        readonly List<LifeSpot> animals = new List<LifeSpot>();
        readonly Queue<string> homeless = new Queue<string>();
        int nextThing, frames;
        float dropAt, planeUntil, nextBirds;
        bool settled;

        public IReadOnlyList<UsefulThing> Things => things;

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
            if (map == null || Cheats.ArenaSession.Active || Coop.CoopSession.InRaid || FindAnyObjectByType<RaidManager>() == null || FindAnyObjectByType<MapLife>() != null)
                return;
            LifeContent content = LifeContent.Load();
            if (content == null)
                return;
            var go = new GameObject("Map Life");
            SceneManager.MoveGameObjectToScene(go, scene);
            var life = go.AddComponent<MapLife>();
            life.map = map;
            life.content = content;
        }

        void Start()
        {
            int seed = RaidVariants.LastSeed;
            random = new System.Random(seed ^ 0x77A1);
            RaidClock clock = RaidEscalation.Current != null ? RaidEscalation.Current.Clock : null;
            plan = LifePlan.Roll(seed, map.Id, clock != null ? clock.Duration : 900f);
            dropAt = plan.DropAt;
            foreach (var (kind, spots) in LifePlan.Animals(map.Id))
                for (int i = 0; i < spots; i++)
                    homeless.Enqueue(kind);
            places = new LifePlaces(map.Id, seed);
            loot = new EventLoot(transform);
            birds = LifePlan.HasBirds(map.Id) ? BirdFlight.Create(content, transform) : null;
            nextBirds = Time.time + 12f + Next() * 25f;
        }

        void OnDestroy() => HazardParts.Release();

        float Next() => (float)random.NextDouble();

        void Update()
        {
            RaidManager manager = RaidManager.Instance;
            if (manager == null || manager.State != RaidState.Running || manager.TutorialRun || manager.Player == null)
                return;
            Health player = manager.Player;
            if (!settled)
                Settle(player.transform.position);
            for (int i = 0; i < things.Count; i++)
                things[i].Tick(Time.deltaTime, player);

            // not into an event of Valeria or the Suburbs: they come one after another
            if (RaidEscalation.Elapsed >= dropAt && (PlaceDirector.Current == null || !PlaceDirector.Current.Busy))
            {
                // no place just now: a little later
                dropAt = Drop(player.transform.position) ? float.PositiveInfinity : RaidEscalation.Elapsed + 10f;
            }
            if (birds != null && Time.time >= nextBirds && !birds.Flying)
            {
                nextBirds = Time.time + Mathf.Lerp(LifePlan.BirdsFrom, LifePlan.BirdsTo, Next());
                birds.Cross(player.transform.position + new Vector3(Next() * 10f - 5f, 0f, Next() * 6f), Next() * 360f);
            }
        }

        // ---------- places ----------

        // One search per frame until everything has its place, or gives up.
        void Settle(Vector3 player)
        {
            if (nextThing < plan.Things.Length)
            {
                bool found = places.Anywhere(player, ThingRadius, ThingsApart, true, TriesPerFrame, out Vector3 at);
                if (found)
                {
                    UsefulThing thing = UsefulThing.Create(content, plan.Things[nextThing], at, Next() * 50f - 25f, transform, Drop);
                    if (thing != null)
                        things.Add(thing);
                }
                if (found || ++frames >= MostFrames)
                {
                    nextThing++;
                    frames = 0;
                }
                return;
            }
            if (homeless.Count > 0)
            {
                bool found = places.Anywhere(player, AnimalRadius, AnimalsApart, true, TriesPerFrame, out Vector3 at);
                if (found)
                    animals.Add(new LifeSpot(homeless.Peek(), at));
                if (found || ++frames >= MostFrames)
                {
                    homeless.Dequeue();
                    frames = 0;
                }
                return;
            }
            settled = true;
            if (animals.Count == 0)
                return;
            var pack = new GameObject("Animals");
            pack.transform.SetParent(transform, false);
            pack.AddComponent<WildLife>().Setup(content, animals);
        }

        // ---------- the plane ----------

        // One at a time. False: none comes, nothing has happened.
        bool Drop(Vector3 near)
        {
            if (!LifePlan.HasSky(map.Id) || Time.time < planeUntil || !places.Around(near, DropFrom, DropTo, near, DropRadius, DropTries, out Vector3 at))
                return false;
            if (SupplyPlane.Create(loot, at, true) == null)
                return false;
            planeUntil = Time.time + SupplyPlane.Lead + SupplyPlane.FallSeconds + 1f;
            RaidEscalation.AnnounceEvent(HarvestEventPlan.Banner(HarvestEvent.SupplyDrop), EventIcons.Of(HarvestEvent.SupplyDrop));
            return true;
        }
    }
}
