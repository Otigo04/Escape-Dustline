using System.Collections.Generic;

namespace Dustline.Quests
{
    // One enemy the player brought down, as the quests filter it (masterplan 4.2: map, weapon, ammo, night, distance).
    public struct KillRecord
    {
        public bool Raider;
        public bool Boss;
        // scrap_warlord, block_captain, the_foreman (see QuestRaidDirector.BossId)
        public string BossId;
        // veteran or champion
        public bool Elite;
        // the item id of the weapon in hand, and its class: pistol or rifle
        public string WeaponId;
        public string WeaponClass;
        public bool Energy;
        public float Distance;
        // item ids of the gear worn and of the supplies whose effect ran at that moment (null = none)
        public string[] Worn;
        public string[] Buffs;
        // Harvest Fields: the player stood in tall crop, the dust storm ran, the wheat ring of the boss still stood
        public bool InWheat;
        public bool Storm;
        public bool RingStands;
        // Tungelheim Depot: the player rode a moving wagon
        public bool OnTrain;
        // Blackpine Forest: the player rode the sled
        public bool OnSled;
        // Kestrel Quarry: the player rode the ropeway, and so many ways were blasted open
        public bool OnRopeway;
        public int Blasts;
        // Old Tungelheim: the player stood on a roof, the town clock was striking, and so often it had struck
        public bool OnRoof;
        public bool BellRings;
        public int Bells;
        // Checkpoint Zero: the player sat at a heavy gun on the wall walk
        public bool WallGun;
        // Rust Harbor: the player sat in a boat, the enemy fell to a manned harpoon, into the water, or under a net full of fish
        public bool OnBoat;
        public bool Harpoon;
        public bool Drowned;
        public bool FishNet;
        public float X, Z;
        // seconds into the raid
        public float Time;
    }

    // A container or body the player searched.
    public struct OpenRecord
    {
        // the container definition id (Container_WeaponCase ...)
        public string Kind;
        public bool Body;
        public string[] Worn;
        public bool Storm;
        public bool OnTrain;
        public bool OnRoof;
        public float X, Z;
        public float Time;
    }

    // A place held long enough (VISIT) or a quest item put down (PLACE: quest and objective index).
    public struct SpotRecord
    {
        public string Place;
        public string Quest;
        public int Objective;
        public string[] Worn;
        // held in tall crop, held in the dust storm, held on a moving wagon, held on the sled or the ropeway
        public bool InWheat;
        public bool Storm;
        public bool OnTrain;
        public bool OnSled;
        public bool OnRopeway;
        // held in a boat
        public bool OnBoat;
        // ways blasted open at that moment
        public int Blasts;
        // held on a roof, held while the clock struck, and the strokes until then
        public bool OnRoof;
        public bool BellRings;
        public int Bells;
        // PLACE: pieces put down at once
        public int Count;
        public float Time;
    }

    // The quest items the player had in the backpack when the raid began (handed out to be placed, or found before). Only what
    // is there beyond them was found in this raid.
    public sealed class CarriedIn
    {
        readonly Dictionary<string, int> pieces = new Dictionary<string, int>();

        public void Add(string itemId, int count) => pieces[itemId] = Of(itemId) + count;

        int Of(string itemId) => pieces.TryGetValue(itemId, out int n) ? n : 0;

        // Put down in the raid: the pieces from home go first.
        public void Placed(string itemId, int count) => pieces[itemId] = System.Math.Max(0, Of(itemId) - count);

        // How many of the pieces in the backpack are from this raid.
        public int Found(string itemId, int inBackpack) => System.Math.Max(0, inBackpack - Of(itemId));
    }

    // What one raid did for the quests. Filled by QuestRaidDirector while the raid runs, handed to QuestBook.ApplyRaid at the end.
    // Plain data, so tests build it by hand.
    public class RaidReport
    {
        public string Map = "";
        public bool Extracted;
        public bool Night;
        // length of the raid in seconds
        public float Seconds;
        public readonly List<KillRecord> Kills = new List<KillRecord>();
        public readonly List<OpenRecord> Opened = new List<OpenRecord>();
        public readonly List<SpotRecord> Visited = new List<SpotRecord>();
        public readonly List<SpotRecord> Placed = new List<SpotRecord>();
        // quest items brought out (item id, pieces); spoiled ones are left out
        public readonly Dictionary<string, int> Brought = new Dictionary<string, int>();
        public int Heals;
        // supplies used (item id, pieces)
        public readonly Dictionary<string, int> Used = new Dictionary<string, int>();
        // gear worn at the end of the raid (item ids)
        public string[] Worn;
        // where the player stood at the end (EXTRACT at a certain exit)
        public float EndX, EndZ;
        // Tungelheim Depot: the player was on board the 4:15 at the end
        public bool Left415;
        // Blackpine Forest: the player was in the cabin of the gondola at the end
        public bool LeftGondola;
        // Kestrel Quarry: ways blasted open at the end
        public int Blasts;
        // Old Tungelheim: strokes of the clock until the end, and whether the player rode the last tram
        public int Bells;
        public bool RodeTram;
        // Checkpoint Zero, at any time in the raid: a stamped visa, a ride on the luggage belt, an alarm (or none until the end),
        // and a step over the white line on the bridge
        public bool Visa;
        public bool RodeBelt;
        public bool Alarm;
        public bool NoAlarm;
        public bool CrossedLine;
        // Rust Harbor, at any time in the raid: the great tank broke, the lighthouse was lit, and the landings where the player
        // got out of the boat (HarborPlan.Landings)
        public bool TankBurst;
        public bool LampLit;
        public readonly List<string> Landed = new List<string>();

        public int BroughtOf(string itemId) => Brought.TryGetValue(itemId ?? "", out int n) ? n : 0;

        public int UsedOf(string itemId) => Used.TryGetValue(itemId ?? "", out int n) ? n : 0;

        public RaidReport Copy()
        {
            var copy = new RaidReport { Map = Map, Extracted = Extracted, Night = Night, Seconds = Seconds, Heals = Heals, Worn = Worn, EndX = EndX, EndZ = EndZ, Left415 = Left415, LeftGondola = LeftGondola, Blasts = Blasts, Bells = Bells, RodeTram = RodeTram,
                Visa = Visa, RodeBelt = RodeBelt, Alarm = Alarm, NoAlarm = NoAlarm, CrossedLine = CrossedLine, TankBurst = TankBurst, LampLit = LampLit };
            copy.Kills.AddRange(Kills);
            copy.Opened.AddRange(Opened);
            copy.Visited.AddRange(Visited);
            copy.Placed.AddRange(Placed);
            copy.Landed.AddRange(Landed);
            foreach (KeyValuePair<string, int> pair in Brought)
                copy.Brought[pair.Key] = pair.Value;
            foreach (KeyValuePair<string, int> pair in Used)
                copy.Used[pair.Key] = pair.Value;
            return copy;
        }
    }
}
