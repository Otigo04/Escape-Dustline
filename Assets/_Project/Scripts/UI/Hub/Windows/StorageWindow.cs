using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Raid;
using Dustline.Save;

namespace Dustline.UI
{
    // The storage, as a grid like the backpack (Tarkov style): the backpack and what is worn on the left, the storage on the
    // right, swiped sideways. Items sit where you put them. Works on the real grids, so every move is saved.
    public sealed class StorageWindow : InventoryWindow
    {
        public StorageWindow(HubContext ctx) : base("Storage", ctx.State.Backpack, ctx.State.Storage, "Storage")
        {
            GameState state = ctx.State;
            Pauses = false;
            OtherScrolls = true;
            TakeAllLabel = null;
            PutAllLabel = "Store loot";
            CanSortOther = true;
            MoveToOtherLabel = "Store";
            MoveToMineLabel = "Take";
            Gear = state.Equipment;
            Equip = entry => RaidGear.Equip(state.Equipment, state.Backpack, state.Storage, entry);
            TakeOff = slot => RaidGear.TakeOff(state.Equipment, state.Backpack, state.Storage, slot);
            Safe = state.SafeBox;
        }

        // Several stacks of one item become one row.
        public static List<ItemStack> Group(List<ItemStack> stacks)
        {
            var rows = new List<ItemStack>();
            var indexOf = new Dictionary<ItemDefinition, int>();
            foreach (ItemStack stack in stacks)
            {
                if (indexOf.TryGetValue(stack.Item, out int index))
                {
                    ItemStack e = rows[index];
                    e.Count += stack.Count;
                    rows[index] = e;
                }
                else
                {
                    indexOf[stack.Item] = rows.Count;
                    rows.Add(new ItemStack(stack.Item, stack.Count));
                }
            }

            return rows;
        }

        internal static string SlotIconName(EquipSlot slot)
        {
            switch (slot)
            {
                case EquipSlot.Weapon: return "slot_weapon";
                case EquipSlot.Head: return "slot_head";
                case EquipSlot.Body: return "slot_body";
                case EquipSlot.Backpack: return "tab_backpack";
                default: return "slot_feet";
            }
        }
    }
}
