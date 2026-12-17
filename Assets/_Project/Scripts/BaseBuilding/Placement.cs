using System;
using UnityEngine;

namespace Dustline.BaseBuilding
{
    public enum PlaceableKind
    {
        // Fixed set of the four GDD buildings. Can be moved and rotated, never removed.
        Building,

        // Owned in numbers, can be placed, moved, rotated and stored again. Cosmetic only.
        Decoration
    }

    // Everything the layout needs to know about a placeable thing. No scene or asset types, so it is testable.
    public readonly struct PlaceableInfo
    {
        public PlaceableInfo(string id, int width, int depth, PlaceableKind kind)
        {
            Id = id;
            Width = Mathf.Max(1, width);
            Depth = Mathf.Max(1, depth);
            Kind = kind;
        }

        public string Id { get; }

        // Size in cells at rotation 0.
        public int Width { get; }
        public int Depth { get; }
        public PlaceableKind Kind { get; }
    }

    // Looks up placeable definitions by their stable id (from assets in the game, from a dictionary in tests).
    public interface IPlaceableCatalog
    {
        bool TryGet(string id, out PlaceableInfo info);
    }

    public enum PlacementResult
    {
        Ok,
        UnknownDefinition,
        OutOfBounds,
        Overlap,
        NotOwned,        // decoration: no unplaced copy left
        AlreadyPlaced,   // building: there is only one of each
        NotFound,        // no object with that uid
        NotStorable      // buildings cannot be stored
    }

    // One object on the plot. Plain public fields so it can go into the save file as it is.
    [Serializable]
    public class PlacedObject
    {
        public int uid;
        public string definitionId;

        // Lower-left cell of the rotated footprint.
        public int x;
        public int z;

        // Quarter turns, 0 to 3.
        public int rotation;
    }
}
