using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dustline.BaseBuilding
{
    // The grid plot of the base and everything placed on it. Plain C#, no scene, fully testable.
    // 1 cell = 1 m. Cells are (x, z) with 0 <= x < Width and 0 <= z < Depth.
    //
    // Rules:
    // - an object covers a rectangle of cells (its footprint, turned by rotation) that must lie inside the plot
    //   and must not touch any other object
    // - buildings exist once each: owned once they are built, then moved, turned or put away like anything else
    // - decorations are owned in numbers; a copy that is not placed can be placed, a placed one can be stored again
    public class BaseLayout
    {
        readonly IPlaceableCatalog catalog;
        readonly List<PlacedObject> objects = new List<PlacedObject>();
        readonly Dictionary<string, int> owned = new Dictionary<string, int>();
        readonly List<RectInt> obstacles = new List<RectInt>();
        int nextUid = 1;

        public BaseLayout(int width, int depth, IPlaceableCatalog catalog)
        {
            Width = Mathf.Max(1, width);
            Depth = Mathf.Max(1, depth);
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }

        public int Width { get; }
        public int Depth { get; }

        public IReadOnlyList<PlacedObject> Objects => objects;

        // Fixed structures of the hub (raid gate, stalls). Nothing can be placed on them.
        public IReadOnlyList<RectInt> Obstacles => obstacles;

        public void SetObstacles(IEnumerable<RectInt> rects)
        {
            obstacles.Clear();
            if (rects != null)
                obstacles.AddRange(rects);
        }

        // Fires after every change of objects or ownership.
        public event Action Changed;

        // ----- Queries -----

        public PlacedObject Find(int uid)
        {
            foreach (PlacedObject placed in objects)
                if (placed.uid == uid)
                    return placed;

            return null;
        }

        // Cells covered by the object at its current position.
        public RectInt GetBounds(PlacedObject placed)
        {
            catalog.TryGet(placed.definitionId, out PlaceableInfo info);
            return Bounds(info, placed.x, placed.z, placed.rotation);
        }

        // Cells a placeable would cover there. False for an unknown id.
        public bool TryGetBounds(string definitionId, int x, int z, int rotation, out RectInt rect)
        {
            bool known = catalog.TryGet(definitionId, out PlaceableInfo info);
            rect = known ? Bounds(info, x, z, rotation) : default;
            return known;
        }

        public bool IsBuilding(string definitionId) => catalog.TryGet(definitionId, out PlaceableInfo info) && info.Kind == PlaceableKind.Building;

        public int OwnedCount(string definitionId) => owned.TryGetValue(definitionId ?? string.Empty, out int count) ? count : 0;

        public int PlacedCount(string definitionId)
        {
            int count = 0;
            foreach (PlacedObject placed in objects)
                if (placed.definitionId == definitionId)
                    count++;

            return count;
        }

        // Copies that are owned but not placed.
        public int AvailableCount(string definitionId) => Math.Max(0, OwnedCount(definitionId) - PlacedCount(definitionId));

        public IReadOnlyDictionary<string, int> OwnedCounts => owned;

        // Would this object fit here? Ignores ownership. ignoreUid lets an object be checked against everything but itself.
        public PlacementResult Check(string definitionId, int x, int z, int rotation, int ignoreUid = 0)
        {
            if (!catalog.TryGet(definitionId, out PlaceableInfo info))
                return PlacementResult.UnknownDefinition;

            RectInt rect = Bounds(info, x, z, rotation);
            if (rect.xMin < 0 || rect.yMin < 0 || rect.xMax > Width || rect.yMax > Depth)
                return PlacementResult.OutOfBounds;

            foreach (RectInt obstacle in obstacles)
            {
                if (rect.Overlaps(obstacle))
                    return PlacementResult.Overlap;
            }

            foreach (PlacedObject other in objects)
            {
                if (other.uid == ignoreUid)
                    continue;

                if (rect.Overlaps(GetBounds(other)))
                    return PlacementResult.Overlap;
            }

            return PlacementResult.Ok;
        }

        // Finds the free spot closest to the preferred cell. False if nothing fits anywhere.
        public bool TryFindFreeSpot(string definitionId, int rotation, int preferredX, int preferredZ, out int x, out int z)
        {
            x = 0;
            z = 0;
            bool found = false;
            long best = long.MaxValue;

            for (int cz = 0; cz < Depth; cz++)
            {
                for (int cx = 0; cx < Width; cx++)
                {
                    if (Check(definitionId, cx, cz, rotation) != PlacementResult.Ok)
                        continue;

                    long dx = cx - preferredX;
                    long dz = cz - preferredZ;
                    long distance = dx * dx + dz * dz;
                    if (distance >= best)
                        continue;

                    best = distance;
                    x = cx;
                    z = cz;
                    found = true;
                }
            }

            return found;
        }

        // ----- Changes -----

        // Adds owned copies (bought or won). A building is only ever owned once. Unknown ids are ignored.
        public bool AddOwned(string definitionId, int count)
        {
            if (count <= 0 || !catalog.TryGet(definitionId, out PlaceableInfo info))
                return false;

            if (info.Kind == PlaceableKind.Building)
            {
                if (OwnedCount(definitionId) > 0)
                    return false;
                count = 1;
            }

            owned[definitionId] = (int)Math.Min((long)OwnedCount(definitionId) + count, int.MaxValue);
            Changed?.Invoke();
            return true;
        }

        public PlacementResult TryPlace(string definitionId, int x, int z, int rotation, out PlacedObject placed)
        {
            placed = null;

            if (!catalog.TryGet(definitionId, out PlaceableInfo info))
                return PlacementResult.UnknownDefinition;

            if (info.Kind == PlaceableKind.Building && PlacedCount(definitionId) > 0)
                return PlacementResult.AlreadyPlaced;

            if (AvailableCount(definitionId) <= 0)
                return PlacementResult.NotOwned;

            rotation = NormalizeRotation(rotation);
            PlacementResult result = Check(definitionId, x, z, rotation);
            if (result != PlacementResult.Ok)
                return result;

            placed = new PlacedObject { uid = nextUid++, definitionId = definitionId, x = x, z = z, rotation = rotation };
            objects.Add(placed);
            Changed?.Invoke();
            return PlacementResult.Ok;
        }

        public PlacementResult TryMove(int uid, int x, int z)
        {
            PlacedObject placed = Find(uid);
            if (placed == null)
                return PlacementResult.NotFound;

            PlacementResult result = Check(placed.definitionId, x, z, placed.rotation, uid);
            if (result != PlacementResult.Ok)
                return result;

            if (placed.x != x || placed.z != z)
            {
                placed.x = x;
                placed.z = z;
                Changed?.Invoke();
            }

            return PlacementResult.Ok;
        }

        // Moves and turns several placed objects at once: all of them or none. They may swap places; everything that is not
        // named stays where it is. Entries are matched by uid. Changed fires once, and only if something really moved.
        public PlacementResult TryArrange(IReadOnlyList<PlacedObject> targets)
        {
            var rects = new RectInt[targets.Count];
            var moving = new HashSet<int>();
            for (int i = 0; i < targets.Count; i++)
            {
                PlacedObject target = targets[i];
                PlacedObject placed = target == null ? null : Find(target.uid);
                if (placed == null || placed.definitionId != target.definitionId || !moving.Add(target.uid))
                    return PlacementResult.NotFound;

                TryGetBounds(target.definitionId, target.x, target.z, target.rotation, out rects[i]);
                if (rects[i].xMin < 0 || rects[i].yMin < 0 || rects[i].xMax > Width || rects[i].yMax > Depth)
                    return PlacementResult.OutOfBounds;
                foreach (RectInt obstacle in obstacles)
                    if (rects[i].Overlaps(obstacle))
                        return PlacementResult.Overlap;
                for (int k = 0; k < i; k++)
                    if (rects[i].Overlaps(rects[k]))
                        return PlacementResult.Overlap;
            }

            foreach (PlacedObject other in objects)
            {
                if (moving.Contains(other.uid))
                    continue;
                RectInt bounds = GetBounds(other);
                foreach (RectInt rect in rects)
                    if (rect.Overlaps(bounds))
                        return PlacementResult.Overlap;
            }

            bool changed = false;
            foreach (PlacedObject target in targets)
            {
                PlacedObject placed = Find(target.uid);
                int rotation = NormalizeRotation(target.rotation);
                changed |= placed.x != target.x || placed.z != target.z || placed.rotation != rotation;
                placed.x = target.x;
                placed.z = target.z;
                placed.rotation = rotation;
            }

            if (changed)
                Changed?.Invoke();
            return PlacementResult.Ok;
        }

        // Turns the object a quarter turn clockwise (seen from above) and keeps its lower-left cell.
        // If that does not fit, the object stays as it is and the reason is returned.
        public PlacementResult TryRotate(int uid)
        {
            PlacedObject placed = Find(uid);
            if (placed == null)
                return PlacementResult.NotFound;

            int rotation = NormalizeRotation(placed.rotation + 1);
            PlacementResult result = Check(placed.definitionId, placed.x, placed.z, rotation, uid);
            if (result != PlacementResult.Ok)
                return result;

            placed.rotation = rotation;
            Changed?.Invoke();
            return PlacementResult.Ok;
        }

        // Takes an object off the plot. It stays owned and can be placed again.
        public PlacementResult TryStore(int uid)
        {
            PlacedObject placed = Find(uid);
            if (placed == null)
                return PlacementResult.NotFound;

            objects.Remove(placed);
            Changed?.Invoke();
            return PlacementResult.Ok;
        }

        // Rebuilds the layout from saved data. Entries that are unknown, do not fit or exceed the owned copies are
        // dropped and listed in problems, so a damaged or outdated save can never produce an impossible layout.
        public void Restore(IEnumerable<PlacedObject> saved, IEnumerable<KeyValuePair<string, int>> ownedCounts, List<string> problems = null)
        {
            objects.Clear();
            owned.Clear();
            nextUid = 1;

            if (ownedCounts != null)
            {
                foreach (KeyValuePair<string, int> pair in ownedCounts)
                {
                    if (pair.Value > 0 && catalog.TryGet(pair.Key, out PlaceableInfo info))
                        owned[pair.Key] = info.Kind == PlaceableKind.Building ? 1 : pair.Value;
                    else
                        problems?.Add($"Ignored owned object '{pair.Key}' x{pair.Value}.");
                }
            }

            if (saved != null)
            {
                // Buildings first, so they win against decorations if a save has an overlap.
                var ordered = new List<PlacedObject>();
                foreach (PlacedObject entry in saved)
                    if (entry != null && catalog.TryGet(entry.definitionId, out PlaceableInfo info) && info.Kind == PlaceableKind.Building)
                        ordered.Add(entry);
                foreach (PlacedObject entry in saved)
                    if (entry != null && !ordered.Contains(entry))
                        ordered.Add(entry);

                foreach (PlacedObject entry in ordered)
                {
                    PlacementResult result = TryRestoreEntry(entry);
                    if (result != PlacementResult.Ok)
                        problems?.Add($"Dropped '{entry.definitionId}' at ({entry.x},{entry.z}): {result}.");
                }
            }

            Changed?.Invoke();
        }

        // A placed building counts as owned: files from before buildings were bought list no ownership for them.
        PlacementResult TryRestoreEntry(PlacedObject entry)
        {
            if (!catalog.TryGet(entry.definitionId, out PlaceableInfo info))
                return PlacementResult.UnknownDefinition;

            if (info.Kind == PlaceableKind.Building && PlacedCount(entry.definitionId) > 0)
                return PlacementResult.AlreadyPlaced;

            if (info.Kind == PlaceableKind.Decoration && AvailableCount(entry.definitionId) <= 0)
                return PlacementResult.NotOwned;

            if (info.Kind == PlaceableKind.Building)
                owned[entry.definitionId] = 1;

            int rotation = NormalizeRotation(entry.rotation);
            PlacementResult result = Check(entry.definitionId, entry.x, entry.z, rotation);
            if (result != PlacementResult.Ok)
                return result;

            // Keep saved uids when they are usable, so views can follow an object across a reload.
            int uid = entry.uid > 0 && Find(entry.uid) == null ? entry.uid : nextUid;
            objects.Add(new PlacedObject { uid = uid, definitionId = entry.definitionId, x = entry.x, z = entry.z, rotation = rotation });
            nextUid = Math.Max(nextUid, uid + 1);
            return PlacementResult.Ok;
        }

        // ----- Helpers -----

        public static int NormalizeRotation(int rotation) => ((rotation % 4) + 4) % 4;

        static RectInt Bounds(PlaceableInfo info, int x, int z, int rotation)
        {
            bool turned = NormalizeRotation(rotation) % 2 == 1;
            return new RectInt(x, z, turned ? info.Depth : info.Width, turned ? info.Width : info.Depth);
        }
    }
}
