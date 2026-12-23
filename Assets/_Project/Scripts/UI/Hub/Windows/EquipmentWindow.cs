using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Profile;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The locker: what the character wears into the raid, with the numbers that follow from it.
    public class EquipmentWindow : HubWindow
    {
        static readonly EquipSlot[] Slots = { EquipSlot.Weapon, EquipSlot.Optic, EquipSlot.Head, EquipSlot.Body, EquipSlot.Feet, EquipSlot.Backpack };

        public override string Title => "Equipment";
        public override bool Wide => true;

        public override void Build(VisualElement body)
        {
            Equipment equipment = Ctx.State.Equipment;

            var slotRow = UiKit.Div("slot-row", "compact");
            foreach (EquipSlot slot in Slots)
                slotRow.Add(CreateSlot(slot, equipment.Get(slot)));
            body.Add(slotRow);
            UiKit.PopChildren(slotRow);

            // numbers
            var stats = UiKit.Div("stats");
            WeaponDefinitionStats(equipment, stats);
            stats.Add(Stat("Armor", $"{Mathf.RoundToInt(equipment.DamageReduction * 100f)}%"));
            body.Add(stats);

            var list = DragScroll.Carousel("locker-row");
            list.AddToClassList("locker");
            int count = 0;
            foreach (ItemStack stack in StorageWindow.Group(Ctx.State.Storage.Snapshot()))
            {
                ItemDefinition item = stack.Item;
                if (!item.IsEquipment)
                    continue;

                list.Add(WindowParts.ItemCard(item, WindowParts.StatsText(item),
                    UiKit.Text(stack.Count > 1 ? $"x{stack.Count}" : "", "row-count"),
                    UiKit.Btn("Equip", () => Equip(item), "btn-small", "btn-primary")));
                count++;
            }

            body.Add(list);
            if (count == 0)
                body.Add(WindowParts.Hint("No spare gear. Craft weapons and armor at the forges."));
        }

        VisualElement CreateSlot(EquipSlot slot, ItemDefinition item)
        {
            var card = UiKit.Div("slot");
            card.Add(UiKit.Text(slot == EquipSlot.Optic ? "SCOPE" : slot.ToString().ToUpperInvariant(), "slot-title"));

            if (item == null)
            {
                card.AddToClassList("empty");
                Sprite outline = UiKit.UiIcon(SlotIconName(slot));
                if (outline != null)
                    card.Add(UiKit.Icon(outline, "slot-icon", "outline"));
                card.Add(UiKit.Text("Empty", "slot-empty"));
                return card;
            }

            UiKit.Frame(card, item.Rarity);
            card.Add(UiKit.ItemIcon(item, "slot-icon"));
            var name = UiKit.Text(item.DisplayName, "slot-name");
            name.style.color = RarityColors.Get(item.Rarity);
            card.Add(name);
            card.Add(UiKit.Text(WindowParts.StatsText(item), "slot-sub"));

            // the starting weapon can be swapped but a character always holds something
            card.Add(UiKit.Btn("Take off", () => Unequip(slot), "btn-small"));
            return card;
        }

        static void WeaponDefinitionStats(Equipment equipment, VisualElement stats)
        {
            var w = equipment.Weapon;
            if (w == null)
            {
                stats.Add(Stat("Weapon", "none"));
                return;
            }

            float rate = w.RoundsPerSecond;
            stats.Add(Stat("Damage", w.Damage.ToString("0")));
            stats.Add(Stat("Fire rate", $"{rate:0.0}/s"));
            stats.Add(Stat("DPS", (w.Damage * rate).ToString("0")));
            stats.Add(Stat("Range", $"{w.Range * (1f + equipment.Modifiers.Capped.Range):0} m"));
        }

        static string SlotIconName(EquipSlot slot)
        {
            switch (slot)
            {
                case EquipSlot.Weapon: return "slot_weapon";
                case EquipSlot.Optic: return "scope_reddot";
                case EquipSlot.Head: return "slot_head";
                case EquipSlot.Body: return "slot_body";
                case EquipSlot.Backpack: return "tab_backpack";
                default: return "slot_feet";
            }
        }

        static string StatIconName(string label)
        {
            switch (label)
            {
                case "Damage": return "stat_damage";
                case "Fire rate": return "stat_firerate";
                case "Range": return "stat_range";
                case "Armor": return "stat_armor";
                case "DPS": return "stat_damage";
                default: return null;
            }
        }

        static VisualElement Stat(string label, string value)
        {
            var e = UiKit.Div("stat");
            string iconName = StatIconName(label);
            Sprite icon = iconName != null ? UiKit.UiIcon(iconName) : null;
            if (icon != null)
                e.Add(UiKit.Icon(icon, "stat-icon"));
            e.Add(UiKit.Text(value, "stat-value"));
            e.Add(UiKit.Text(label, "stat-label"));
            return e;
        }

        void Equip(ItemDefinition item)
        {
            if (item.EquipSlot == EquipSlot.Backpack && !Ctx.State.CanSwitchBackpack(item))
            {
                Ctx.Toast("Empty your backpack first");
                return;
            }

            EquipResult result = Ctx.State.Equipment.Equip(item, Ctx.State.Storage);
            Ctx.Toast(result == EquipResult.Ok ? $"Equipped {item.DisplayName}" : Equipment.Describe(result));
        }

        void Unequip(EquipSlot slot)
        {
            if (slot == EquipSlot.Backpack && !Ctx.State.CanSwitchBackpack(null))
            {
                Ctx.Toast("Empty your backpack first");
                return;
            }

            EquipResult result = Ctx.State.Equipment.Unequip(slot, Ctx.State.Storage);
            if (result != EquipResult.Ok)
                Ctx.Toast(Equipment.Describe(result));
        }
    }
}
