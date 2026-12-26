using System;
using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Profile;
using UnityEngine;

namespace Dustline.Save
{
    // Everything the player owns between raids. Plain C#, so it can be built and checked without a scene.
    public partial class GameState
    {
        // Placeholder values until balancing (docs/base-plan.md).
        public const int StartCoins = 200;
        public const int StartCrystals = 20;
        // The storage is a grid like the backpack, as in Tarkov: always as wide, it grows downwards. 144 cells at first.
        public const int StorageColumns = BuildingLevels.StorageColumns;
        public const int StorageRows = 12;
        public const int StorageCapacity = StorageColumns * StorageRows;
        public const string StartWeaponId = "scrap_pistol";
        public const int LoadoutVersion = 1;

        // Supplies a new player finds in the backpack (also given once to older saves).
        static readonly (string id, int count)[] StarterSupplies = { ("ammo_pistol", 60), ("bandage", 2), ("frag_grenade", 1) };

        // Used when no placeable catalog is given (tests): an empty plot that knows nothing.
        sealed class EmptyCatalog : IPlaceableCatalog
        {
            public bool TryGet(string id, out PlaceableInfo info)
            {
                info = default;
                return false;
            }
        }

        public GameState(int coins, int crystals, BaseLayout layout = null, CosmeticCatalog cosmetics = null)
        {
            Wallet = new Wallet(coins, crystals);
            Storage = new GridInventory(StorageColumns, StorageRows);
            Layout = layout ?? new BaseLayout(PlaceableCatalog.DefaultPlotWidth, PlaceableCatalog.DefaultPlotDepth, new EmptyCatalog());

            Profile = new PlayerProfile();
            Equipment = new Equipment();
            Wardrobe = new Wardrobe(cosmetics);
            Settings = new GameSettings();
            Daily = new DailyBonus();
            Skills = new PlayerSkills();
            Stats = new PlayerStats();
            Backpack = new GridInventory(Loadout.Pockets.x, Loadout.Pockets.y);

            // before RaiseChanged, so listeners see the new size
            Equipment.Changed += ResizeBackpack;
            Backpack.Changed += RaiseChanged;
            Keys.Changed += RaiseChanged;
            SafeBox.Changed += RaiseChanged;
            Profile.Changed += RaiseChanged;
            Equipment.Changed += RaiseChanged;
            Wardrobe.Changed += RaiseChanged;
            Skills.Changed += RaiseChanged;
            Wallet.Changed += RaiseChanged;
            Storage.Changed += RaiseChanged;
            foreach (StorageCase box in Cases)
                box.Grid.Changed += RaiseChanged;
            Quarters = new Dustline.Hub.CampQuarterPlaces(Layout.Width, Layout.Depth);
            // listens to the layout before the save does, so an undo that is over is not saved any more
            Tidy = new Dustline.Hub.CampTidy(Layout, Quarters);
            Layout.Changed += RaiseChanged;
            Quarters.Changed += RaiseChanged;
            Tidy.Changed += RaiseChanged;

            Tree = new SkillTree();
            Tree.Changed += ApplyBuildingLevels;
            Tree.Changed += RaiseChanged;

            Buildings = new BuildingUpgrades();
            Buildings.Changed += ApplyBuildingLevels;
            Buildings.Changed += RaiseChanged;
            Renown = new Renown();
            Renown.Changed += RaiseChanged;
            Renown.LevelUp += GiveRenownDecoration;
        }

        // Levels and running upgrades of the camp buildings (B5).
        public BuildingUpgrades Buildings { get; }

        // The endless coin sink (T8).
        public Renown Renown { get; }

        // Season pass progress, finished seasons and the live clock's high-water mark (battle pass spec, sections 9 and 10).
        public Pass.SavedPass PassSave { get; private set; } = new Pass.SavedPass();
        public List<Pass.SavedPassResult> PassHistory { get; } = new List<Pass.SavedPassResult>();
        public Pass.LiveClock Clock { get; } = new Pass.LiveClock();

        // Sets the clock to the time of the server and frees what a device clock in the future had blocked.
        public void CorrectClock(long serverUtc)
        {
            if (serverUtc <= 0)
                return;
            Clock.Correct(serverUtc);
            Daily.NotAfter(DailyBonus.DayNumber(Clock.NowUtc));
            OrdersSave.loyaltyDay = Math.Min(OrdersSave.loyaltyDay, Clock.DayKey);
            RaiseChanged();
        }

        // Daily and weekly orders (Dustline.Orders.OrderBoard works on this block).
        public Orders.SavedOrders OrdersSave { get; private set; } = new Orders.SavedOrders();

        // The collection book (Dustline.Codex.CodexBook works on this block).
        public Codex.SavedCodex CodexSave { get; private set; } = new Codex.SavedCodex();

        // Kills and skins per weapon (Dustline.Mastery.WeaponMastery works on this block).
        public Mastery.SavedMastery MasterySave { get; private set; } = new Mastery.SavedMastery();

        // Trader questlines and the main story (Dustline.Quests.QuestBook works on this block).
        public Quests.SavedQuests QuestsSave { get; private set; } = new Quests.SavedQuests();

        // The camp mailbox (Dustline.Mail.Mailbox works on this block).
        public Mail.SavedMail MailSave { get; private set; } = new Mail.SavedMail();

        // Purchases for real money that were paid out (Dustline.Store.StoreGoods works on this block).
        public Store.SavedStore StoreSave { get; private set; } = new Store.SavedStore();

        // Raid maps that stay open whatever level they ask for (Dustline.Raid.RaidMapAccess).
        public const int MapsVersion = 1;
        // the maps that could be played before maps had levels
        static readonly string[] OldMaps = { "valeria", "suburbs", "industrial" };
        readonly List<string> unlockedMaps = new List<string>();
        public IReadOnlyList<string> UnlockedMaps => unlockedMaps;
        public bool IsMapKeptOpen(string mapId) => unlockedMaps.Contains(mapId);

        public void KeepMapOpen(string mapId)
        {
            if (string.IsNullOrEmpty(mapId) || unlockedMaps.Contains(mapId))
                return;
            unlockedMaps.Add(mapId);
            RaiseChanged();
        }

        // Older files do not say which maps were played, so whoever has raided before keeps all maps of that time.
        void RestoreMaps(SaveData data)
        {
            if (data.unlockedMaps != null)
                foreach (string id in data.unlockedMaps)
                    KeepMapOpen(id);
            if (data.mapsVersion < MapsVersion && (data.raidInProgress || (data.stats != null && data.stats.raids > 0)))
                foreach (string id in OldMaps)
                    KeepMapOpen(id);
        }

        // A raid has started and not ended yet (saved once at the start of a raid, see RaidManager).
        public bool RaidInProgress { get; private set; }
        // Set by ResolveAbandonedRaid for the camp to tell the player once (not saved).
        public bool AbandonedRaidNotice { get; set; }

        public void MarkRaidStarted()
        {
            if (!RaidInProgress || RaidSeed == 0)
                RaidSeed = Guid.NewGuid().GetHashCode() | 1;
            RaidInProgress = true;
            RaiseChanged();
        }

        public void MarkRaidEnded()
        {
            if (!RaidInProgress)
                return;
            RaidInProgress = false;
            RaidSeed = 0;
            FirstRaidDone = true;
            PassWeather();
            RaiseChanged();
        }

        // A raid that never ended (the app was closed or crashed in it) counts as a death, as in RaidManager.EndRaid:
        // the packed backpack is lost, the worn gear wears down and some of it is lost (GearLoss), the safe container keeps
        // what it had before the raid. items: where a lent pistol comes from. Returns true if there was such a raid.
        public bool ResolveAbandonedRaid(ItemCatalog items = null)
        {
            if (!RaidInProgress)
                return false;

            RaidInProgress = false;
            FirstRaidDone = true;
            Backpack.TakeAll();
            Equipment.ApplyWear(GearWear.PerDeath);
            AbandonedLoss = LoseGear(items);
            RaidSeed = 0;
            Stats.deaths++;
            Stats.raids++;
            PassWeather();
            QuestsSave.raidLost = true;
            AbandonedRaidNotice = true;
            RaiseChanged();
            return true;
        }

        // A bigger storage after an upgrade. The grid only ever grows.
        void ApplyBuildingLevels()
        {
            int rows = BuildingLevels.StorageRows(Buildings.Level("storage")) + ExtraStorageRows;
            if (rows > Storage.Height)
                Storage.Resize(Storage.Width, rows);

            // the container building gives the safe container its cells (T5), the skill "Hidden pocket" a few more (T9)
            ResizeSafeBox(SafeSlotsWanted);
        }

        int SafeSlotsWanted => BuildingLevels.SafeSlots(Buildings.Level("container")) + Tree.BonusSafeSlots;

        // The skill tree (T9). Points come from the character level, see FreeSkillPoints.
        public SkillTree Tree { get; }

        void GiveRenownDecoration(int level)
        {
            string decoration = Renown.DecorationFor(level);
            if (decoration != null)
                Layout.AddOwned(decoration, 1);
        }

        public Wallet Wallet { get; }

        // The storage in the base (GDD: Storage building).
        public GridInventory Storage { get; }

        // Buildings and decorations on the base plot.
        public BaseLayout Layout { get; }

        // Where the player has put the quarters of the camp, and Mara's tidying up with its undo.
        public Dustline.Hub.CampQuarterPlaces Quarters { get; }
        public Dustline.Hub.CampTidy Tidy { get; }

        public PlayerProfile Profile { get; }
        public Equipment Equipment { get; }
        public Wardrobe Wardrobe { get; }
        public GameSettings Settings { get; }
        public DailyBonus Daily { get; }
        public PlayerSkills Skills { get; }
        public PlayerStats Stats { get; private set; }

        public bool TutorialDone { get; private set; }
        public bool ArrivalSeen { get; private set; }
        public bool SkillTipSeen { get; private set; }

        public void FinishTutorial() { LeaveTutorialOutOfAchievements(); TutorialDone = true; RaiseChanged(); }
        public void MarkArrivalSeen() { ArrivalSeen = true; RaiseChanged(); }
        public void MarkSkillTipSeen() { SkillTipSeen = true; RaiseChanged(); }

        // The code behind the name (#K7M2XP) by which friends and support find the player. Only the server gives it out, that is
        // what makes it unique; empty as long as there is no account.
        public string PlayerCode { get; private set; } = "";
        public void SetPlayerCode(string code)
        {
            string clean = Dustline.Profile.PlayerCode.Clean(code);
            if (clean == null || clean == PlayerCode)
                return;
            PlayerCode = clean;
            RaiseChanged();
        }

        // The camp has asked for the player's name (Profile.NameIntro), answered or not.
        public bool NameAsked { get; private set; }
        public void MarkNameAsked() { NameAsked = true; RaiseChanged(); }

        public int CampStep { get; private set; }
        public int CampTold { get; private set; }
        public void SetCampStep(int step) { CampStep = step; RaiseChanged(); }
        public void SetCampTold(int told) { CampTold = told; RaiseChanged(); }

        // A real raid has ended, whatever the outcome (the tutorial raid is never marked as started, so it does not count).
        public bool FirstRaidDone { get; private set; }
        // The open step of the introduction to the quests (Quests.QuestIntroStep).
        public int QuestIntro { get; private set; }
        public void SetQuestIntro(int step) { QuestIntro = step; RaiseChanged(); }

        // How far renown was explained (Profile.RenownIntroStep).
        public RenownIntroStep RenownIntro { get; private set; }
        public void SetRenownIntro(RenownIntroStep step) { RenownIntro = step; RaiseChanged(); }

        // Where the player stands with each trader.
        readonly List<Trading.TraderProgress> traders = new List<Trading.TraderProgress>();

        public Trading.TraderProgress Trader(string id)
        {
            foreach (Trading.TraderProgress progress in traders)
                if (progress.id == id)
                    return progress;

            // quests count from the first visit
            var fresh = new Trading.TraderProgress { id = id };
            fresh.CountFrom(Stats);
            traders.Add(fresh);
            return fresh;
        }

        // Boss trophies that have dropped at least once (the first win always drops one, later wins only sometimes).
        readonly HashSet<string> trophiesDropped = new HashSet<string>();
        public IReadOnlyCollection<string> TrophiesDropped => trophiesDropped;

        public void MarkTrophyDropped(string itemId)
        {
            if (!string.IsNullOrEmpty(itemId) && trophiesDropped.Add(itemId))
                RaiseChanged();
        }

        public Raid.ContractBook Contracts { get; } = new Raid.ContractBook();
        // What hangs over the region, the same on every map. Every raid that ends brings the next one closer.
        public Raid.SavedWeather Weather { get; private set; } = Raid.WeatherPlan.Start();
        public void SetWeather(Raid.WeatherKind kind) => Weather = new Raid.SavedWeather { kind = (int)kind, left = 3 };
        void PassWeather() => Weather = Raid.WeatherPlan.After(Weather, new System.Random(Guid.NewGuid().GetHashCode()));

        public Raid.SavedWanted Wanted { get; private set; } = new Raid.SavedWanted();

        // Trophies that came home at least once: they hang on the wall in the camp (Hub.TrophyWall).
        readonly HashSet<string> trophiesHome = new HashSet<string>();
        public IReadOnlyCollection<string> TrophiesHome => trophiesHome;
        // since the camp was last entered, for the message there (not saved)
        readonly List<string> newTrophies = new List<string>();

        public void BringTrophyHome(string itemId)
        {
            if (!Hub.TrophyWall.Has(itemId) || !trophiesHome.Add(itemId))
                return;
            newTrophies.Add(itemId);
            RaiseChanged();
        }

        public List<string> TakeNewTrophies()
        {
            var list = new List<string>(newTrophies);
            newTrophies.Clear();
            return list;
        }

        // What the forges are working on.
        readonly List<Crafting.CraftJob> craftJobs = new List<Crafting.CraftJob>();
        public IReadOnlyList<Crafting.CraftJob> CraftJobs => craftJobs;

        // Places in the forge queues that were unlocked (CraftPlaces).
        public int CraftPlacesBought { get; set; }

        public void AddCraftJob(Crafting.CraftJob job)
        {
            craftJobs.Add(job);
            RaiseChanged();
        }

        public void RemoveCraftJob(Crafting.CraftJob job)
        {
            if (craftJobs.Remove(job))
                RaiseChanged();
        }

        // How often something was crafted since the game started (not saved).
        public int CraftedCount { get; private set; }
        public void NoteCrafted() => CraftedCount++;

        // Skill points go into the skill tree (T9). The use-based skills (Skills) only grow by use.
        public int FreeSkillPoints => Math.Max(0, Profile.SkillPoints - Tree.Spent);

        public bool TrySpendSkillPoint(TreeSkill skill) => Tree.Raise(skill, FreeSkillPoints);

        // Takes every tree point back for coins (SkillTree.RespecCost). A smaller safe container hands its overflow to storage.
        public bool TryRespec()
        {
            int cost = Tree.RespecCost;
            if (Tree.Spent <= 0 || !Wallet.TrySpend(Currency.Coins, cost))
                return false;

            Tree.Reset();
            int slots = Math.Max(SafeSlotsWanted, 1);
            if (SafeBox.Width > slots)
                foreach (ItemStack stack in SafeBox.Resize(slots, Loot.SafeBox.Rows))
                    KeepItem(stack);
            return true;
        }

        // Use-based skill and tree together, with a floor so the two never stack into silly values. Worn gear and stims
        // come on top, with their own caps (GearModifiers).
        public float ReloadTimeMultiplier => SkillTree.Combine(Skills.ReloadTimeMultiplier, Tree.ReloadMultiplier, SkillTree.ReloadFloor)
            * (1f - Raid.GearEffects.Of(this).Reload);
        public float SpreadMultiplier => SkillTree.Combine(Skills.SpreadMultiplier, Tree.SpreadMultiplier, SkillTree.SpreadFloor)
            * (1f - Raid.GearEffects.Of(this).Spread);
        public float SearchTimeMultiplier => SkillTree.Combine(Skills.SearchTimeMultiplier, Tree.SearchMultiplier, SkillTree.SearchFloor)
            * (1f - Raid.GearEffects.Of(this).Search);

        // What is packed for the next raid. The size follows the worn backpack.
        public GridInventory Backpack { get; }

        // The safe container (T5): goes into every raid and keeps its content on death. One row, grows with the container.
        public GridInventory SafeBox { get; } = new GridInventory(Loot.SafeBox.Slots(1), Loot.SafeBox.Rows);

        // A bigger safe container (building level). It only ever grows, so nothing inside is pushed out.
        public void ResizeSafeBox(int slots)
        {
            if (slots > SafeBox.Width)
                SafeBox.Resize(slots, Loot.SafeBox.Rows);
        }

        // Items that no longer fit after a change of backpack go to storage.
        void ResizeBackpack()
        {
            Vector2Int size = Loadout.SizeFor(Equipment.Get(EquipSlot.Backpack));
            foreach (ItemStack stack in Backpack.Resize(size.x, size.y))
                KeepItem(stack);
        }

        const int MostBackpackRows = 200;

        // Puts a stack the player owns away without ever losing a piece: into the cases and the storage, else into the
        // backpack. If that is full as well it gets extra rows, they go again with the next change of gear once there is room.
        // Returns the number of pieces that found no room in the storage.
        public int KeepItem(ItemStack stack)
        {
            if (stack.IsEmpty)
                return 0;

            int notStored = StoreItem(stack);
            int left = notStored;
            // only a broken file has more than that; without an end the game would hang on it
            while (left > 0 && Backpack.Height < MostBackpackRows)
            {
                left = Backpack.Add(new ItemStack(stack.Item, left, stack.Wear));
                if (left > 0)
                    Backpack.Resize(Mathf.Max(Backpack.Width, stack.Item.Width), Backpack.Height + 1);
            }

            return notStored;
        }

        // True if everything still fits (backpack or stash) after changing to this backpack from the storage (null = none):
        // the old pack goes into the storage first, then what the new one cannot hold.
        public bool CanSwitchBackpack(ItemDefinition next)
        {
            Vector2Int size = Loadout.SizeFor(next);
            OwnedGrids scratch = Owned.Clone();
            scratch.Take(next, 1);
            ItemDefinition worn = Equipment.Get(EquipSlot.Backpack);
            if (worn != null && scratch.Store(worn, 1) > 0)
                return false;

            foreach (ItemStack stack in Backpack.Clone().Resize(size.x, size.y))
                if (scratch.Store(stack) > 0)
                    return false;

            return true;
        }

        // Called when something counted on the statistics page changed.
        public void NotifyStatsChanged() => RaiseChanged();

        void AddStarterSupplies(ItemCatalog items)
        {
            if (items == null)
                return;

            foreach (var (id, count) in StarterSupplies)
                if (items.TryGet(id, out ItemDefinition item))
                    Backpack.Add(item, count);
        }

        // Call after changing Settings so the game saves them.
        public void NotifySettingsChanged()
        {
            Settings.Clamp();
            RaiseChanged();
        }

        // Fires when anything that gets saved has changed.
        public event Action Changed;

        public static GameState CreateNew(PlaceableCatalog placeables = null, ItemCatalog items = null, CosmeticCatalog cosmetics = null)
        {
            BaseLayout layout = placeables != null ? placeables.CreateStartLayout() : null;
            var state = new GameState(StartCoins, StartCrystals, layout, cosmetics);
            state.EquipStartWeaponIfMissing(items);
            state.AddStarterSupplies(items);
            return state;
        }

        // A new player starts with the Scrap Pistol in hand.
        void EquipStartWeaponIfMissing(ItemCatalog items)
        {
            if (Equipment.WeaponItem != null || items == null)
                return;

            if (items.TryGet(StartWeaponId, out ItemDefinition pistol))
                Equipment.Set(EquipSlot.Weapon, pistol);
        }

        // Puts stacks into the cases and the storage. Returns how many items did not fit.
        public int DepositToStorage(IEnumerable<ItemStack> stacks)
        {
            int notStored = 0;
            foreach (ItemStack stack in stacks)
                notStored += StoreItem(stack);
            return notStored;
        }

        // The goods that can be sold at one place. What is worn is at none of them, so it is never sold.
        public OwnedGrids GoodsAt(GoodsPlace place) =>
            place == GoodsPlace.Backpack ? new OwnedGrids(new[] { Backpack }) : place == GoodsPlace.Safe ? new OwnedGrids(new[] { SafeBox }) : Owned;

        // The one place that prices a sale: base value of up to count owned pieces, with the bonus of renown and perk (once).
        public int SalePrice(ItemDefinition item, int count, GoodsPlace place = GoodsPlace.Storage)
        {
            if (item == null || count <= 0)
                return 0;

            // pieces go in the order TakeOwned takes them (cases first, last ones first); worn gear is worth less (GearWear.SellFactor)
            double worth = 0;
            int left = PaidPieces(item, count);
            foreach (GridInventory.Entry e in GoodsAt(place).InTakeOrder())
            {
                if (left <= 0)
                    break;
                if (e.Item != item)
                    continue;

                int taken = Math.Min(e.Count, left);
                worth += (double)item.SellValue * taken * GearWear.SellFactor(e.Wear);
                left -= taken;
            }

            long coins = (long)Math.Round(worth, MidpointRounding.AwayFromZero);
            coins += coins * SellBonus / 1000;
            return (int)Math.Min(coins, int.MaxValue);
        }

        // Sells up to count pieces from the cases and the storage. Returns the coins that were paid.
        public int SellFromStorage(ItemDefinition item, int count) => Sell(item, count, GoodsPlace.Storage);

        // The same from any place, only from that one.
        public int Sell(ItemDefinition item, int count, GoodsPlace place)
        {
            if (item == null || count <= 0)
                return 0;

            int paid = SalePrice(item, count, place);
            GoodsAt(place).Take(item, count);
            ForgetLent(item);
            Wallet.Add(Currency.Coins, paid);
            // the season pass counts sales (sell_coins) and goods given to traders (handin)
            Pass.Progress.Emit("sell_coins", paid);
            Pass.Progress.HandIn(item, count);
            return paid;
        }

        public SaveData ToSaveData()
        {
            SaveData data = SaveData.CreateEmpty();
            data.coins = Wallet.Coins;
            data.crystals = Wallet.Crystals;

            foreach (GridInventory.Entry e in Storage.Entries)
                data.stash.Add(new SavedCell { itemId = e.Item.Id, count = e.Count, x = e.X, y = e.Y, rotated = e.Rotated, wear = e.Wear });

            data.storageColumns = StorageColumns;
            data.cases = SaveCases();

            data.placed = Tidy.ObjectsToSave();
            data.quarters = Quarters.ToSave();
            data.tidyBefore = Tidy.UndoToSave();

            foreach (KeyValuePair<string, int> pair in Layout.OwnedCounts)
                data.ownedDecorations.Add(new SavedDecoration { definitionId = pair.Key, count = pair.Value });

            data.playerName = Profile.Name;
            data.playerCode = PlayerCode;
            data.totalXp = Profile.TotalXp;
            data.xpCurve = PlayerProfile.Curve;
            data.safeSlots = SafeBox.Width;
            data.keyRing = Keys.ToSave();

            foreach (KeyValuePair<EquipSlot, ItemDefinition> pair in Equipment.All)
                data.equipment.Add(new SavedEquip { slot = pair.Key.ToString(), itemId = pair.Value.Id, wear = Equipment.WearOf(pair.Key) });

            data.ownedCosmetics.AddRange(Wardrobe.OwnedIds);
            data.appearance = Wardrobe.Look.Copy();
            data.settings = Settings.Copy();
            data.lastDailyDay = Daily.LastClaimDay;
            data.dailyStreak = Daily.Streak;
            data.skillCurve = PlayerSkills.Curve;
            data.searchingXp = Skills.SearchingTotalXp;
            data.marksmanshipXp = Skills.TotalXp(Skill.Marksmanship);
            data.reloadingXp = Skills.TotalXp(Skill.Reloading);
            data.throwingXp = Skills.TotalXp(Skill.Throwing);
            data.searchingBonus = Skills.Bonus(Skill.Searching);
            data.marksmanshipBonus = Skills.Bonus(Skill.Marksmanship);
            data.reloadingBonus = Skills.Bonus(Skill.Reloading);
            data.throwingBonus = Skills.Bonus(Skill.Throwing);
            data.treeRanks = Tree.ToSave();
            data.treeRespecs = Tree.Respecs;
            data.tutorialDone = TutorialDone;
            data.arrivalSeen = ArrivalSeen;
            data.skillTipSeen = SkillTipSeen;
            data.nameAsked = NameAsked;
            data.campStep = CampStep;
            data.campTold = CampTold;
            data.firstRaidDone = FirstRaidDone;
            data.questIntro = QuestIntro;
            data.traders.AddRange(traders);
            data.trophiesDropped.AddRange(trophiesDropped);
            data.trophyWall = true;
            data.heat = Contracts.ToSave();
            data.wanted = new Raid.SavedWanted { week = Wanted.week, trophy = Wanted.trophy, paid = Wanted.paid };
            data.weather = Raid.WeatherPlan.Read(Weather);
            data.trophiesHome.AddRange(trophiesHome);
            data.buildings = Buildings.ToSave();
            data.builders = Buildings.Builders;
            data.renownIntro = (int)RenownIntro;
            data.renownLevel = Renown.Level;
            data.renownProgress = Renown.Progress;
            data.renownDonated = Renown.TotalDonated;
            data.perks.AddRange(perks);
            data.seasonPass = PassSave;
            data.passHistory.AddRange(PassHistory);
            data.clockSeenUtc = Clock.LastSeenUtc;
            data.orders = OrdersSave;
            data.codex = CodexSave;
            data.mastery = MasterySave;
            data.achievements = AchievementsSave;
            data.unlockedMaps.AddRange(unlockedMaps);
            data.mapsVersion = MapsVersion;
            data.blueprints.AddRange(blueprints);
            data.blueprintsVersion = BlueprintsVersion;
            SaveTracked(data);
            data.quests = QuestsSave;
            data.mail = MailSave;
            data.store = StoreSave;
            data.raidInProgress = RaidInProgress;
            data.raidSeed = RaidSeed;
            data.lentPistols = LentPistols;
            data.craftPlaces = CraftPlacesBought;
            foreach (Crafting.CraftJob job in craftJobs)
                data.crafting.Add(new SavedCraftJob { itemId = job.Item.Id, count = job.Count, workshop = (int)job.Workshop, startAt = job.StartAt, readyAt = job.ReadyAt });
            data.stats = Stats.Copy();
            data.loadoutVersion = LoadoutVersion;

            foreach (GridInventory.Entry e in Backpack.Entries)
                data.backpack.Add(new SavedCell { itemId = e.Item.Id, count = e.Count, x = e.X, y = e.Y, rotated = e.Rotated, wear = e.Wear });

            foreach (GridInventory.Entry e in SafeBox.Entries)
                data.safeBox.Add(new SavedCell { itemId = e.Item.Id, count = e.Count, x = e.X, y = e.Y, rotated = e.Rotated, wear = e.Wear });

            return data;
        }

        // Builds the state from a save. Things the catalogs do not know are skipped and listed in problems.
        public static GameState FromSaveData(SaveData data, ItemCatalog items, PlaceableCatalog placeables = null, List<string> problems = null,
            CosmeticCatalog cosmetics = null)
        {
            BaseLayout layout = null;
            if (placeables != null)
            {
                layout = new BaseLayout(PlaceableCatalog.DefaultPlotWidth, PlaceableCatalog.DefaultPlotDepth, placeables);
                layout.SetObstacles(Dustline.Hub.HubLayout.Obstacles);

                var owned = new List<KeyValuePair<string, int>>();
                foreach (SavedDecoration saved in data.ownedDecorations)
                    if (saved != null)
                        owned.Add(new KeyValuePair<string, int>(saved.definitionId ?? string.Empty, saved.count));

                layout.Restore(data.placed, owned, problems);
            }

            var state = new GameState(data.coins, data.crystals, layout, cosmetics);
            state.Quarters.Restore(data.quarters);
            state.Tidy.Restore(data.tidyBefore);

            // before the stash, so a bigger storage has room for every saved place; the tree first, it adds safe cells
            state.RestorePerks(data.perks);
            state.Tree.Restore(data.treeRanks, data.treeRespecs);
            state.Buildings.Restore(data.buildings, data.builders);
            state.ApplyBuildingLevels();
            // cells the player already had stay, also those from before the container grew more slowly
            state.ResizeSafeBox(data.safeSlots > 0 ? data.safeSlots
                : BuildingLevels.OldSafeSlots(state.Buildings.Level("container")) + state.Tree.BonusSafeSlots);
            state.Renown.Restore(data.renownLevel, data.renownProgress, data.renownDonated);
            if (data.seasonPass != null)
                state.PassSave = data.seasonPass;
            if (data.passHistory != null)
                state.PassHistory.AddRange(data.passHistory);
            state.Clock.Restore(data.clockSeenUtc);
            if (data.orders != null)
                state.OrdersSave = data.orders;
            if (data.codex != null)
            {
                data.codex.Heal();
                state.CodexSave = data.codex;
            }
            if (data.mastery != null)
            {
                data.mastery.Heal();
                state.MasterySave = data.mastery;
            }
            if (data.quests != null)
            {
                data.quests.Heal();
                state.QuestsSave = data.quests;
            }
            if (data.mail != null)
                state.MailSave = data.mail;
            if (data.store != null)
            {
                data.store.Heal();
                state.StoreSave = data.store;
            }
            state.RaidInProgress = data.raidInProgress;
            state.RaidSeed = data.raidSeed;
            state.LentPistols = Math.Max(0, data.lentPistols);
            state.RestoreMaps(data);

            // the storage grid keeps the places of its items
            bool oldShape = data.storageColumns != StorageColumns;
            if (oldShape)
                state.RestoreOldShape(state.Storage, data.stash, items, problems);
            else
                MakeRoom(state.Storage, data.stash, items);
            foreach (SavedCell saved in oldShape ? new List<SavedCell>() : data.stash)
            {
                if (saved == null || saved.count <= 0)
                    continue;

                if (items == null || !items.TryGet(saved.itemId, out ItemDefinition item))
                {
                    problems?.Add($"Unknown item '{saved.itemId}' x{saved.count} was skipped.");
                    continue;
                }

                int left = state.Storage.Add(PlaceSaved(state.Storage, item, saved));
                if (left > 0)
                {
                    state.KeepItem(new ItemStack(item, left, GearWear.Clamp(saved.wear)));
                    problems?.Add($"Storage is full, {left} of '{saved.itemId}' moved into the backpack.");
                }
            }

            // older saves only knew stacks: they find their place on their own
            foreach (SavedStack saved in data.storage)
            {
                if (saved == null || saved.count <= 0)
                    continue;

                if (items == null || !items.TryGet(saved.itemId, out ItemDefinition item))
                {
                    problems?.Add($"Unknown item '{saved.itemId}' x{saved.count} was skipped.");
                    continue;
                }

                int leftover = state.Storage.Add(item, saved.count);
                if (leftover > 0)
                {
                    state.KeepItem(new ItemStack(item, leftover));
                    problems?.Add($"Storage is full, {leftover} of '{saved.itemId}' moved into the backpack.");
                }
            }

            state.RestoreCases(data.cases, oldShape, items, problems);
            state.Keys.Restore(data.keyRing);

            state.Profile.Rename(data.playerName);
            state.PlayerCode = Dustline.Profile.PlayerCode.Clean(data.playerCode) ?? "";
            state.Profile.AddXp(data.xpCurve < PlayerProfile.Curve ? PlayerProfile.FromOldCurve(data.totalXp) : data.totalXp, silent: true);

            foreach (SavedEquip saved in data.equipment)
            {
                if (saved == null || !Enum.TryParse(saved.slot, out EquipSlot slot))
                    continue;

                if (items != null && items.TryGet(saved.itemId, out ItemDefinition worn))
                    state.Equipment.Set(slot, worn, saved.wear);
                else
                    problems?.Add($"Unknown equipped item '{saved.itemId}' was skipped.");
            }

            state.Wardrobe.Restore(data.appearance, data.ownedCosmetics);
            state.Settings.CopyFrom(data.settings);
            state.Daily.Restore(data.lastDailyDay, data.dailyStreak);
            foreach (var (skill, xp) in new[] { (Skill.Searching, data.searchingXp), (Skill.Marksmanship, data.marksmanshipXp),
                         (Skill.Reloading, data.reloadingXp), (Skill.Throwing, data.throwingXp) })
                state.Skills.Restore(skill, data.skillCurve < PlayerSkills.Curve ? PlayerSkills.FromOldCurve(skill, xp) : xp);
            // Points that older files spent on the use-based skills (searchingBonus ...) come back as free tree points (T9).
            state.TutorialDone = data.tutorialDone;
            state.ArrivalSeen = data.arrivalSeen;
            state.SkillTipSeen = data.skillTipSeen;
            state.NameAsked = data.nameAsked || state.Profile.Name != PlayerProfile.DefaultName;
            state.CampStep = data.campStep;
            state.CampTold = data.campTold;
            state.FirstRaidDone = Quests.QuestIntro.RaidDone(data.firstRaidDone, data.stats != null ? data.stats.extractions : 0);
            state.QuestIntro = data.questIntro;
            state.RenownIntro = Dustline.Profile.RenownIntro.Read(data.renownIntro);
            if (data.traders != null)
                state.traders.AddRange(data.traders);
            if (data.trophiesDropped != null)
                state.trophiesDropped.UnionWith(data.trophiesDropped);
            state.Contracts.Restore(data.heat);
            if (data.wanted != null)
                state.Wanted = new Raid.SavedWanted { week = data.wanted.week, trophy = data.wanted.trophy ?? "", paid = data.wanted.paid };
            state.Weather = Raid.WeatherPlan.Read(data.weather);
            IEnumerable<string> home = data.trophyWall ? data.trophiesHome : data.trophiesDropped;
            if (home != null)
                foreach (string id in home)
                    if (Hub.TrophyWall.Has(id))
                        state.trophiesHome.Add(id);
            state.CraftPlacesBought = Math.Max(0, data.craftPlaces);
            if (data.crafting != null)
            {
                foreach (SavedCraftJob job in data.crafting)
                {
                    if (job == null || job.count <= 0)
                        continue;
                    if (items == null || !items.TryGet(job.itemId, out ItemDefinition made))
                    {
                        problems?.Add($"Unknown item '{job.itemId}' in a forge was skipped.");
                        continue;
                    }

                    state.craftJobs.Add(new Crafting.CraftJob(made, job.count, (Crafting.Workshop)job.workshop, job.startAt, job.readyAt));
                }
            }
            if (data.stats != null)
                state.Stats = data.stats.Copy();
            state.RestoreAchievements(data);

            // after the equipment, so the grid already has the size of the backpack
            if (data.backpack != null)
            {
                foreach (SavedCell cell in data.backpack)
                {
                    if (cell == null || cell.count <= 0)
                        continue;

                    if (items == null || !items.TryGet(cell.itemId, out ItemDefinition item))
                    {
                        problems?.Add($"Unknown item '{cell.itemId}' x{cell.count} in the backpack was skipped.");
                        continue;
                    }

                    int left = state.Backpack.Add(PlaceSaved(state.Backpack, item, cell));
                    state.KeepItem(new ItemStack(item, left, GearWear.Clamp(cell.wear)));
                }
            }

            state.RestoreSafeBox(data.safeBox, items, problems);

            if (data.loadoutVersion < LoadoutVersion)
                state.AddStarterSupplies(items);
            state.HangUpKeys();
            state.RestoreBlueprints(data);
            // files without any weapon that works
            state.LendWeapon(items, withRounds: false);
            state.RestoreTracked(data, items);
            return state;
        }

        // Puts a saved stack back on its place. Returns what did not go there: all of it if the place is taken, or what is above
        // the stack size of today.
        // Never more rows than this on top of the bought ones, whatever a file says.
        const int MostSpareRows = 40;

        // Places noted in a grid of another shape: everything is packed anew. The same number of cells may not take the same
        // things in another shape, then there are more rows: nothing is lost. They stay as long as something lies in them.
        void RestoreOldShape(GridInventory grid, List<SavedCell> cells, ItemCatalog items, List<string> problems)
        {
            var stacks = new List<ItemStack>();
            foreach (SavedCell cell in cells)
            {
                if (cell == null || cell.count <= 0)
                    continue;
                if (items == null || !items.TryGet(cell.itemId, out ItemDefinition item))
                    problems?.Add($"Unknown item '{cell.itemId}' x{cell.count} was skipped.");
                else if (grid.Allows(item))
                    stacks.Add(new ItemStack(item, cell.count, GearWear.Clamp(cell.wear)));
                else
                    KeepItem(new ItemStack(item, cell.count, GearWear.Clamp(cell.wear)));
            }
            for (int spare = 0; spare <= MostSpareRows; spare++)
            {
                if (grid.Pack(stacks))
                    return;
                grid.Resize(grid.Width, grid.Height + 1);
            }
            // a broken file with far too much in it: as much as there is room for
            foreach (ItemStack stack in stacks)
                KeepItem(new ItemStack(stack.Item, grid.Add(stack), stack.Wear));
        }

        // The spare rows of RestoreOldShape, as far as something lies in them.
        static void MakeRoom(GridInventory grid, List<SavedCell> cells, ItemCatalog items)
        {
            int rows = grid.Height, most = grid.Height + MostSpareRows;
            foreach (SavedCell cell in cells)
                if (cell != null && cell.count > 0 && items != null && items.TryGet(cell.itemId, out ItemDefinition item))
                    rows = Math.Max(rows, Math.Min(most, cell.y + (cell.rotated ? item.Width : item.Height)));
            grid.Resize(grid.Width, rows);
        }

        static ItemStack PlaceSaved(GridInventory grid, ItemDefinition item, SavedCell cell)
        {
            float wear = GearWear.Clamp(cell.wear);
            GridInventory.Entry placed = grid.Place(item, cell.count, cell.x, cell.y, cell.rotated);
            if (placed != null)
                placed.Wear = wear;
            return new ItemStack(item, cell.count - (placed?.Count ?? 0), wear);
        }

        // The safe container keeps the places of its items. It is at least as wide as the saved content (a bigger container
        // level); what does not fit goes to storage. Older files have no safe container: it starts empty.
        void RestoreSafeBox(List<SavedCell> cells, ItemCatalog items, List<string> problems)
        {
            if (cells == null)
                return;

            foreach (SavedCell cell in cells)
                if (cell != null && items != null && items.TryGet(cell.itemId, out ItemDefinition item))
                    ResizeSafeBox(cell.x + (cell.rotated ? item.Height : item.Width));

            foreach (SavedCell cell in cells)
            {
                if (cell == null || cell.count <= 0)
                    continue;

                if (items == null || !items.TryGet(cell.itemId, out ItemDefinition item))
                {
                    problems?.Add($"Unknown item '{cell.itemId}' x{cell.count} in the safe container was skipped.");
                    continue;
                }

                int left = SafeBox.Add(PlaceSaved(SafeBox, item, cell));
                KeepItem(new ItemStack(item, left, GearWear.Clamp(cell.wear)));
            }
        }
    }
}
