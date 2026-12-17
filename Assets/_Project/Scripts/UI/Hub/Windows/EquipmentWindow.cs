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
        static readonly EquipSlot[] Slots = { EquipSlot.Weapon, EquipSlot.Head, EquipSlot.Body, EquipSlot.Feet };

        public override string Title => "Equipment";
        public override bool Wide => true;

        public override void Build(VisualElement body)
        {
            Equipment equipment = Ctx.State.Equipment;

            var slotRow = UiKit.Div("slot-row");
            foreach (EquipSlot slot in Slots)
                slotRow.Add(CreateSlot(slot, equipment.Get(slot)));
            body.Add(slotRow);
            UiKit.PopChildren(slotRow);

            // numbers
            var stats = UiKit.Div("stats");
            WeaponDefinitionStats(equipment, stats);
            stats.Add(Stat("Armor", $"{Mathf.RoundToInt(equipment.DamageReduction * 100f)}%"));
            body.Add(stats);

            body.Add(WindowParts.Section("In storage"));
            var list = UiKit.Div("list");
            int count = 0;
            foreach (ItemStack stack in StorageWindow.Group(Ctx.State.Storage.Snapshot()))
            {
                ItemDefinition item = stack.Item;
                if (!item.IsEquipment)
                    continue;

                list.Add(WindowParts.ItemRow(item, WindowParts.StatsText(item),
                    UiKit.Text($"x{stack.Count}", "row-count"),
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
            card.Add(UiKit.Text(slot.ToString().ToUpperInvariant(), "slot-title"));

            if (item == null)
            {
                card.AddToClassList("empty");
                card.Add(UiKit.Text("Empty", "slot-empty"));
                return card;
            }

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

            float rate = w.FireInterval > 0f ? 1f / w.FireInterval : 0f;
            stats.Add(Stat("Damage", w.Damage.ToString("0")));
            stats.Add(Stat("Fire rate", $"{rate:0.0}/s"));
            stats.Add(Stat("DPS", (w.Damage * rate).ToString("0")));
            stats.Add(Stat("Range", $"{w.Range:0} m"));
        }

        static VisualElement Stat(string label, string value)
        {
            var e = UiKit.Div("stat");
            e.Add(UiKit.Text(value, "stat-value"));
            e.Add(UiKit.Text(label, "stat-label"));
            return e;
        }

        void Equip(ItemDefinition item)
        {
            EquipResult result = Ctx.State.Equipment.Equip(item, Ctx.State.Storage);
            Ctx.Toast(result == EquipResult.Ok ? $"Equipped {item.DisplayName}" : Equipment.Describe(result));
        }

        void Unequip(EquipSlot slot)
        {
            EquipResult result = Ctx.State.Equipment.Unequip(slot, Ctx.State.Storage);
            if (result != EquipResult.Ok)
                Ctx.Toast(Equipment.Describe(result));
        }
    }
}
