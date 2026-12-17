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

        // Cells taken by fixed hub structures (raid gate, stalls). Nothing can be placed there.
        [SerializeField] RectInt[] obstacles = System.Array.Empty<RectInt>();

        Dictionary<string, PlaceableDefinition> lookup;

        public IReadOnlyList<BuildingDefinition> Buildings => buildings;
        public IReadOnlyList<DecorationDefinition> Decorations => decorations;
        public IReadOnlyList<RectInt> Obstacles => obstacles;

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
            layout.SetObstacles(obstacles);
            EnsureBuildings(layout);
            return layout;
        }

        // Places every building that is not on the plot yet: on its default cell, or on the free spot closest to it.
        // Used for new games and to repair saves that miss a building.
        public void EnsureBuildings(BaseLayout layout)
        {
            foreach (BuildingDefinition building in buildings)
            {
                if (building == null || layout.PlacedCount(building.Id) > 0)
                    continue;

                PlacementResult result = layout.TryPlace(building.Id, building.DefaultX, building.DefaultZ, building.DefaultRotation, out _);
                if (result == PlacementResult.Ok)
                    continue;

                if (layout.TryFindFreeSpot(building.Id, building.DefaultRotation, building.DefaultX, building.DefaultZ, out int x, out int z))
                    layout.TryPlace(building.Id, x, z, building.DefaultRotation, out _);
                else
                    Debug.LogWarning($"Base layout: there is no room for '{building.Id}' on the plot.", building);
            }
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
