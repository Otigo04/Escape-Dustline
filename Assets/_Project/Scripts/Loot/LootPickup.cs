using System.Collections.Generic;
using Dustline.Combat;
using Dustline.World;
using UnityEngine;

namespace Dustline.Loot
{
    // An item lying in the world. Walking close picks it up (no button needed on mobile).
    // The color follows the rarity. If the inventory is full the item stays where it is.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class LootPickup : MonoBehaviour
    {
        static readonly List<LootPickup> active = new List<LootPickup>();
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] ItemDefinition item;
        [SerializeField, Min(1)] int count = 1;
        [SerializeField, Min(0.1f)] float pickupRadius = 1.5f;
        [SerializeField] float spinSpeed = 90f;
        [SerializeField, Min(0f)] float armDelay = 0.4f;
        [SerializeField, Min(0.1f)] float retryDelayWhenFull = 1f;

        // how high it floats over the ground
        const float Hover = 0.4f;

        float armedAt;
        float nextTry;
        bool modelApplied;
        // Dropped by the player: it is only picked up again after the player walked away from it once.
        bool waitForExit;

        // everything lying around (World.FloorTracker)
        public static IReadOnlyList<LootPickup> Active => active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => active.Clear();

        void OnEnable() => active.Add(this);

        void OnDisable() => active.Remove(this);

        public ItemDefinition Item => item;
        public int Count => count;
        // Used-up durability of a dropped piece of gear (0 = like new), so dropping and taking it again does not repair it.
        public float Wear { get; set; }

        // Co-op: a friend took some of it.
        public void Told(int left) => count = left;

        // Creates a pickup on the ground at the position.
        public static LootPickup Spawn(LootPickup prefab, ItemDefinition item, int count, Vector3 position)
        {
            if (prefab == null || item == null || count <= 0)
                return null;

            // Rest on the ground if there is one below. Characters (anything with Health) do not count as ground.
            // With storeys the search starts lower, else the loot lands on the floor above.
            RaycastHit[] hits = Physics.RaycastAll(position + Vector3.up * (Storeys.Active ? 1f : 3f), Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            foreach (RaycastHit hit in hits)
            {
                if (hit.distance >= nearest || hit.collider.GetComponentInParent<Health>() != null)
                    continue;

                nearest = hit.distance;
                position.y = hit.point.y;
            }

            LootPickup pickup = Instantiate(prefab, position + Vector3.up * Hover, Quaternion.identity);
            pickup.item = item;
            pickup.count = count;
            pickup.ApplyRarityColor();
            pickup.ApplyModel();
            return pickup;
        }

        // Drops an item from the backpack. It stays untouched for a while, so it is not picked up again at once.
        public static LootPickup SpawnDropped(ItemDefinition item, int count, Vector3 position, float armSeconds = 2.5f)
        {
            if (item == null || count <= 0)
                return null;

            var go = new GameObject("Loot " + item.DisplayName);
            go.transform.position = position + Vector3.up * Hover;
            LootPickup pickup = go.AddComponent<LootPickup>();
            pickup.item = item;
            pickup.count = count;
            pickup.armDelay = armSeconds;
            pickup.waitForExit = true;
            return pickup;
        }

        // Takes as much as fits into the inventory (from the backpack screen). True if anything was taken.
        public bool TakeInto(PlayerInventory player)
        {
            if (player == null)
                return false;

            int leftover = player.Collect(item, count, Wear);
            bool took = leftover < count;
            count = leftover;
            if (leftover <= 0)
                Destroy(gameObject);
            return took;
        }

        void Start()
        {
            armedAt = Time.time + armDelay;
            ApplyRarityColor();
            ApplyModel();
        }

        // Shows the item's own model instead of the placeholder box.
        void ApplyModel()
        {
            if (modelApplied || item == null || item.WorldModel == null)
                return;

            modelApplied = true;
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
                r.enabled = false;

            GameObject model = Instantiate(item.WorldModel, transform);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localScale = Vector3.one * 2.6f;
            foreach (Collider c in model.GetComponentsInChildren<Collider>())
                Destroy(c);
        }

        void Update()
        {
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

            if (Time.time < armedAt || Time.time < nextTry)
                return;

            PlayerInventory player = PlayerInventory.Instance;
            if (player == null)
                return;

            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude > pickupRadius * pickupRadius || !Storeys.Same(transform.position.y, Storeys.Feet(player.transform)))
            {
                waitForExit = false;
                return;
            }

            if (waitForExit)
                return;

            // not through a wall
            if (!ReachableFrom(player.transform.position))
            {
                nextTry = Time.time + 0.2f;
                return;
            }

            int leftover = player.Collect(item, count, Wear);
            if (leftover <= 0)
            {
                Destroy(gameObject);
                return;
            }

            // Partly or not taken: keep the rest and wait before trying again.
            count = leftover;
            nextTry = Time.time + retryDelayWhenFull;
        }

        ReachLine.Memory reach;

        // No wall between the player's middle and the pickup (ReachLine).
        public bool ReachableFrom(Vector3 player) => reach.Reaches(player, transform, null, transform.position.y - Hover);

        void ApplyRarityColor()
        {
            // a real model keeps its own colors
            if (item == null || modelApplied)
                return;

            var block = new MaterialPropertyBlock();
            foreach (Renderer meshRenderer in GetComponentsInChildren<Renderer>())
            {
                Material material = meshRenderer.sharedMaterial;
                if (material == null || !material.HasProperty(BaseColorId))
                    continue;

                meshRenderer.GetPropertyBlock(block);
                block.SetColor(BaseColorId, RarityColors.Get(item.Rarity));
                meshRenderer.SetPropertyBlock(block);
            }
        }
    }
}
