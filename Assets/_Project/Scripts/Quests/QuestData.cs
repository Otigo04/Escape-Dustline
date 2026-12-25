using System;
using System.Collections.Generic;

namespace Dustline.Quests
{
    // The quest data as written in Resources/Quests/*.json (questline masterplan, section 13.1, simplified for JsonUtility:
    // plain classes and lists only, missing fields keep their defaults). Texts are English, like the rest of the game.

    // One thing a quest asks for. Which fields count depends on the kind (see QuestKinds).
    [Serializable]
    public class QuestObjective
    {
        public string kind = "";
        public int count = 1;
        // shown instead of the generated line when set
        public string text = "";
        // FETCH, HANDIN, DELIVER, PLACE, USE: the item; STATE: what is checked (tutorial, camp, built, rank)
        public string item = "";
        // DELIVER: the trader who takes the item (the giver when empty)
        public string to = "";
        // only raids on these maps count (empty = any map)
        public List<string> maps = new List<string>();
        // VISIT, PLACE, SEARCH, KILL, STREAK, RAIDS: a place from the pack's places (KILL: kills inside it, EXTRACT: the exit)
        public string place = "";
        // FETCH: where the item lies, one piece per place; SEARCH: a container in any one of them counts
        public List<string> places = new List<string>();
        // KILL: any, raider, scavenger, elite; BOSS: the boss id (scrap_warlord, block_captain, the_foreman, the_dynamo, the_compactor, the_reaper, the_switchman, the_poacher, the_powderman, the_bullnuss, paulingo, the_dschungelmungel, the_lampman) or any
        public string target = "";
        // KILL and BOSS: night, day, pistol, rifle, energy, weapon:<item id>, dist:<meters>, buff:<item id> (its effect runs)
        // Harvest Fields: in_wheat (the player stands in tall crop), storm (the dust storm runs), ring_stands (BOSS: at least a
        // third of the wheat around the threshing floor is left); in_wheat and storm for VISIT too, storm for SEARCH
        // Tungelheim Depot: on_train (the player rides a moving wagon; VISIT and SEARCH too), the_415 (EXTRACT: left with that train)
        // Blackpine Forest: on_sled (the player rides the sled; VISIT too), last_gondola (EXTRACT: left with the cabin)
        // Kestrel Quarry: on_ropeway (the player rides a bucket; VISIT too), blasts:<n> (at least n ways are blasted open at that
        // moment, for EXTRACT at the end of the raid; not for SEARCH)
        // Old Tungelheim: on_roof (the player stands on a roof; VISIT and SEARCH too), bell_rings (the town clock strikes at that
        // moment; VISIT too), bells:<n> (it has struck at least n times; EXTRACT too, not SEARCH), rode_tram (EXTRACT: rode the
        // last tram in that raid)
        // Checkpoint Zero, for EXTRACT, RAIDS and STREAK: visa (stamped in that raid), rode_belt (through the scanner on the
        // luggage belt), alarm (it rang), no_alarm (it never did), crossed_line (over the white line); for KILL: wall_gun (from
        // one of the heavy guns on the wall)
        // Rust Harbor: on_boat (the player sits in a boat; KILL and VISIT); for KILL: harpoon (from a manned harpoon), drowned
        // (washed into the harbor), fish_net (under a net full of fish); for EXTRACT, RAIDS and STREAK: tank_burst (the great
        // tank broke in that raid), lamp_lit (the lighthouse was lit), landed:<id> (got out of the boat there, HarborPlan.Landings)
        // these and VISIT, SEARCH, EXTRACT, RAIDS, STREAK: wear:<item id>, all of them at once; the raid kinds know night and day too
        public List<string> cond = new List<string>();
        // VISIT: seconds to stay inside the place (not with an action, that always takes QuestActions.Seconds)
        public float hold;
        // VISIT: work to do there with a button instead of only being there (a word of QuestActions: read, hack ...), and on what
        // ("the terminal"; empty = the place itself). PLACE always has a button, here another word for it (hang, light ...).
        public string action = "";
        public string thing = "";
        // STREAK and RAIDS: kills a raid needs to count (with target and place as for KILL)
        public int min_kills;
        // SEARCH: kind of container (a ContainerDefinition id part like WeaponCase, MedicalBox) or "body"
        public string container = "";
        // FETCH: seconds after the pickup until the item is spoiled (0 = never)
        public int spoil;

        // The player has to press a button and do something, being there is not enough.
        public bool ByHand => kind == QuestKinds.Place || kind == QuestKinds.Visit && !string.IsNullOrEmpty(action);
    }

    [Serializable]
    public class QuestItemCount
    {
        public string item = "";
        public int count = 1;
    }

    // A barter or coin deal of a trader that opens before its rank (masterplan 4.3, DEAL).
    [Serializable]
    public class QuestDeal
    {
        public string trader = "";
        public string item = "";
    }

    [Serializable]
    public class QuestReward
    {
        public int coins;
        public int crystals;
        // S, M, L, XL or Boss (masterplan 4.3); xp adds on top
        public string xp_tier = "";
        public int xp;
        public List<QuestItemCount> items = new List<QuestItemCount>();
        public string title = "";
        public string cosmetic = "";
        public List<string> flags = new List<string>();
        public List<QuestDeal> deals = new List<QuestDeal>();

        public bool IsEmpty => coins <= 0 && crystals <= 0 && Xp <= 0 && items.Count == 0 && string.IsNullOrEmpty(title) &&
                               string.IsNullOrEmpty(cosmetic) && flags.Count == 0 && deals.Count == 0;

        public int Xp => QuestKinds.TierXp(xp_tier) + Math.Max(0, xp);
    }

    // One option of a decision (CHOICE): its own text, extra objectives, reward and flags.
    [Serializable]
    public class QuestChoice
    {
        public string id = "";
        public string label = "";
        public string reply = "";
        public List<QuestObjective> objectives = new List<QuestObjective>();
        public QuestReward reward = new QuestReward();
        public string turnin = "";
    }

    // A text that replaces the turn-in line when a world flag is set (masterplan 4.5, requires_flag for dialog only).
    [Serializable]
    public class QuestLine
    {
        public string flag = "";
        public string text = "";
    }

    // A story one person tells quest by quest (quests.lines.json): a finished step opens the next one. The order here is the
    // link, QuestPack.Merge writes it into "after"; only a wait for a quest of another line stands in the quest itself.
    [Serializable]
    public class Storyline
    {
        public string id = "";
        public string giver = "";
        public string name = "";
        public List<string> quests = new List<string>();
    }

    [Serializable]
    public class QuestDef
    {
        public string id = "";
        // trader stock id, or "mara" for the main story
        public string giver = "";
        public int chapter;
        public int act;
        public string name = "";
        // what the masterplan calls it (HANDIN, FETCH, MULTI ...), for the list
        public string type = "";
        // rank of the giver it opens with (0 = the chapter)
        public int rank;
        public List<string> after = new List<string>();
        public int level;
        // the maps it needs; a map that is not in the game yet hides the quest ([IND])
        public List<string> maps = new List<string>();
        public bool secret;
        // accepted and paid on its own (story steps the tutorial already covers)
        public bool auto;
        // all objectives have to be done in one raid, within raid_minutes (0 = any time)
        public bool one_raid;
        public int raid_minutes;
        // the finale of a line: may ask for goods the giver sells (masterplan 14.1)
        public bool final;
        public string offer = "";
        public string turnin = "";
        public List<QuestLine> turnin_if = new List<QuestLine>();
        public List<QuestObjective> objectives = new List<QuestObjective>();
        public List<QuestChoice> choices = new List<QuestChoice>();
        // handed out on accept (masterplan 4.4: a new one from the trader if it is lost)
        public List<QuestItemCount> issue = new List<QuestItemCount>();
        public QuestReward reward = new QuestReward();

        public int Rank => rank > 0 ? rank : Math.Max(1, chapter);
        public bool IsStory => giver == QuestKinds.Mara;

        public QuestChoice Choice(string choiceId)
        {
            foreach (QuestChoice c in choices)
                if (c.id == choiceId)
                    return c;
            return null;
        }

        // The objectives that count: the quest's own and those of the picked option.
        public List<QuestObjective> Objectives(string choiceId)
        {
            QuestChoice c = string.IsNullOrEmpty(choiceId) ? null : Choice(choiceId);
            if (c == null || c.objectives.Count == 0)
                return objectives;
            var all = new List<QuestObjective>(objectives);
            all.AddRange(c.objectives);
            return all;
        }
    }

    // A spot on a map that quests point at: a circle (r) or a rectangle (w x d) around x, z.
    [Serializable]
    public class QuestPlace
    {
        public string id = "";
        public string map = "";
        public string name = "";
        public float x;
        public float z;
        public float r = 4f;
        public float w;
        public float d;
        // the storey on a map with upper floors (0, 1, 2); -1 = any
        public int floor = -1;

        // the height of the place's floor
        public float Height => floor > 0 ? floor * World.Storeys.Height : 0f;

        // Is a character with its feet at this height on the storey of the place? Always on flat maps.
        public bool OnFloor(float feetY) => floor < 0 || !World.Storeys.Active || World.Storeys.FloorOf(feetY) == floor;

        public bool Contains(float px, float pz)
        {
            if (w > 0f && d > 0f)
                return Math.Abs(px - x) <= w * 0.5f && Math.Abs(pz - z) <= d * 0.5f;
            float dx = px - x, dz = pz - z;
            return dx * dx + dz * dz <= r * r;
        }
    }

    public static class QuestKinds
    {
        public const string Mara = "mara";

        public const string Kill = "KILL";
        public const string Boss = "BOSS";
        public const string Extract = "EXTRACT";
        public const string Search = "SEARCH";
        public const string Fetch = "FETCH";
        public const string HandIn = "HANDIN";
        public const string Deliver = "DELIVER";
        public const string Visit = "VISIT";
        public const string Place = "PLACE";
        public const string Streak = "STREAK";
        public const string Raids = "RAIDS";
        public const string Heal = "HEAL";
        // uses a supply in raids (food, medicine, a stim); counts like HEAL, whatever the end of the raid
        public const string Use = "USE";
        public const string State = "STATE";

        public static readonly string[] All = { Kill, Boss, Extract, Search, Fetch, HandIn, Deliver, Visit, Place, Streak, Raids, Heal, Use, State };

        // counted in raids (the rest is read from the camp or done at a trader)
        public static bool InRaid(string kind) =>
            kind == Kill || kind == Boss || kind == Extract || kind == Search || kind == Fetch || kind == Visit || kind == Place ||
            kind == Streak || kind == Raids || kind == Heal || kind == Use;

        // read from the state every time, never stored: goods in storage, ranks, buildings, the tutorial
        public static bool Live(string kind) => kind == HandIn || kind == State;

        // Harvest Fields only: noted by the QuestRaidDirector at that very moment
        public const string InWheat = "in_wheat";
        public const string Storm = "storm";
        public const string RingStands = "ring_stands";

        // Tungelheim Depot only: riding a moving train, and leaving with the 4:15
        public const string OnTrain = "on_train";
        public const string The415 = "the_415";

        // Blackpine Forest only: riding the sled, and leaving with the gondola
        public const string OnSled = "on_sled";
        public const string LastGondola = "last_gondola";

        // Kestrel Quarry only: riding a bucket of the ropeway, and how many ways are blasted open ("blasts:2")
        public const string OnRopeway = "on_ropeway";
        public const string Blasts = "blasts:";

        // The ways a condition like "blasts:2" asks for, 0 if it is another condition or no number of 1 to 4.
        public static int BlastsOf(string cond) =>
            cond.StartsWith(Blasts, StringComparison.Ordinal) && int.TryParse(cond.Substring(Blasts.Length), out int n) && n >= 1 && n <= 4 ? n : 0;

        // Are as many ways open as the conditions ask for?
        public static bool BlastsReached(List<string> conds, int opened)
        {
            foreach (string c in conds)
                if (BlastsOf(c) > opened)
                    return false;
            return true;
        }

        // Old Tungelheim only: standing on a roof, the stroke of the town clock, how often it has struck ("bells:2"), and a ride on
        // the last tram
        public const string OnRoof = "on_roof";
        public const string BellRings = "bell_rings";
        public const string Bells = "bells:";
        public const string RodeTram = "rode_tram";
        // more strokes do not fit into a raid (OldTownPlan.FirstBell, BellEvery)
        public const int MostBells = 5;

        // The strokes a condition like "bells:2" asks for, 0 if it is another condition or no number of 1 to MostBells.
        public static int BellsOf(string cond) =>
            cond.StartsWith(Bells, StringComparison.Ordinal) && int.TryParse(cond.Substring(Bells.Length), out int n) && n >= 1 && n <= MostBells ? n : 0;

        // Has the clock struck as often as the conditions ask for?
        public static bool BellsReached(List<string> conds, int heard)
        {
            foreach (string c in conds)
                if (BellsOf(c) > heard)
                    return false;
            return true;
        }

        // Checkpoint Zero only: what the player did at any time in that raid, counted when he extracts, and the heavy guns
        public const string Visa = "visa";
        public const string RodeBelt = "rode_belt";
        public const string Alarm = "alarm";
        public const string NoAlarm = "no_alarm";
        public const string CrossedLine = "crossed_line";
        public const string WallGun = "wall_gun";

        // Rust Harbor only: how an enemy fell, and what happened at any time in that raid
        public const string OnBoat = "on_boat";
        public const string Harpoon = "harpoon";
        public const string Drowned = "drowned";
        public const string FishNet = "fish_net";
        public const string TankBurst = "tank_burst";
        public const string LampLit = "lamp_lit";
        public const string Landed = "landed:";

        // The landing a condition like "landed:barge" asks for, null if it is another condition or no landing of the harbor.
        public static string LandingOf(string cond)
        {
            if (!cond.StartsWith(Landed, StringComparison.Ordinal))
                return null;
            string id = cond.Substring(Landed.Length);
            return Array.Exists(Raid.HarborPlan.Landings, l => l.Id == id) ? id : null;
        }

        public static readonly string[] Conditions = { "night", "day", "pistol", "rifle", "energy", InWheat, Storm, RingStands, OnTrain, The415, OnSled, LastGondola, OnRopeway, OnRoof, BellRings, RodeTram,
            Visa, RodeBelt, Alarm, NoAlarm, CrossedLine, WallGun,
            OnBoat, Harpoon, Drowned, FishNet, TankBurst, LampLit };
        // conditions that name an item: the weapon in hand, a worn piece of gear, a supply whose effect runs
        public const string Weapon = "weapon:";
        public const string Wear = "wear:";
        public const string Buff = "buff:";

        // The item id of a condition like "wear:gas_mask", null if it names none.
        public static string ConditionItem(string cond)
        {
            foreach (string prefix in new[] { Weapon, Wear, Buff })
                if (cond.StartsWith(prefix, StringComparison.Ordinal))
                    return cond.Substring(prefix.Length);
            return null;
        }

        // Whether an objective of this kind looks at the condition at all.
        public static bool Heeds(string kind, string cond)
        {
            if (cond == RingStands)
                return kind == Boss;
            if (cond == The415 || cond == LastGondola || cond == RodeTram)
                return kind == Extract;
            if (cond == Visa || cond == RodeBelt || cond == Alarm || cond == NoAlarm || cond == CrossedLine ||
                cond == TankBurst || cond == LampLit || cond.StartsWith(Landed, StringComparison.Ordinal))
                return kind == Extract || kind == Streak || kind == Raids;
            if (cond == WallGun || cond == Harpoon || cond == Drowned || cond == FishNet)
                return kind == Kill || kind == Streak || kind == Raids;
            if (cond.StartsWith(Blasts, StringComparison.Ordinal) || cond.StartsWith(Bells, StringComparison.Ordinal))
                return kind == Kill || kind == Boss || kind == Visit || kind == Extract || kind == Streak || kind == Raids;
            if (cond == OnSled || cond == OnRopeway || cond == OnBoat)
                return kind == Kill || kind == Visit || kind == Streak || kind == Raids;
            if (cond == BellRings)
                return kind == Kill || kind == Boss || kind == Visit || kind == Streak || kind == Raids;
            if (cond == OnTrain || cond == OnRoof)
                return kind == Kill || kind == Visit || kind == Search || kind == Streak || kind == Raids;
            if (kind == Kill || kind == Boss)
                return true;
            if (cond == Storm && (kind == Visit || kind == Search) || cond == InWheat && kind == Visit)
                return true;
            bool raid = cond == "night" || cond == "day" || cond.StartsWith(Wear, StringComparison.Ordinal);
            if (kind == Streak || kind == Raids)
                return raid || !cond.StartsWith(Buff, StringComparison.Ordinal);
            return raid && (kind == Visit || kind == Search || kind == Extract);
        }

        public static readonly string[] Targets = { "", "any", "raider", "scavenger", "elite" };
        public static readonly string[] Bosses = { "", "any", "scrap_warlord", "block_captain", "the_foreman", "the_dynamo", "the_compactor", "the_reaper", "the_switchman", "the_poacher", "the_powderman", "the_bullnuss", "paulingo", "the_dschungelmungel", "the_lampman" };
        public static readonly string[] States = { "tutorial", "camp", "built", "rank2" };
        public static readonly string[] Givers = { "quartermaster", "weapon_dealer", "armor_dealer", "scrap_dealer", Mara };

        // XP steps of the masterplan (4.3). A quarter of what they were up to 0.6.2: quests gave 70 % of all XP, now it is about
        // a third (feedback 0.6.1, level 8 after some 20 good raids).
        public static int TierXp(string tier)
        {
            switch (tier)
            {
                case "S": return 50;
                case "M": return 100;
                case "L": return 225;
                case "XL": return 500;
                case "Boss": return 1000;
                default: return 0;
            }
        }

        public static bool KnownTier(string tier) => string.IsNullOrEmpty(tier) || TierXp(tier) > 0;

        // the trader's name on screen
        public static string GiverName(string giver)
        {
            switch (giver)
            {
                case "quartermaster": return "Quartermaster";
                case "weapon_dealer": return "Weapon Dealer";
                case "armor_dealer": return "Armor Dealer";
                case "scrap_dealer": return "Scrap Dealer";
                case Mara: return "Mara";
                default: return giver;
            }
        }
    }
}
