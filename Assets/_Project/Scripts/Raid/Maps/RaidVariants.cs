using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Rolls the map's variants at raid start (RaidVariety) and removes the camps, roadblocks, stashes and squads that
    // are not in this raid. Runs before every other Awake of the scene, so the containers never register, the squads
    // never get a night member (NightRaid) or a tier (SquadTiers), and RaidManager never counts their enemies.
    [DefaultExecutionOrder(-1000)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class RaidVariants : MonoBehaviour
    {
        [System.Serializable]
        struct Entry
        {
            public string id;
            public float chance;
            public string group;
        }

        [SerializeField] Entry[] variants = new Entry[0];

        // set by cheats or a test to get the same raid again; null rolls a new one
        public static int? ForcedSeed;
        public static int LastSeed { get; private set; }
        public static IReadOnlyCollection<string> Active { get; private set; } = new string[0];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            ForcedSeed = null;
            LastSeed = 0;
            Active = new string[0];
        }

        public IReadOnlyList<MapVariant> Variants
        {
            get
            {
                var list = new List<MapVariant>();
                foreach (Entry e in variants)
                    list.Add(new MapVariant(e.id, e.chance, string.IsNullOrEmpty(e.group) ? null : e.group));
                return list;
            }
        }

        // the builder writes the map's variants in
        public void Setup(IEnumerable<MapVariant> list)
        {
            var entries = new List<Entry>();
            foreach (MapVariant v in list)
                entries.Add(new Entry { id = v.Id, chance = v.Chance, group = v.Group ?? "" });
            variants = entries.ToArray();
        }

        void Awake()
        {
            LastSeed = ForcedSeed ?? RaidDice.Seed(gameObject.scene);
            HashSet<string> active = RaidVariety.Roll(Variants, LastSeed);
            Active = active;
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
                foreach (RaidVariantMark mark in root.GetComponentsInChildren<RaidVariantMark>(true))
                    if (mark != null && !active.Contains(mark.Variant))
                        DestroyImmediate(mark.gameObject);
            RaidMap map = RaidMaps.ForScene(gameObject.scene.name);
            // before the squads are thinned out, so the number of enemies fits with and without a boss
            IReadOnlyList<Enemies.BossKind> bosses = map != null && !Cheats.ArenaSession.Active
                ? BossPresence.Apply(gameObject.scene.GetRootGameObjects(), LastSeed) : Enemies.BossGuards.On(map?.Id);
            bool easy = BeginnerValeria.ActiveIn(gameObject.scene.name);
            if (easy)
                BeginnerValeria.Thin(gameObject.scene.GetRootGameObjects(), LastSeed);
            RaidSpawns.Apply(gameObject.scene.name, gameObject.scene.GetRootGameObjects(), LastSeed, ForcedSeed.HasValue);
            if (!easy && !EnemyRange.AppliesTo(map))
                return;
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            {
                var player = root.GetComponentInChildren<Player.PlayerController>(true);
                if (player == null)
                    continue;
                if (easy)
                    BeginnerValeria.Space(gameObject.scene.GetRootGameObjects(), player.transform.position, Coop.CoopSession.LevelOf(Save.GameSession.Current), LastSeed);
                else
                    EnemyRange.Apply(gameObject.scene.GetRootGameObjects(), map, player.transform.position, NightRaid.Active, LastSeed, Enemies.BossGuards.Extra(map, bosses));
                break;
            }
        }
    }
}
