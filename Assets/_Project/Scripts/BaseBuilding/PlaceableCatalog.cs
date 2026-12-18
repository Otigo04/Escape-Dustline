using System.Collections.Generic;
using UnityEngine;

namespace Dustline.BaseBuilding
{
    // All buildings and decorations the game knows. Lives in a Resources folder, like the item catalog.
    [CreateAssetMenu(menuName = "Dustline/Base/Placeable Catalog", fileName = "PlaceableCatalog")]
    public class PlaceableCatalog : ScriptableObject, IPlaceableCatalog
    {
        // The plot size is data (32 x 32, can grow later).
        public const int DefaultPlotWidth = 32;
        public const int DefaultPlotDepth = 32;

        [SerializeField] BuildingDefinition[] buildings = System.Array.Empty<BuildingDefinition>();
        [SerializeField] DecorationDefinition[] decorations = System.Array.Empty<DecorationDefinition>();

        Dictionary<string, PlaceableDefinition> lookup;

        public IReadOnlyList<BuildingDefinition> Buildings => buildings;
        public IReadOnlyList<DecorationDefinition> Decorations => decorations;

        public static PlaceableCatalog CreateRuntime(BuildingDefinition[] buildings, DecorationDefinition[] decorations)
        {
            var catalog = CreateInstance<PlaceableCatalog>();
            catalog.buildings = buildings ?? System.Array.Empty<BuildingDefinition>();
            catalog.decorations = decorations ?? System.Array.Empty<DecorationDefinition>();
            return catalog;
        }

        public bool TryGetDefinition(string id, out PlaceableDefinition definition)
        {
            lookup ??= BuildLookup();
            return lookup.TryGetValue(id ?? string.Empty, out definition);
        }

        public bool TryGet(string id, out PlaceableInfo info)
        {
            if (TryGetDefinition(id, out PlaceableDefinition definition))
            {
                info = definition.ToInfo();
                return true;
            }

            info = default;
            return false;
        }

        // The layout a new game starts with: an empty plot, everything has to be built.
        public BaseLayout CreateStartLayout(int width = DefaultPlotWidth, int depth = DefaultPlotDepth)
        {
            var layout = new BaseLayout(width, depth, this);
            layout.SetObstacles(Dustline.Hub.HubLayout.Obstacles);
            return layout;
        }

        Dictionary<string, PlaceableDefinition> BuildLookup()
        {
            var map = new Dictionary<string, PlaceableDefinition>();
            Add(map, buildings);
            Add(map, decorations);
            return map;
        }

        void Add(Dictionary<string, PlaceableDefinition> map, IEnumerable<PlaceableDefinition> definitions)
        {
            foreach (PlaceableDefinition definition in definitions)
            {
                if (definition == null)
                    continue;

                if (!map.TryAdd(definition.Id, definition))
                    Debug.LogWarning($"Placeable catalog has two entries with the id '{definition.Id}'. The first one is used.", this);
            }
        }

        void OnValidate() => lookup = null;
    }
}
