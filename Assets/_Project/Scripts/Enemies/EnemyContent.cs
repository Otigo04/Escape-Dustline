using Dustline.Loot;
using UnityEngine;

namespace Dustline.Enemies
{
    // Runtime access to the enemy content: every enemy prefab by name (for spawners and reinforcements, EnemyRoster.Pick)
    // and the extra loot of veteran and champion bodies (existing tier tables Loot_Tier2 / Loot_Tier3, no new items).
    // Lives in Resources/Enemies/EnemyContent.asset, written by Dustline > Build Enemy Roster.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    [CreateAssetMenu(menuName = "Dustline/Enemy Content", fileName = "EnemyContent")]
    public class EnemyContent : ScriptableObject
    {
        [SerializeField] GameObject[] prefabs = new GameObject[0];
        [SerializeField] LootTable veteranLoot;
        [SerializeField] LootTable championLoot;

        static EnemyContent cached;

        public GameObject[] Prefabs => prefabs;

        public LootTable LootFor(EnemyTier tier) => tier == EnemyTier.Champion ? championLoot : tier == EnemyTier.Veteran ? veteranLoot : null;

        // The prefab with this name (EnemyRoster constants), null if unknown.
        public GameObject Prefab(string prefabName)
        {
            foreach (GameObject prefab in prefabs)
                if (prefab != null && prefab.name == prefabName)
                    return prefab;
            return null;
        }

        public static EnemyContent Load()
        {
            if (cached == null)
                cached = Resources.Load<EnemyContent>("Enemies/EnemyContent");
            return cached;
        }
    }
}
