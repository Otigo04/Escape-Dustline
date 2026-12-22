using System;
using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Player;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The heal button next to the move stick. Its choice opens upwards.
    public class HealPicker : QuickPicker
    {
        readonly PlayerHealer healer;

        protected override ItemDefinition Current => healer.CurrentItem;
        protected override int CountOf(ItemDefinition item) => healer.CountOf(item);
        protected override void List(List<HealSelection.Kind> into) => healer.ListKinds(into);
        protected override void Pick(ItemDefinition item) => healer.Selection.Choose(item);
        // a stim is taken for what it does, not for its few health points
        protected override string LabelOf(ItemDefinition item) => item.HasEffect && item.HealAmount <= 15
            ? item.Modifiers.ShortText
            : "+" + Mathf.RoundToInt(PlayerHealer.HealAmountOf(item));
        protected override string NothingLeft => "No healing items left";

        public HealPicker(VisualElement parent, PlayerHealer playerHealer, Action heal, Action<string> showToast)
            : base("heal", parent, new HudButton(HudIcon.Heal, RaidHudLayout.HealSize, new Color(0.45f, 0.95f, 0.55f), null), heal, showToast)
        {
            healer = playerHealer;
            Button.style.left = RaidHudLayout.HealLeft;
            Button.style.bottom = RaidHudLayout.HealBottom;
            Flyout.style.left = RaidHudLayout.HealLeft;
            Flyout.style.bottom = RaidHudLayout.HealBottom + RaidHudLayout.HealSize + RaidHudLayout.FlyoutGap;
        }
    }
}
