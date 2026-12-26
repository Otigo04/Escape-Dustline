using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Save;

namespace Dustline.Coop
{
    // Alone, whoever dies or loses the raid gets the gear from before back. With friends that would double things: put the gun
    // down, let a friend carry it out, and die. So in co-op only that comes back which the player still had on them.
    public static class CoopKeep
    {
        // Everything the player has on them right now.
        public static Dictionary<ItemDefinition, int> Pool(params IEnumerable<ItemStack>[] parts)
        {
            var pool = new Dictionary<ItemDefinition, int>();
            foreach (IEnumerable<ItemStack> part in parts)
                foreach (ItemStack stack in part)
                    if (stack.Item != null)
                        pool[stack.Item] = (pool.TryGetValue(stack.Item, out int have) ? have : 0) + stack.Count;
            return pool;
        }

        public static IEnumerable<ItemStack> Worn(Equipment gear)
        {
            foreach (KeyValuePair<EquipSlot, ItemDefinition> piece in gear.All)
                yield return new ItemStack(piece.Value, 1);
        }

        static int Take(Dictionary<ItemDefinition, int> pool, ItemDefinition item, int wanted)
        {
            if (!pool.TryGetValue(item, out int have) || have <= 0)
                return 0;
            int taken = have < wanted ? have : wanted;
            pool[item] = have - taken;
            return taken;
        }

        public static void TrimGear(GameState state, Dictionary<ItemDefinition, int> pool)
        {
            foreach (KeyValuePair<EquipSlot, ItemDefinition> piece in new List<KeyValuePair<EquipSlot, ItemDefinition>>(state.Equipment.All))
                if (Take(pool, piece.Value, 1) == 0)
                    state.Equipment.Set(piece.Key, null);
        }

        public static void Trim(GridInventory box, Dictionary<ItemDefinition, int> pool)
        {
            foreach (GridInventory.Entry e in new List<GridInventory.Entry>(box.Entries))
                box.TakeFrom(e, e.Count - Take(pool, e.Item, e.Count));
        }
    }
}
