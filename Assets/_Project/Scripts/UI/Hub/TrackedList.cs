using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Raid;
using Dustline.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The tracked items during a raid, small under the backpack button: picture and "have / needed", green when there are
    // enough. Not there at all while nothing is tracked, and never in the way of a touch.
    public sealed class TrackedList : VisualElement
    {
        const float RefreshSeconds = 0.25f;

        sealed class Row
        {
            public VisualElement Root;
            public Label Count;
            public ItemDefinition Item;
            public int Have = -1, Need = -1;
        }

        readonly List<Row> rows = new List<Row>();
        float next;

        public TrackedList()
        {
            name = "tracked-list";
            AddToClassList("tracked-list");
            pickingMode = PickingMode.Ignore;
            style.right = RaidHudLayout.TrackedRight;
            style.top = RaidHudLayout.TrackedTop;
            style.width = RaidHudLayout.TrackedWidth;
            style.display = DisplayStyle.None;
        }

        // What the player would have after an extraction now: the storage as saved, and what the raid's bags hold.
        public static int Have(GameState state, GridInventory bag, GridInventory safe, ItemDefinition item) =>
            state.CountOwned(item) + (bag != null ? bag.CountOf(item) : 0) + (safe != null ? safe.CountOf(item) : 0);

        public void Tick(bool visible, GameState state, RaidManager manager)
        {
            visible &= state != null && state.Tracked.Count > 0;
            style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible || Time.unscaledTime < next)
                return;

            next = Time.unscaledTime + RefreshSeconds;
            GridInventory bag = manager.PlayerInventory != null ? manager.PlayerInventory.Inventory : null;
            while (rows.Count > state.Tracked.Count)
            {
                rows[rows.Count - 1].Root.RemoveFromHierarchy();
                rows.RemoveAt(rows.Count - 1);
            }

            for (int i = 0; i < state.Tracked.Count; i++)
            {
                GameState.TrackedItem tracked = state.Tracked[i];
                if (i == rows.Count)
                    rows.Add(CreateRow());
                Row row = rows[i];
                if (row.Item != tracked.Item)
                {
                    row.Item = tracked.Item;
                    row.Root.Q(className: "tracked-icon")?.RemoveFromHierarchy();
                    row.Root.Insert(0, UiKit.ItemIcon(tracked.Item, "tracked-icon"));
                }

                int have = Have(state, bag, manager.Safe, tracked.Item);
                if (have == row.Have && tracked.Need == row.Need)
                    continue;
                row.Have = have;
                row.Need = tracked.Need;
                row.Count.text = $"{Mathf.Min(have, 999)}/{tracked.Need}";
                row.Root.EnableInClassList("done", have >= tracked.Need);
            }
        }

        Row CreateRow()
        {
            var row = new Row { Root = UiKit.Div("tracked-row"), Count = UiKit.Text("", "tracked-count") };
            row.Root.pickingMode = PickingMode.Ignore;
            row.Root.style.height = RaidHudLayout.TrackedRow - RaidHudLayout.TrackedGap;
            row.Root.style.marginBottom = RaidHudLayout.TrackedGap;
            row.Root.Add(row.Count);
            Add(row.Root);
            return row;
        }
    }
}
