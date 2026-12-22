using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Raid;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The food and stims that are working right now: a small picture each, with the seconds left. Right of the heal button.
    public class BuffStrip : VisualElement
    {
        sealed class Chip
        {
            public VisualElement Root;
            public Label Time;
            public int Shown = -1;
        }

        readonly Dictionary<ItemDefinition, Chip> chips = new Dictionary<ItemDefinition, Chip>();
        readonly List<ItemDefinition> gone = new List<ItemDefinition>();

        public BuffStrip()
        {
            name = "buff-strip";
            AddToClassList("buff-strip");
            pickingMode = PickingMode.Ignore;
            style.left = RaidHudLayout.BuffLeft;
            style.bottom = RaidHudLayout.BuffBottom;
            style.width = RaidHudLayout.BuffWidth;
        }

        public void Tick(ActiveBuffs buffs, float now)
        {
            gone.Clear();
            foreach (ItemDefinition item in chips.Keys)
                if (buffs == null || !buffs.IsActive(item, now))
                    gone.Add(item);
            foreach (ItemDefinition item in gone)
            {
                chips[item].Root.RemoveFromHierarchy();
                chips.Remove(item);
            }

            if (buffs == null)
                return;

            for (int i = 0; i < buffs.Active.Count; i++)
            {
                ItemDefinition item = buffs.Active[i].Item;
                int left = Mathf.CeilToInt(buffs.Remaining(item, now));
                if (left <= 0)
                    continue;
                if (!chips.TryGetValue(item, out Chip chip))
                    chips[item] = chip = Create(item);
                if (chip.Shown == left)
                    continue;
                chip.Shown = left;
                chip.Time.text = left >= 60 ? $"{left / 60}:{left % 60:00}" : left.ToString();
                chip.Root.EnableInClassList("ending", left <= 5);
            }
        }

        Chip Create(ItemDefinition item)
        {
            var chip = new Chip { Root = UiKit.Div("buff-chip"), Time = UiKit.Text(string.Empty, "buff-time") };
            chip.Root.pickingMode = PickingMode.Ignore;
            chip.Root.Add(UiKit.ItemIcon(item, "buff-icon"));
            chip.Root.Add(chip.Time);
            Add(chip.Root);
            return chip;
        }
    }
}
