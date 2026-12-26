using System.Collections.Generic;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Loot
{
    // A container standing in the level. The player walks up, searches it (animation, a few seconds), the lid opens and the
    // items show up one by one (see ContainerLoot). Opened containers stay open for the rest of the raid.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class LootContainer : MonoBehaviour
    {
        static readonly List<LootContainer> active = new List<LootContainer>();

        [SerializeField] ContainerDefinition definition;
        // Extra stacks on top of the container's own table, set per place in a map (better loot deeper in).
        [SerializeField] LootTable bonusTable;
        [SerializeField, Min(0)] int bonusMin;
        [SerializeField, Min(0)] int bonusMax;
        // The hinge of the lid: a child named "Lid" if left empty. It turns by openRotation when the container opens.
        [SerializeField] Transform lid;
        [SerializeField] Vector3 openRotation = new Vector3(-105f, 0f, 0f);

        ContainerLoot loot;
        bool isCorpse;
        bool opened;
        float lidOpen;
        Quaternion lidClosedRotation;
        float nextSparkle;

        public static IReadOnlyList<LootContainer> Active => active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => active.Clear();

        public ContainerDefinition Definition => definition;

        // The bonus of this place, else the one of the container type (a boss body).
        public LootBonus Bonus => bonusTable != null ? new LootBonus(bonusTable, bonusMin, bonusMax)
            : definition != null ? definition.Bonus : default;
        public bool IsOpened => opened;
        public ContainerLoot Loot => loot;
        public bool IsCorpse => isCorpse;

        // Turns a fallen enemy into a searchable body.
        public void SetupCorpse(ContainerDefinition corpse)
        {
            definition = corpse;
            isCorpse = true;
        }

        // An extra roll on a table for this one container (a veteran or champion body). Call before it is opened.
        public void SetBonus(LootTable table, int min, int max)
        {
            bonusTable = table;
            bonusMin = Mathf.Max(0, min);
            bonusMax = Mathf.Max(bonusMin, max);
        }

        // Fixed contents instead of a roll (tutorial). Call before the container is opened.
        public void Preset(IEnumerable<ItemStack> stacks) => preset = new List<ItemStack>(stacks);

        List<ItemStack> preset;

        // Items that lie inside on top of the roll (quest items, Dustline.Quests). Call before the container is opened.
        public void AddExtra(ItemStack stack)
        {
            if (stack.IsEmpty || opened)
                return;
            extras ??= new List<ItemStack>();
            extras.Add(stack);
        }

        List<ItemStack> extras;

        // It stands in a locked room (Raid.KeyDirector): better filled than the same crate outside.
        public bool BehindLock { get; set; }

        // An event brought it, or somebody called it (Raid.EventLoot).
        public bool FromEvent { get; set; }

        // The body of somebody who was at home in a house (RangedEnemy.AtHome).
        public bool AtHome { get; set; }

        // Still worth walking to: closed, or open with something left in it.
        public bool HasLootLeft => !opened || leftByFriend || (loot != null && !loot.IsEmpty);

        // Co-op: a friend has opened it, and something is still in it.
        bool leftByFriend;

        public void ShowOpened(bool empty)
        {
            leftByFriend = !empty;
            if (empty)
                loot = new ContainerLoot();
            if (opened)
                return;
            opened = true;
            CombatFx.ContainerOpened(transform.position + Vector3.up * 0.4f);
        }

        // Co-op: what is in it, from the device that knows.
        public void Fill(List<ItemStack> stacks)
        {
            leftByFriend = false;
            if (!opened)
                CombatFx.ContainerOpened(transform.position + Vector3.up * 0.4f);
            opened = true;
            // quest items of this player are nobody else's
            if (extras != null)
            {
                stacks.InsertRange(0, extras);
                extras = null;
            }
            int rows = ContainerLoot.Rows;
            ContainerLoot made;
            do
                made = ContainerLoot.FromStacks(stacks, ContainerLoot.Columns, rows++);
            while (made.Items.Count < stacks.Count && rows < 60);
            loot = made;
        }

        // The ground it stands on; a body's position is its middle, not its feet.
        public float GroundHeight => isCorpse ? Storeys.Feet(transform) : transform.position.y;

        // Distance on the ground from a point to the nearest edge of the container (the player cannot stand inside it).
        // From another storey it is out of reach. The point is the middle of the player.
        public float DistanceFrom(Vector3 point)
        {
            if (!Storeys.Same(GroundHeight, Storeys.FeetOf(point)))
                return float.PositiveInfinity;

            // a body has no collider any more, its centre counts
            Collider c = isCorpse ? null : GetComponentInChildren<Collider>();
            Vector3 nearest = c != null ? c.ClosestPoint(new Vector3(point.x, c.bounds.center.y, point.z)) : transform.position;
            nearest.y = point.y;
            return Vector3.Distance(nearest, point);
        }

        ReachLine.Memory reach;

        // No wall between the player's middle and the container (ReachLine). The distance is up to the caller.
        public bool ReachableFrom(Vector3 player) =>
            reach.Reaches(player, transform, isCorpse ? null : GetComponentInChildren<Collider>(), GroundHeight);

        void Awake()
        {
            if (lid == null)
                lid = transform.Find("Lid") ?? FindDeep(transform, "Lid");
            if (lid != null)
                lidClosedRotation = lid.localRotation;
            nextSparkle = Time.time + Random.Range(0f, 3f);
        }

        void OnEnable() => active.Add(this);

        void OnDisable() => active.Remove(this);

        static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name)
                    return t;
            return null;
        }

        // Rolls the contents and opens the lid. Does nothing a second time.
        // extraItemChance (skill tree, Lucky find): the chance that one more item than the roll says is inside.
        public void Open(System.Random random = null, float extraItemChance = 0f)
        {
            if (opened)
                return;

            opened = true;
            random = random ?? Raid.RaidDice.Of(gameObject.scene, "loot");
            int extra = ExtraItems(random, extraItemChance);
            if (definition != null)
                extra += Raid.NightRaid.ExtraItems(definition.MinItems, definition.MaxItems, Raid.NightRaid.Active, random)
                    + Raid.Contract.ExtraItems(definition.MinItems, definition.MaxItems, Raid.Contract.Heat, random);
            loot = preset != null
                ? ContainerLoot.FromStacks(preset)
                : definition != null
                ? ContainerLoot.Roll(definition.Table, definition.MinItems + extra, definition.MaxItems + extra, random, GuaranteedWithTrophy(random), Bonus,
                    level: Economy.LootLevels.Current, source: Source, wishes: Economy.LootWishes.Current(),
                    odds: Economy.LootControl.OddsFor(definition, Source, FromEvent))
                : new ContainerLoot();
            if (extras != null)
            {
                // the extras first, so a big quest item always finds its place
                var all = new List<ItemStack>(extras);
                foreach (GridInventory.Entry e in loot.Items)
                    all.Add(e.Stack);
                loot = ContainerLoot.FromStacks(all);
                extras = null;
            }
            CombatFx.ContainerOpened(transform.position + Vector3.up * 0.4f);
        }

        // Only boss bodies have a trophy.
        Economy.LootSource Source => definition.Trophy != null ? Economy.LootSource.Boss : isCorpse ? AtHome ? Economy.LootSource.Home : Economy.LootSource.Body
            : BehindLock ? Economy.LootSource.Locked : Economy.LootSource.Crate;

        // One extra item with the given chance (capped at 50 %). Draws no random number without a chance, so seeds stay the same.
        public static int ExtraItems(System.Random random, float chance) =>
            chance > 0f && random.NextDouble() < Mathf.Min(chance, 0.5f) ? 1 : 0;

        // A boss body adds its trophy to the guaranteed loot: always on the first win, then by chance (Economy.BossTrophies).
        IReadOnlyList<LootEntry> GuaranteedWithTrophy(System.Random random)
        {
            ItemDefinition trophy = definition.Trophy;
            if (trophy == null)
                return definition.Guaranteed;

            Save.GameState state = Save.GameSession.Current;
            if (!Economy.BossTrophies.Roll(trophy, state?.TrophiesDropped, random, out LootEntry entry,
                    Raid.WantedBoss.IsHuntedTrophy(trophy.Id) ? Raid.WantedBoss.TrophyChance : Economy.BossTrophies.RepeatChance))
                return definition.Guaranteed;

            state?.MarkTrophyDropped(trophy.Id);
            var list = new List<LootEntry>(definition.Guaranteed) { entry };
            return list;
        }

        void Update()
        {
            if (lid != null)
            {
                float target = opened ? 1f : 0f;
                lidOpen = Mathf.MoveTowards(lidOpen, target, Time.deltaTime * 4f);
                float eased = lidOpen * lidOpen * (3f - 2f * lidOpen);
                lid.localRotation = lidClosedRotation * Quaternion.Euler(openRotation * eased);
            }

            // unopened containers twinkle now and then, so they are easy to spot in the grass
            if (!opened && Time.time >= nextSparkle)
            {
                nextSparkle = Time.time + Random.Range(2.2f, 4.2f);
                CombatFx.Sparkle(transform.position + Vector3.up * 0.5f);
            }
        }
    }
}
