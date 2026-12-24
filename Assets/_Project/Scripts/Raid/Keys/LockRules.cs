using Dustline.Loot;
using UnityEngine;

namespace Dustline.Raid
{
    // Where a key was found when the player stands at a door.
    public enum KeyPlace { None, Ring, Backpack, Safe }

    // What happens at a locked door, without Unity objects.
    public static class LockRules
    {
        // turning the key; walking off, aiming or a hit breaks it off
        public const float UnlockSeconds = 1.5f;
        // from the middle of the opening
        public const float HintWithin = 2f, BreakOffBeyond = 2.7f;
        // how far enemies hear the lock (a pistol shot is 22 m)
        public const float Noise = 7f;
        public const float SwingSeconds = 0.55f, SwingAngle = 100f;

        // The ring first, so a found key stays loot as long as an older one still opens the door.
        public static KeyPlace Find(string key, KeyRing ring, GridInventory backpack, GridInventory safe)
        {
            if (ring != null && ring.Has(key))
                return KeyPlace.Ring;
            if (EntryOf(key, backpack) != null)
                return KeyPlace.Backpack;
            return EntryOf(key, safe) != null ? KeyPlace.Safe : KeyPlace.None;
        }

        // Turns the key: one use. A key from the backpack or the safe container goes on the ring with its first use.
        public static bool Unlock(string key, KeyRing ring, GridInventory backpack, GridInventory safe)
        {
            KeyPlace place = Find(key, ring, backpack, safe);
            if (place == KeyPlace.None)
                return false;
            if (place != KeyPlace.Ring)
            {
                GridInventory grid = place == KeyPlace.Backpack ? backpack : safe;
                GridInventory.Entry entry = EntryOf(key, grid);
                ItemDefinition item = entry.Item;
                if (grid.TakeFrom(entry, 1) != 1)
                    return false;
                ring.Add(item);
            }
            return ring.Use(key);
        }

        static GridInventory.Entry EntryOf(string key, GridInventory grid)
        {
            if (grid == null)
                return null;
            for (int i = 0; i < grid.Entries.Count; i++)
            {
                GridInventory.Entry e = grid.Entries[i];
                if (!e.Hidden && KeyRing.IsKey(e.Item) && e.Item.Id == key)
                    return e;
            }
            return null;
        }

        // The two lines of the prompt.
        public static string Title(LockedRoom room, KeyPlace key) => key == KeyPlace.None ? "Locked" : room.KeyName;
        public static string Action(LockedRoom room, KeyPlace key) => key == KeyPlace.None ? "Needs " + room.KeyName : "Unlock";

        // Near enough on the ground and on the same floor.
        public static bool Near(Vector3 door, Vector3 feet, float within)
        {
            float x = door.x - feet.x, z = door.z - feet.z;
            return x * x + z * z <= within * within && Mathf.Abs(door.y - feet.y) < 1.6f;
        }
    }
}
