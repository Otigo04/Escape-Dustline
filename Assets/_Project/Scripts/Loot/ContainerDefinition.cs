using UnityEngine;

namespace Dustline.Loot
{
    // One kind of lootable container (crate, suitcase, weapon case ...): what it is called, what is inside it, how long it takes.
    [CreateAssetMenu(menuName = "Dustline/Container", fileName = "Container")]
    public class ContainerDefinition : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] string displayName = "Container";
        [SerializeField, TextArea] string description = "";
        [SerializeField] LootTable table;
        // Entries that are rolled on their own, the weight is the chance (0 to 1). For the weapon and ammo of a body.
        [SerializeField] LootEntry[] guaranteed = new LootEntry[0];
        [SerializeField, Min(0)] int minItems = 2;
        [SerializeField, Min(1)] int maxItems = 5;
        // Extra stacks from a second table, e.g. a boss' guaranteed rare drop.
        [SerializeField] LootTable bonusTable;
        [SerializeField, Min(0)] int bonusMin;
        [SerializeField, Min(0)] int bonusMax;
        // Boss bodies: the trophy (sure on the first win, then sometimes, see Economy.BossTrophies). Empty for everything else.
        [SerializeField] ItemDefinition trophy;
        // Seconds the search animation takes at Searching level 1.
        [SerializeField, Min(0.2f)] float searchSeconds = 2f;
        // Seconds each item needs to show up at Searching level 1.
        [SerializeField, Min(0.1f)] float revealSeconds = 1f;

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => displayName;
        public string Description => description;
        public LootTable Table => table;
        public LootEntry[] Guaranteed => guaranteed;
        public int MinItems => Mathf.Max(0, minItems);
        public int MaxItems => Mathf.Max(MinItems, maxItems);
        public LootBonus Bonus => new LootBonus(bonusTable, bonusMin, bonusMax);
        public ItemDefinition Trophy => trophy;
        public float SearchSeconds => Mathf.Max(0.2f, searchSeconds);
        public float RevealSeconds => Mathf.Max(0.1f, revealSeconds);

        // However good skill, tree and gear are: searching stays a risk.
        public const float ShortestSearch = 1.2f, ShortestReveal = 0.5f;

        // With the multiplier of the player (GameState.SearchTimeMultiplier).
        public float SearchTime(float multiplier) => Mathf.Max(Mathf.Min(ShortestSearch, SearchSeconds), SearchSeconds * multiplier);
        public float RevealTime(float multiplier) => Mathf.Max(Mathf.Min(ShortestReveal, RevealSeconds), RevealSeconds * multiplier);

        public static ContainerDefinition CreateRuntime(string displayName, LootTable table, int minItems, int maxItems, float searchSeconds = 2f, float revealSeconds = 1f)
        {
            var def = CreateInstance<ContainerDefinition>();
            def.name = displayName;
            def.displayName = displayName;
            def.table = table;
            def.minItems = Mathf.Max(1, minItems);
            def.maxItems = Mathf.Max(def.minItems, maxItems);
            def.searchSeconds = searchSeconds;
            def.revealSeconds = revealSeconds;
            return def;
        }
    }
}
