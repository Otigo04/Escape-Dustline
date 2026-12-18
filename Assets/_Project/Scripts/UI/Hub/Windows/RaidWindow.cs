using Dustline.Core;
using Dustline.Loot;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The way out to the raids: a last look at the loadout, then out you go.
    public class RaidWindow : HubWindow
    {
        public override string Title => "Raid Briefing";
        public override string Speaker => "Mara (radio)";
        public override string Speech => "Out there it is you against the dust. Check your gear. What you carry out is yours, what you leave behind is gone.";

        public override void Build(VisualElement body)
        {
            var equipment = Ctx.State.Equipment;

            body.Add(WindowParts.Section("Your loadout"));
            var slots = UiKit.Div("slot-row", "compact");
            foreach (EquipSlot slot in new[] { EquipSlot.Weapon, EquipSlot.Head, EquipSlot.Body, EquipSlot.Feet, EquipSlot.Backpack })
            {
                ItemDefinition item = equipment.Get(slot);
                var card = UiKit.Div("slot");
                card.Add(UiKit.Text(slot.ToString().ToUpperInvariant(), "slot-title"));
                if (item == null)
                {
                    card.AddToClassList("empty");
                    card.Add(UiKit.Text("Empty", "slot-empty"));
                }
                else
                {
                    card.Add(UiKit.ItemIcon(item, "slot-icon"));
                    var name = UiKit.Text(item.DisplayName, "slot-name");
                    name.style.color = RarityColors.Get(item.Rarity);
                    card.Add(name);
                }
                slots.Add(card);
            }
            body.Add(slots);

            var weapon = equipment.Weapon;

            // what is packed
            GridInventory pack = Ctx.State.Backpack;
            int rounds = weapon != null ? pack.CountAmmo(weapon.AmmoType) : 0;
            int grenades = 0, meds = 0;
            foreach (GridInventory.Entry e in pack.Entries)
            {
                if (e.Item.Grenade != null)
                    grenades += e.Count;
                if (e.Item.HealAmount > 0)
                    meds += e.Count;
            }

            string summary = weapon == null
                ? "No weapon equipped. Open the locker first!"
                : $"Armor {Mathf.RoundToInt(equipment.DamageReduction * 100f)}%   |   Backpack {pack.UsedCells}/{pack.Capacity}   |   {rounds} rounds   |   {grenades} grenades   |   {meds} meds";
            body.Add(UiKit.Text(summary, weapon == null || rounds == 0 ? "row-warn" : "row-sub"));

            var buttons = UiKit.Div("raid-buttons");
            buttons.Add(UiKit.Btn("Pack backpack", () => Ctx.Host.Open(InventoryWindow.Loadout(Ctx)), "btn-accent", "btn-big"));

            var go = UiKit.Btn("Deploy", () => SceneManager.LoadScene(SceneNames.Raid), "btn-primary", "btn-big");
            go.SetEnabled(weapon != null);
            buttons.Add(go);
            body.Add(buttons);

            body.Add(WindowParts.Section("Rules of the dust"));
            body.Add(WindowParts.Hint("Aim with the right stick. It shoots while you aim.\nFollow the green smoke to extract and keep your loot.\nIf you go down, everything in your backpack is lost. Your worn gear stays with you."));
        }
    }
}
