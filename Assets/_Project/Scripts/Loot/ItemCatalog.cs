using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Loot
{
    // All items the game knows. Save files store item ids, this turns them back into assets.
    // The asset lives in a Resources folder so it can be loaded without a scene reference.
    [CreateAssetMenu(menuName = "Dustline/Item Catalog", fileName = "ItemCatalog")]
    public class ItemCatalog : ScriptableObject
    {
        [SerializeField] ItemDefinition[] items = System.Array.Empty<ItemDefinition>();

        Dictionary<string, ItemDefinition> lookup;

        public IReadOnlyList<ItemDefinition> Items => items;

        public static ItemCatalog CreateRuntime(params ItemDefinition[] items)
        {
            var catalog = CreateInstance<ItemCatalog>();
            catalog.items = items;
            return catalog;
        }

        public bool TryGet(string id, out ItemDefinition item)
        {
            lookup ??= BuildLookup();
            return lookup.TryGetValue(id ?? string.Empty, out item);
        }

        Dictionary<string, ItemDefinition> BuildLookup()
        {
            var map = new Dictionary<string, ItemDefinition>();
            foreach (ItemDefinition item in items)
            {
                if (item == null)
                    continue;

                if (!map.TryAdd(item.Id, item))
                    Debug.LogWarning($"Item catalog has two items with the id '{item.Id}'. The first one is used.", this);
            }

            return map;
        }

        void OnValidate() => lookup = null;
    }
}
