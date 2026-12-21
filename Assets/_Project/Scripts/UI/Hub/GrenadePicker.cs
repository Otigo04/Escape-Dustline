using System;
using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Player;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The grenade button. Its choice opens on the left of it, because the flashlight button lies above.
    public class GrenadePicker : QuickPicker
    {
        readonly PlayerWeapon weapon;

        protected override ItemDefinition Current => weapon.CurrentGrenade;
        protected override int CountOf(ItemDefinition item) => weapon.GrenadesOf(item);
        protected override void List(List<HealSelection.Kind> into) => weapon.ListGrenades(into);
        protected override void Pick(ItemDefinition item) => weapon.Grenades.Choose(item);
        protected override string LabelOf(ItemDefinition item) => GrenadeSelection.LabelOf(item.Grenade);
        protected override string NothingLeft => "No grenades left";

        public GrenadePicker(VisualElement parent, PlayerWeapon playerWeapon, Action<string> showToast)
            : base("grenade", parent, new HudButton(HudIcon.Grenade, RaidHudLayout.GrenadeSize, new Color(0.95f, 0.64f, 0.23f), null),
                playerWeapon.ThrowGrenade, showToast)
        {
            weapon = playerWeapon;
            Button.style.right = RaidHudLayout.GrenadeRight;
            Button.style.bottom = RaidHudLayout.GrenadeBottom;
            Flyout.AddToClassList("grenade-flyout");
            Flyout.style.right = RaidHudLayout.GrenadeFlyoutRight;
            Flyout.style.bottom = RaidHudLayout.GrenadeBottom;
        }
    }
}
