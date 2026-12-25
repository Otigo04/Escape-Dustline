using System.Collections.Generic;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Raid
{
    // A locked room of a map and the key that opens it. One key, one room.
    public sealed class LockedRoom
    {
        // RaidMap.Id
        public string Map;
        // item id of the key, also the name of the lock
        public string Key;
        public string KeyName;
        // in the description of the key: "Opens <Place>, <map>."
        public string Place;
        // one more line about the key
        public string About;
        // of the key, and how good the room is
        public Rarity Rarity;
        // the building in the layout of the map; null = a hut of our own (Huts)
        public string Building;
        // a room of this building that can be locked is taken instead of the whole house (HouseRooms.Lockable)
        public bool InnerRoom;
        // one of several locked rooms of this building (SignalLayout.LockRooms); null = as above
        public string Room;
        // where the hut may stand, the first free place is taken. x, z and the side its door looks to (0 = +z)
        public Vector3[] Huts;
        // coins for the key; who sells it from which loyalty level on (null = nobody)
        public int Sell, Buy;
        public string Dealer;
        public int DealerLevel;
        // a quest gives one as well
        public bool FromQuest;

        public bool IsHut => Building == null;
    }

    // All keys and locked rooms (Orhan: "schluessel die man dabei haben muss um bestimmte tueren und raeume zu oeffnen").
    // The keys are found in the crates, on the raiders and on the boss of their own map (KeyDrops). KeyPlanTests checks that no
    // exit, quest place, squad or start lies behind a lock.
    // Read by the runtime (KeyDirector), by Dustline > Build Keys (the item assets) and by tools/economy/sim/keys.js, so keep
    // Map, Key, Rarity and Building of a room in this order.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class KeyPlan
    {
        static Vector3 H(float x, float z, float yaw) => new Vector3(x, yaw, z);

        public static readonly LockedRoom[] Rooms =
        {
            // ----- Valeria: the first one is easy, beginners learn it there -----
            new LockedRoom { Map = "valeria", Key = "valeria_store_key", Rarity = Rarity.Common, Building = "store", KeyName = "Village Store Key", InnerRoom = true,
                Place = "the village store by the square", About = "The shopkeeper left in a hurry. He did lock up.",
                Sell = 10, Buy = 250, Dealer = "ScrapDealer", DealerLevel = 1 },
            new LockedRoom { Map = "valeria", Key = "valeria_barn_key", Rarity = Rarity.Uncommon, Building = "machine_barn", KeyName = "Barn Key",
                Place = "the machine barn at the farmstead", About = "Rusty, with a wooden tag. Smells of diesel.",
                Sell = 20, Buy = 500, Dealer = "ScrapDealer", DealerLevel = 2, FromQuest = true },
            new LockedRoom { Map = "valeria", Key = "valeria_chapel_key", Rarity = Rarity.Common, KeyName = "Chapel Key",
                Place = "the sexton's shed behind the chapel", About = "Brass, polished by a hundred years of pockets.",
                Sell = 10, FromQuest = true, Huts = new[] { H(-34f, -15f, 180f), H(-45f, -16f, 180f) } },

            // ----- Suburbs -----
            new LockedRoom { Map = "suburbs", Key = "suburbs_office_key", Rarity = Rarity.Uncommon, Building = "m02", KeyName = "Corner Shop Key", InnerRoom = true,
                Place = "the corner shop on Linden Allee", About = "The till is empty. The back shelf is not.",
                Sell = 25, Buy = 550, Dealer = "ScrapDealer", DealerLevel = 2 },
            new LockedRoom { Map = "suburbs", Key = "suburbs_pharmacy_key", Rarity = Rarity.Rare, Building = "m03", KeyName = "Pharmacy Key", InnerRoom = true,
                Place = "the pharmacy on Linden Allee", About = "Green tag, white cross. Somebody else wants it too.",
                Sell = 60, FromQuest = true },
            new LockedRoom { Map = "suburbs", Key = "villa_safe_code", Rarity = Rarity.Epic, Building = "villa_2", KeyName = "Villa Door Code",
                Place = "the north villa on Sunset Heights", About = "Six digits on a wet note. The lock forgets it after a while.",
                Sell = 170 },

            // ----- Harvest Fields -----
            new LockedRoom { Map = "fields", Key = "fields_workshop_key", Rarity = Rarity.Uncommon, Building = "workshop", KeyName = "Workshop Key",
                Place = "the workshop of the homestead", About = "Oil in every tooth of it.",
                Sell = 30, Buy = 650, Dealer = "ScrapDealer", DealerLevel = 3 },
            new LockedRoom { Map = "fields", Key = "fields_flight_key", Rarity = Rarity.Rare, Building = "flight_office", KeyName = "Flight Office Key",
                Place = "the office at the airstrip", About = "The tag says: only for pilots.",
                Sell = 70 },

            // ----- Industrial Zone -----
            new LockedRoom { Map = "industrial", Key = "industrial_locker_key", Rarity = Rarity.Uncommon, Building = "wh_office", KeyName = "Warehouse Key",
                Place = "the warehouse office in the south", About = "Number 44, stamped on a brass disc.",
                Sell = 40, Buy = 750, Dealer = "ScrapDealer", DealerLevel = 3 },
            new LockedRoom { Map = "industrial", Key = "control_keycard", Rarity = Rarity.Rare, Building = "switchgear", KeyName = "Switchgear Keycard",
                Place = "the switchgear house at the power plant", About = "Cracked, but the stripe still talks to the door.",
                Sell = 65, FromQuest = true },
            new LockedRoom { Map = "industrial", Key = "industrial_scrap_key", Rarity = Rarity.Epic, Building = "scrap_office", KeyName = "Scrapyard Key",
                Place = "the scrapyard office", About = "The foreman counts his keys every evening. This one is missing.",
                Sell = 170 },

            // ----- Rail Depot -----
            new LockedRoom { Map = "depot", Key = "depot_keeper_key", Rarity = Rarity.Uncommon, Building = "keeper_house", KeyName = "Keeper's Key",
                Place = "the keeper's house by the goods shed", About = "Worn thin on one side. Forty years of the same door.",
                Sell = 45, Buy = 800, Dealer = "ScrapDealer", DealerLevel = 4 },
            new LockedRoom { Map = "depot", Key = "depot_post_key", Rarity = Rarity.Rare, Building = "post_office", KeyName = "Post Office Key", InnerRoom = true,
                Place = "the post office on the town square", About = "Parcels nobody ever came for.",
                Sell = 80 },

            // ----- Kestrel Quarry -----
            new LockedRoom { Map = "quarry", Key = "quarry_powder_key", Rarity = Rarity.Rare, KeyName = "Powder Store Key",
                Place = "the powder store on the east rim", About = "No open flames. It says so on both sides.",
                Sell = 90, Huts = new[] { H(60.6f, 38.6f, 180f), H(80.6f, 40.9f, 180f) } },
            new LockedRoom { Map = "quarry", Key = "quarry_pay_key", Rarity = Rarity.Epic, KeyName = "Paymaster's Key",
                Place = "the paymaster's hut north of the crusher", About = "Wages for ninety men. Nobody came to collect.",
                Sell = 190, Huts = new[] { H(57.6f, -35.6f, 180f), H(36.9f, -10.1f, 180f) } },

            // ----- Rust Harbor -----
            new LockedRoom { Map = "harbor", Key = "harbor_stilt_key", Rarity = Rarity.Uncommon, Building = "stilt_10", KeyName = "Stilt House Key",
                Place = "the last house of the stilt village", About = "On a cork, so it floats.",
                Sell = 50, Buy = 900, Dealer = "ScrapDealer", DealerLevel = 4 },
            new LockedRoom { Map = "harbor", Key = "harbor_office_key", Rarity = Rarity.Rare, Building = "port_office", KeyName = "Port Office Key",
                Place = "the port office on Anchor Street", About = "The harbour master had two. The other one is in the lagoon.",
                Sell = 100 },
            new LockedRoom { Map = "harbor", Key = "harbor_pawn_key", Rarity = Rarity.Epic, Building = "pawn", KeyName = "Pawnshop Key",
                Place = "the pawnshop on Anchor Street", About = "Everything in there belongs to someone. Once.",
                Sell = 200 },

            // ----- Old Tungelheim -----
            new LockedRoom { Map = "oldtown", Key = "oldtown_archive_key", Rarity = Rarity.Rare, KeyName = "Archive Key",
                Place = "the town archive south of the tram street", About = "The clerk wrote down everything. Even where he hid it.",
                Sell = 110, Huts = new[] { H(-1.9f, -44.6f, 180f), H(23.9f, -51.1f, 180f) } },
            new LockedRoom { Map = "oldtown", Key = "oldtown_mint_key", Rarity = Rarity.Epic, KeyName = "Mint Key",
                Place = "the old mint at the south wall", About = "Older than the clock, and it still turns.",
                Sell = 220, Huts = new[] { H(30.6f, -74.6f, 180f), H(-75.4f, -44.1f, 180f) } },

            // ----- Blackpine Forest -----
            new LockedRoom { Map = "forest", Key = "forest_ski_key", Rarity = Rarity.Rare, Building = "ski_rental", KeyName = "Ski Rental Key",
                Place = "the ski rental at the gondola", About = "Closed for the season, says the tag. Which one it does not say.",
                Sell = 110 },
            new LockedRoom { Map = "forest", Key = "forest_cache_key", Rarity = Rarity.Epic, KeyName = "Poacher's Key",
                Place = "the Poacher's store in the north", About = "Tied to a wolf's tooth.",
                Sell = 240, Huts = new[] { H(23.9f, 77.4f, 180f), H(40.1f, 30.6f, 180f) } },

            // ----- Hollow Mine -----
            new LockedRoom { Map = "mine", Key = "mine_powder_key", Rarity = Rarity.Rare, Building = "powder_store", KeyName = "Blasting Store Key",
                Place = "the powder store behind the bone gallery", About = "Bronze, so it makes no sparks. Somebody thought about this.",
                Sell = 120, FromQuest = true },
            new LockedRoom { Map = "mine", Key = "mine_lamp_key", Rarity = Rarity.Epic, KeyName = "Lamp Master's Key",
                Place = "the lamp master's office in the lamp room", About = "On the tag, in small neat letters: please knock. O. Hale.",
                Sell = 250, Huts = new[] { H(-61f, -49f, 180f), H(-53f, -42.5f, 180f) } },

            // ----- Checkpoint Zero -----
            new LockedRoom { Map = "checkpoint", Key = "checkpoint_hotel_key", Rarity = Rarity.Rare, Building = "caravan_hotel", KeyName = "Caravan Hotel Key",
                Place = "the caravan hotel in the long queue", About = "Room 1 of 1. Breakfast not included.",
                Sell = 120 },
            new LockedRoom { Map = "checkpoint", Key = "checkpoint_exchange_key", Rarity = Rarity.Epic, Building = "exchange", KeyName = "Exchange Key",
                Place = "the exchange at the inspection", About = "Buying, selling, never open.",
                Sell = 260 },
            new LockedRoom { Map = "checkpoint", Key = "checkpoint_bunker_card", Rarity = Rarity.Legendary, Building = "bunker", KeyName = "Bunker Keycard",
                Place = "the bunker on the poppy strip", About = "Black, warm to the touch. Three doors and it burns out.",
                Sell = 500 },

            // ----- Signal Mountain: many rooms, often several in one house. A key lies near its door, and says where that is -----
            new LockedRoom { Map = "signal", Key = "signal_newsroom_key", Rarity = Rarity.Rare, Building = "broadcasting", Room = "newsroom_safe", KeyName = "Newsroom Safe Key",
                Place = "the safe room behind the newsroom, first floor of the Broadcasting House", About = "Stories they were told not to read out.",
                Sell = 130 },
            new LockedRoom { Map = "signal", Key = "signal_director_key", Rarity = Rarity.Epic, Building = "broadcasting", Room = "director", KeyName = "Director's Key",
                Place = "the director's office, second floor of the Broadcasting House", About = "Heavy, like the silence after he had come in.",
                Sell = 270 },
            new LockedRoom { Map = "signal", Key = "signal_vault_key", Rarity = Rarity.Legendary, Building = "broadcasting", Room = "record_vault", KeyName = "Record Vault Key",
                Place = "the record vault, second floor of the Broadcasting House", About = "Every voice of the country, and the only copy of the last one.",
                Sell = 550 },
            new LockedRoom { Map = "signal", Key = "signal_kitchen_key", Rarity = Rarity.Uncommon, Building = "hotel", Room = "kitchen_store", KeyName = "Kitchen Store Key",
                Place = "the store behind the kitchen, ground floor of Hotel Longwave", About = "The cook counted the jars every night.",
                Sell = 60 },
            new LockedRoom { Map = "signal", Key = "signal_hotel_safe_key", Rarity = Rarity.Rare, Building = "hotel", Room = "hotel_safe", KeyName = "Hotel Safe Key",
                Place = "the safe room behind the reception, ground floor of Hotel Longwave", About = "For the valuables of our guests. They left in a hurry.",
                Sell = 130 },
            new LockedRoom { Map = "signal", Key = "signal_room_207_key", Rarity = Rarity.Epic, Building = "hotel", Room = "room_207", KeyName = "Key to Room 207",
                Place = "room 207, second floor of Hotel Longwave", About = "Please do not disturb. The guest is listening.",
                Sell = 270 },
        };

        public static LockedRoom Of(string key)
        {
            foreach (LockedRoom room in Rooms)
                if (room.Key == key)
                    return room;
            return null;
        }

        public static IEnumerable<LockedRoom> On(string map)
        {
            foreach (LockedRoom room in Rooms)
                if (room.Map == map)
                    yield return room;
        }

        // "Opens the pharmacy on Linden Allee, Tungelheim Suburbs. 15 uses. Green tag, ..."
        public static string Description(LockedRoom room)
        {
            RaidMap map = RaidMaps.Get(room.Map);
            return $"Opens {room.Place}, {(map != null ? map.Name : room.Map)}. {KeyRing.UsesOf(room.Rarity)} uses. {room.About}";
        }

        // ----- what lies behind the door -----

        // The containers (Prefabs/Containers/Container_*) the director puts into the room, on top of what stands there already.
        // All of them are filled as LootSource.Locked and hold a little more from the tier table of the room.
        // On the richest maps the last one is left out, their crates are worth twice as much (tools/economy/sim/keys.js).
        public static List<string> Strongboxes(LockedRoom room)
        {
            var list = new List<string>(room.Rarity == Rarity.Common ? common : room.Rarity == Rarity.Uncommon ? uncommon
                : room.Rarity == Rarity.Rare ? rare : room.Rarity == Rarity.Epic ? epic : legendary);
            if (LevelOf(room) >= RichFrom)
                list.RemoveAt(list.Count - 1);
            return list;
        }

        public const int RichFrom = 6;

        static readonly string[] common = { "SupplyCrate", "AmmoCan" }, uncommon = { "WeaponCase", "MedicalBox" }, rare = { "ArmoredCrate", "WeaponCase", "Toolbox" };
        static readonly string[] epic = { "ArmoredCrate", "PayrollSafe", "WeaponCase" }, legendary = { "PayrollSafe", "ArmoredCrate", "WeaponCase" };

        // Loot_Tier<n>, and how many pieces of it each strongbox holds on top of its own roll. Tier 3 begins at Epic: the maps
        // that hardly have any turned nearly all of it into material, and a rare key gave less than an uncommon one.
        public static int Tier(LockedRoom room) => room.Rarity <= Rarity.Uncommon || LevelOf(room) < EpicFrom ? 2 : 3;
        // (a hut has nothing but its strongboxes)
        public static int Extra(LockedRoom room) => room.Rarity >= Rarity.Legendary || room.Rarity == Rarity.Epic && room.IsHut ? 2 : 1;

        // The prize: one piece of this rarity lies in every locked room for sure, on top of the rolls (tester: "better loot in
        // rooms one only gets into with a key"). Epic only from the maps of level 14 on (EpicFrom is a loot level) and only for
        // the rarer keys; the plain keys of the richest maps give it too, rare things lie in every crate there.
        public static Rarity Prize(LockedRoom room)
        {
            int level = LevelOf(room);
            return level >= RichFrom || level >= EpicFrom && room.Rarity >= Rarity.Epic ? Rarity.Epic : Rarity.Rare;
        }

        public const int EpicFrom = 4;

        // Common keys are bought for little on the first day: their prize is something to sell or to swap, never gear.
        public static bool PrizeMayBeGear(LockedRoom room) => room.Rarity > Rarity.Common;

        // One entry of the tier tables, by weight; null when they hold nothing that fits. roll from 0 to 1.
        public static ItemDefinition PickPrize(LockedRoom room, IEnumerable<LootTable> tables, float roll)
        {
            Rarity rarity = Prize(room);
            var fitting = new List<LootEntry>();
            float total = 0f;
            foreach (LootTable table in tables)
            {
                if (table == null)
                    continue;
                foreach (LootEntry e in table.Entries)
                {
                    if (e.item == null || e.weight <= 0f || e.item.Rarity != rarity || !Economy.LootLevels.Graded(e.item)
                        || !PrizeMayBeGear(room) && (e.item.IsEquipment || e.item.Category == ItemCategory.Equipment))
                        continue;
                    fitting.Add(e);
                    total += e.weight;
                }
                // one table is enough, the next one has the same things with other weights
                if (fitting.Count > 0)
                    break;
            }
            float target = Mathf.Clamp01(roll) * total;
            foreach (LootEntry e in fitting)
                if ((target -= e.weight) < 0f)
                    return e.item;
            return fitting.Count > 0 ? fitting[fitting.Count - 1].item : null;
        }

        static int LevelOf(LockedRoom room) => Economy.LootLevels.For(RaidMaps.Get(room.Map))?.Number ?? 1;

        // ----- where a key turns up -----

        // The chance that a raid has this key somewhere on its map.
        public static float Chance(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Common: return 0.5f;
                case Rarity.Uncommon: return 0.35f;
                case Rarity.Rare: return 0.22f;
                case Rarity.Epic: return 0.12f;
                default: return 0.06f;
            }
        }

        // Who has it: the boss of the map carries the best ones, plain ones lie in crates more often than on bodies.
        public static KeyHolder Holder(Rarity rarity, bool boss, System.Random random)
        {
            double roll = random.NextDouble();
            if (rarity >= Rarity.Epic && boss && roll < 0.6)
                return KeyHolder.Boss;
            float crate = rarity <= Rarity.Uncommon ? 0.6f : 0.4f;
            return random.NextDouble() < crate ? KeyHolder.Crate : KeyHolder.Body;
        }
    }

    public enum KeyHolder { Crate, Body, Boss }
}
