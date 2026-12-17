using System.Collections.Generic;
using UnityEngine;

namespace Dustline.BaseBuilding
{
    // All buildings and decorations the game knows. Lives in a Resources folder, like the item catalog.
    [CreateAssetMenu(menuName = "Dustline/Base/Placeable Catalog", fileName = "PlaceableCatalog")]
    public class PlaceableCatalog : ScriptableObject, IPlaceableCatalog
    {
        // The plot size is data (GDD plan: 24 x 24, can grow later).
        public const int DefaultPlotWidth = 24;
        public const int DefaultPlotDepth = 24;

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

        // The layout a new game starts with: every building on its default cell, no decorations.
        public BaseLayout CreateStartLayout(int width = DefaultPlotWidth, int depth = DefaultPlotDepth)
        {
            var layout = new BaseLayout(width, depth, this);

            foreach (BuildingDefinition building in buildings)
            {
                if (building == null)
                    continue;

                PlacementResult result = layout.TryPlace(building.Id, building.DefaultX, building.DefaultZ, building.DefaultRotation, out _);
                if (result != PlacementResult.Ok)
                    Debug.LogWarning($"Start layout: '{building.Id}' could not be placed ({result}). Check its default cell.", building);
            }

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
