using System.Collections.Generic;
using Dustline.Combat;
using UnityEngine;

namespace Dustline.Loot
{
    // Rolls a loot table when the object dies and drops the result as pickups around it.
    [RequireComponent(typeof(Health))]
    public class LootDropper : MonoBehaviour
    {
        [SerializeField] LootTable table;
        [SerializeField] LootPickup pickupPrefab;
        [SerializeField, Min(0f)] float scatterRadius = 1.2f;

        Health health;

        void Awake() => health = GetComponent<Health>();

        void OnEnable() => health.Died += OnDied;

        void OnDisable() => health.Died -= OnDied;

        void OnDied(Health source)
        {
            if (table == null || pickupPrefab == null)
                return;

            // A fresh seed per drop, taken from Unity's generator, so quick drops never repeat.
            var random = new System.Random(Random.Range(int.MinValue, int.MaxValue));
            var drops = new List<ItemStack>();
            table.Roll(random, drops);

            foreach (ItemStack stack in drops)
            {
                Vector2 offset = Random.insideUnitCircle * scatterRadius;
                Vector3 position = transform.position + new Vector3(offset.x, 0f, offset.y);
                LootPickup.Spawn(pickupPrefab, stack.Item, stack.Count, position);
            }
        }
    }
}
