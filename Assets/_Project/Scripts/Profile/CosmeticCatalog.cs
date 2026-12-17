using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Profile
{
    // All cosmetics the game knows. Lives in Resources.
    [CreateAssetMenu(menuName = "Dustline/Cosmetic Catalog", fileName = "CosmeticCatalog")]
    public class CosmeticCatalog : ScriptableObject
    {
        [SerializeField] CosmeticDefinition[] cosmetics = System.Array.Empty<CosmeticDefinition>();

        Dictionary<string, CosmeticDefinition> lookup;

        public IReadOnlyList<CosmeticDefinition> Cosmetics => cosmetics;

        public static CosmeticCatalog CreateRuntime(params CosmeticDefinition[] cosmetics)
        {
            var catalog = CreateInstance<CosmeticCatalog>();
            catalog.cosmetics = cosmetics;
            return catalog;
        }

        public bool TryGet(string id, out CosmeticDefinition cosmetic)
        {
            if (lookup == null)
            {
                lookup = new Dictionary<string, CosmeticDefinition>();
                foreach (CosmeticDefinition c in cosmetics)
                    if (c != null)
                        lookup.TryAdd(c.Id, c);
            }

            return lookup.TryGetValue(id ?? string.Empty, out cosmetic);
        }

        public List<CosmeticDefinition> InSlot(CosmeticSlot slot)
        {
            var list = new List<CosmeticDefinition>();
            foreach (CosmeticDefinition c in cosmetics)
                if (c != null && c.Slot == slot)
                    list.Add(c);
            return list;
        }

        void OnValidate() => lookup = null;
    }
}
