using System;
using System.Collections.Generic;
using Dustline.BaseBuilding;

namespace Dustline.Hub
{
    // "Mara tidies up": moves all buildings into their quarters, first as a preview. Keep makes it final, Undo puts every
    // building exactly where it was. After Keep it can be undone once more, also after a restart, until the player changes
    // anything in the camp. Nothing is ever stored or lost. Plain C#.
    public class CampTidy
    {
        public enum Result
        {
            Ok,
            NothingToDo,   // no building, or all in place already
            NoRoom         // the plot is too full
        }

        readonly BaseLayout layout;
        readonly CampQuarterPlaces places;
        // former places of the buildings, null when there is nothing to undo
        List<PlacedObject> before;
        // the camp as it was left by tidying up, to notice a change
        List<PlacedObject> after;
        bool busy;

        public CampTidy(BaseLayout layout, CampQuarterPlaces places)
        {
            this.layout = layout;
            this.places = places;
            layout.Changed += OnLayoutChanged;
            places.Changed += Forget;
        }

        // The new order stands on the plot, but the player has not said yes yet.
        public bool InPreview { get; private set; }

        public bool CanUndo => before != null;

        // Fires when the preview starts or ends, or when undo becomes impossible.
        public event Action Changed;

        public Result Preview()
        {
            if (InPreview)
                return Result.Ok;

            List<PlacedObject> plan = CampPlanner.Tidy(layout, places);
            if (plan == null)
                return HasBuildings() ? Result.NoRoom : Result.NothingToDo;

            var former = new List<PlacedObject>();
            bool moves = false;
            foreach (PlacedObject target in plan)
            {
                PlacedObject placed = layout.Find(target.uid);
                former.Add(Copy(placed));
                moves |= !Same(placed, target);
            }
            if (!moves)
                return Result.NothingToDo;
            if (!Arrange(plan))
                return Result.NoRoom;

            before = former;
            after = CopyAll(layout.Objects);
            InPreview = true;
            Changed?.Invoke();
            return Result.Ok;
        }

        public void Keep()
        {
            if (!InPreview)
                return;
            InPreview = false;
            Changed?.Invoke();
        }

        // Every building back to where it was before tidying up.
        public bool Undo()
        {
            if (before == null)
                return false;

            bool done = Arrange(before);
            before = null;
            after = null;
            InPreview = false;
            Changed?.Invoke();
            return done;
        }

        bool Arrange(List<PlacedObject> targets)
        {
            busy = true;
            try
            {
                return layout.TryArrange(targets) == PlacementResult.Ok;
            }
            finally
            {
                busy = false;
            }
        }

        // Buying something changes the layout too, but moves nothing.
        void OnLayoutChanged()
        {
            if (!busy && before != null && !SameCamp())
                Forget();
        }

        void Forget()
        {
            if (before == null)
                return;
            before = null;
            after = null;
            InPreview = false;
            Changed?.Invoke();
        }

        bool HasBuildings()
        {
            foreach (PlacedObject placed in layout.Objects)
                if (layout.IsBuilding(placed.definitionId))
                    return true;
            return false;
        }

        bool SameCamp()
        {
            if (after == null || after.Count != layout.Objects.Count)
                return false;
            for (int i = 0; i < after.Count; i++)
                if (after[i].uid != layout.Objects[i].uid || !Same(after[i], layout.Objects[i]))
                    return false;
            return true;
        }

        static bool Same(PlacedObject a, PlacedObject b) =>
            a.definitionId == b.definitionId && a.x == b.x && a.z == b.z && a.rotation == b.rotation;

        static PlacedObject Copy(PlacedObject p) => new PlacedObject { uid = p.uid, definitionId = p.definitionId, x = p.x, z = p.z, rotation = p.rotation };

        static List<PlacedObject> CopyAll(IReadOnlyList<PlacedObject> objects)
        {
            var list = new List<PlacedObject>(objects.Count);
            foreach (PlacedObject placed in objects)
                list.Add(Copy(placed));
            return list;
        }

        // ----- Save -----

        // The objects for the save file. A preview is not saved: closing the game in the middle of it means no.
        public List<PlacedObject> ObjectsToSave()
        {
            List<PlacedObject> list = CopyAll(layout.Objects);
            if (InPreview)
                foreach (PlacedObject former in before)
                    for (int i = 0; i < list.Count; i++)
                        if (list[i].uid == former.uid)
                            list[i] = Copy(former);
            return list;
        }

        public List<PlacedObject> UndoToSave() => before == null || InPreview ? new List<PlacedObject>() : CopyAll(before);

        // After the layout and the quarters are restored. An undo that does not fit the camp any more is dropped.
        public void Restore(List<PlacedObject> saved)
        {
            before = null;
            after = null;
            InPreview = false;
            if (saved != null && saved.Count > 0)
            {
                foreach (PlacedObject entry in saved)
                {
                    PlacedObject placed = entry == null ? null : layout.Find(entry.uid);
                    if (placed == null || placed.definitionId != entry.definitionId)
                    {
                        Changed?.Invoke();
                        return;
                    }
                }
                before = CopyAll(saved);
                after = CopyAll(layout.Objects);
            }
            Changed?.Invoke();
        }
    }
}
