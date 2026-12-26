using System;
using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Profile;

namespace Dustline.Save
{
    // The save file as JSON. Plain public fields, because JsonUtility only handles those.
    // Change rules: only ever add fields with sensible defaults, or bump CurrentVersion and migrate.
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        // 0 means "not set", which marks a file that is empty or not ours.
        public int version;

        public int coins;
        public int crystals;
        // older saves: stacks without a place. New saves write stash.
        public List<SavedStack> storage = new List<SavedStack>();
        // the storage grid with the place of every item
        public List<SavedCell> stash = new List<SavedCell>();
        // how wide the storage and its cases were when the places were noted. 0: up to version 0.7.0 they were six cells
        // high and grew sideways, those places mean nothing any more.
        public int storageColumns;

        // Base layout. Added after version 1 shipped to testers; a file without them just gets the start layout.
        public List<BaseBuilding.PlacedObject> placed = new List<BaseBuilding.PlacedObject>();
        public List<SavedDecoration> ownedDecorations = new List<SavedDecoration>();
        // Quarters of the camp the player has moved, and where the buildings stood before Mara tidied up (empty = nothing
        // to undo). Older files lack both: every quarter at its default place.
        public List<Hub.SavedQuarter> quarters = new List<Hub.SavedQuarter>();
        public List<BaseBuilding.PlacedObject> tidyBefore = new List<BaseBuilding.PlacedObject>();

        // Profile, equipment, cosmetics, settings. Added after the first test builds; older files get the defaults.
        public string playerName = "";
        // Profile.PlayerCode, given by the server. Older files and players without an account: empty.
        public string playerCode = "";
        public int totalXp;
        // the level curve totalXp was earned on (PlayerProfile.Curve). Older files lack it: 0, converted on load.
        public int xpCurve;
        public List<SavedEquip> equipment = new List<SavedEquip>();
        public List<string> ownedCosmetics = new List<string>();
        public Appearance appearance = new Appearance();
        public GameSettings settings = new GameSettings();
        public int lastDailyDay = -1;
        public int dailyStreak;

        // The keys the player owns (KeyRing). Older files have none, keys that lie in their grids are hung up on load.
        public List<SavedKey> keyRing = new List<SavedKey>();

        // Skills (added with the lootable containers; older files start at level 1).
        // the curve the XP of the use-based skills was earned on (PlayerSkills.Curve). Older files lack it: 0, converted on load.
        public int skillCurve;
        public int searchingXp;
        public int marksmanshipXp;
        public int reloadingXp;
        public int throwingXp;

        // What is packed in the backpack, and the statistics of the character screen.
        public List<SavedCell> backpack = new List<SavedCell>();
        public PlayerStats stats = new PlayerStats();

        // 0 = a file from before ammunition existed: the player gets a first set of supplies once.
        public int loadoutVersion;

        // Skill points spent per skill.
        public int searchingBonus;
        public int marksmanshipBonus;
        public int reloadingBonus;
        public int throwingBonus;

        // Story progress. All false in older files, so they see the tutorial and the arrival once.
        public bool tutorialDone;
        public bool arrivalSeen;
        public bool skillTipSeen;
        // The camp has asked for the name (Profile.NameIntro). Older files lack it: asked once, unless they have a name.
        public bool nameAsked;
        // the guided camp (CampScript): the open step, and up to which step Mara has explained things
        public int campStep;
        public int campTold;
        // The introduction to the quests (Quests.QuestIntro): whether a real raid (not the tutorial) has ended, and the open
        // step. Older files lack both: the raid is read from the statistics, and whoever took a quest before never sees it.
        public bool firstRaidDone;
        public int questIntro;

        // what the forges are working on
        public List<SavedCraftJob> crafting = new List<SavedCraftJob>();
        // places in the forge queues that were unlocked. Older files lack it: only the free ones.
        public int craftPlaces;
        public List<Trading.TraderProgress> traders = new List<Trading.TraderProgress>();

        // Ids of the boss trophies that dropped at least once. Older files lack it: no trophy has dropped yet.
        public List<string> trophiesDropped = new List<string>();
        // Ids of the trophies brought home, for the wall in the camp. Older files lack trophyWall: all that dropped hang there.
        public bool trophyWall;
        public List<string> trophiesHome = new List<string>();
        // Contract raids: the best heat per map, and this week's wanted boss. Older files lack both.
        public List<Raid.SavedHeat> heat = new List<Raid.SavedHeat>();
        public Raid.SavedWanted wanted = new Raid.SavedWanted();

        // The weather of the region (Raid.WeatherPlan). Older files lack it: sun.
        public Raid.SavedWeather weather = new Raid.SavedWeather();

        // The safe container with the place of every item (T5). Older files lack it: it starts empty.
        public List<SavedCell> safeBox = new List<SavedCell>();
        // How many cells it has, so a player never loses one to a balance change. Older files lack it: 0, the old rule counts.
        public int safeSlots;

        // Building levels and running upgrades (B5). Older files lack them: every building at level 1, 2 builders.
        public List<BaseBuilding.SavedBuilding> buildings = new List<BaseBuilding.SavedBuilding>();
        public int builders;

        // Renown, the endless coin sink (T8). Older files start at 0.
        public int renownLevel;
        // how far renown was explained (Profile.RenownIntro). Older files lack it: it is explained once.
        public int renownIntro;
        public long renownProgress;
        public long renownDonated;

        // Skill tree ranks in the order of Profile.TreeSkill, and how often it was reset (T9). Older files: all 0,
        // every level's point is free to spend.
        public List<int> treeRanks = new List<int>();
        public int treeRespecs;

        // Season pass (battle pass spec, section 9): progress of the running season, finished seasons, and the latest time the
        // game has seen (LiveClock). Older files lack them: no progress, the clock starts at the device time.
        public Pass.SavedPass seasonPass = new Pass.SavedPass();
        public List<Pass.SavedPassResult> passHistory = new List<Pass.SavedPassResult>();
        public long clockSeenUtc;
        // Lasting perks from premium passes (Profile.Perks). Older files lack them: none; a running premium pass pays its own.
        public List<string> perks = new List<string>();

        // Daily and weekly orders (Dustline.Orders). Older files lack them: the board draws new ones.
        public Orders.SavedOrders orders = new Orders.SavedOrders();

        // Trader questlines and the main story (Dustline.Quests). Older files lack it: no quest started yet.
        public Quests.SavedQuests quests = new Quests.SavedQuests();

        // Set (and written once) when a raid starts, cleared when it ends. Still set on load: the app was closed in the
        // middle of a raid, which counts as a death (GameState.ResolveAbandonedRaid). Older files: false.
        public bool raidInProgress;
        // What decides which worn gear a death in that raid costs (GameState.RaidSeed). Older files: 0.
        public int raidSeed;
        // Start pistols lent by the camp, they sell for nothing (GameState.LentPistols). Older files: 0.
        public int lentPistols;

        // The camp mailbox (Dustline.Mail). Older files lack it: empty, the built-in letters arrive once.
        public Mail.SavedMail mail = new Mail.SavedMail();

        // Bought storage cases with their content (GameState.Cases). Older files lack them: no case bought yet.
        public List<SavedCase> cases = new List<SavedCase>();

        // The collection book (Dustline.Codex). Older files lack it: empty, owned things are entered on first use.
        public Codex.SavedCodex codex = new Codex.SavedCodex();

        // Kills and skins per weapon (Dustline.Mastery). Older files lack it: every weapon starts at zero.
        public Mastery.SavedMastery mastery = new Mastery.SavedMastery();

        // Achievements (Dustline.Achievements). Older files lack it: what the rest of the file proves counts at once.
        public Achievements.SavedAchievements achievements = new Achievements.SavedAchievements();

        // Raid maps that stay open whatever level they ask for (Raid.RaidMapAccess). mapsVersion 0 = a file from before maps had
        // levels: if it already has raids, the maps of that time are entered once (GameState.KeepOldMapsOpen).
        public List<string> unlockedMaps = new List<string>();
        public int mapsVersion;

        // Purchases for real money, by store transaction (Dustline.Store). Older files lack it: nothing bought yet.
        public Store.SavedStore store = new Store.SavedStore();

        // Learned blueprints by item id (GameState.Blueprints). blueprintsVersion 0 = a file from before there were any: what it
        // could already make stays open.
        public List<string> blueprints = new List<string>();
        public int blueprintsVersion;

        // Items the player looks for (GameState.Tracking). Older files lack it: nothing tracked.
        public List<SavedTracked> tracked = new List<SavedTracked>();

        public static SaveData CreateEmpty() => new SaveData { version = CurrentVersion };
    }

    [Serializable]
    public class SavedCraftJob
    {
        public string itemId;
        public int count;
        public int workshop;
        public long startAt;
        public long readyAt;
    }

    [Serializable]
    public class SavedCell
    {
        public string itemId;
        public int count;
        public int x;
        public int y;
        public bool rotated;
        // used-up durability of gear (added with gear wear; older files: 0 = like new)
        public float wear;
    }

    [Serializable]
    public class SavedStack
    {
        public string itemId;
        public int count;
    }

    [Serializable]
    public class SavedEquip
    {
        public string slot;
        public string itemId;
        // used-up durability (added with gear wear; older files: 0 = like new)
        public float wear;
    }

    [Serializable]
    public class SavedDecoration
    {
        public string definitionId;
        public int count;
    }
}
