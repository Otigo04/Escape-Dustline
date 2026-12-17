using UnityEngine;

namespace Dustline.BaseBuilding
{
    // Small helpers for the placement tool, kept free of scene code so they can be tested.
    public static class PlacementMath
    {
        // The lower-left cell for a footprint whose center is at (centerX, centerZ) in meters.
        // The footprint size is the rotated one (width along x, depth along z).
        public static Vector2Int SnapToCell(float centerX, float centerZ, int footprintWidth, int footprintDepth)
        {
            return new Vector2Int(
                Mathf.RoundToInt(centerX - footprintWidth * 0.5f),
                Mathf.RoundToInt(centerZ - footprintDepth * 0.5f));
        }

        // Center of a footprint in meters, on the ground.
        public static Vector2 CenterOf(RectInt bounds) => new Vector2(bounds.x + bounds.width * 0.5f, bounds.y + bounds.height * 0.5f);

        // Plain English text for a rejected placement. Empty for Ok.
        public static string Describe(PlacementResult result)
        {
            switch (result)
            {
                case PlacementResult.OutOfBounds: return "That is outside of your plot";
                case PlacementResult.Overlap: return "Something is in the way";
                case PlacementResult.NotOwned: return "You have no free copy of this";
                case PlacementResult.AlreadyPlaced: return "This building is already placed";
                case PlacementResult.NotStorable: return "Buildings cannot be stored";
                case PlacementResult.NotFound:
                case PlacementResult.UnknownDefinition: return "That object is not available";
                default: return string.Empty;
            }
        }
    }
}
