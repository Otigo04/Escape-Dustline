using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Pass;
using Dustline.Profile;
using Dustline.Save;
using Dustline.Trading;
using UnityEngine;

namespace Dustline.Quests
{
    // The quest book of the running game: loads the quest files (Resources/Quests), keeps one QuestBook for the current
    // GameState. A broken book is skipped with a warning, never a crash: the game runs on without quests.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class QuestRuntime
    {
        public const string Folder = "Quests";

        static QuestPack pack;
        static bool loaded;
        static QuestBook book;
        static GameState owner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            pack = null;
            loaded = false;
            book = null;
            owner = null;
            TraderStock.OpenedEarly = (trader, item) => Current != null && Current.DealOpen(trader, item);
        }

        // The book of the running game, or null without quest files.
        public static QuestBook Current
        {
            get
            {
                GameState state = GameSession.Current;
                if (state == null)
                    return null;
                if (owner != state)
                {
                    owner = state;
                    book = Pack != null ? For(state, Pack) : null;
                }
                book?.Refresh();
                return book;
            }
        }

        public static QuestBook For(GameState state, QuestPack quests, ItemCatalog items = null, CosmeticCatalog cosmetics = null) =>
            new QuestBook(quests, state.QuestsSave, new QuestWorld(state, items, cosmetics), state.NotifyStatsChanged, name => Progress.Emit(name));

        public static QuestPack Pack
        {
            get
            {
                if (loaded)
                    return pack;
                loaded = true;

                var all = new List<QuestPack>();
                foreach (TextAsset file in Resources.LoadAll<TextAsset>(Folder))
                {
                    var errors = new List<string>();
                    QuestPack p = QuestPack.Parse(file.text, errors);
                    if (p != null)
                        all.Add(p);
                    else
                        Debug.LogWarning($"Quest file '{file.name}' is skipped: {string.Join("; ", errors)}");
                }
                QuestPack merged = QuestPack.Merge(all);
                List<string> problems = QuestPack.Validate(merged, Checks(Resources.Load<ItemCatalog>("ItemCatalog")));
                if (problems.Count > 0)
                {
                    Debug.LogWarning("The quests are off until these are fixed: " + string.Join("; ", problems));
                    return pack = null;
                }
                return pack = merged.quests.Count > 0 ? merged : null;
            }
        }

        // The checks against the game's catalogs and maps.
        public static QuestChecks Checks(ItemCatalog items) => new QuestChecks
        {
            ItemExists = id => items != null && items.TryGet(id, out _),
            ItemPlanned = id => Planned(id).HasValue,
            IsQuestItem = id => items != null && items.TryGet(id, out ItemDefinition item) && item.Category == ItemCategory.Quest,
            MapExists = id => System.Array.Exists(Raid.RaidMaps.All, m => m.Id == id)
        };

        // An item of the economy catalog that is not built yet: its name and sell value.
        public static (string name, string category, int sell)? Planned(string id)
        {
            foreach (var p in EconomyContent.Planned)
                if (p.id == id)
                    return (p.name, p.category, p.sell);
            // until Dustline > Build Blueprints has run
            foreach (EconomyContent.Item b in BlueprintPlan.Items)
                if (b.Id == id)
                    return (b.Name, b.Category.ToString(), b.Sell);
            return null;
        }

        public static bool MapAvailable(string id)
        {
            foreach (Raid.RaidMap map in Raid.RaidMaps.All)
                if (map.Id == id)
                    return map.Available;
            return false;
        }
    }

    // The game's side of the quest book: storage, wallet, profile, traders and maps of one GameState.
    public sealed class QuestWorld : IQuestWorld
    {
        readonly GameState state;
        readonly ItemCatalog items;
        readonly CosmeticCatalog cosmetics;

        public QuestWorld(GameState state, ItemCatalog items = null, CosmeticCatalog cosmetics = null)
        {
            this.state = state;
            this.items = items != null ? items : Resources.Load<ItemCatalog>("ItemCatalog");
            this.cosmetics = cosmetics != null ? cosmetics : Resources.Load<CosmeticCatalog>("CosmeticCatalog");
        }

        ItemDefinition Item(string id) => items != null && !string.IsNullOrEmpty(id) && items.TryGet(id, out ItemDefinition item) ? item : null;

        public int Stored(string itemId)
        {
            ItemDefinition item = Item(itemId);
            return item != null ? state.CountOwned(item) : 0;
        }

        public int Owned(string itemId)
        {
            ItemDefinition item = Item(itemId);
            return item != null ? state.CountOwned(item) + state.Backpack.CountOf(item) + state.SafeBox.CountOf(item) : 0;
        }

        public bool Take(string itemId, int count)
        {
            ItemDefinition item = Item(itemId);
            if (count <= 0)
                return true;
            if (item == null || state.CountOwned(item) < count)
                return false;
            state.TakeOwned(item, count);
            return true;
        }

        public int Give(string itemId, int count)
        {
            ItemDefinition item = Item(itemId);
            return item != null ? state.StoreItem(item, count) : count;
        }

        public bool ItemExists(string itemId) => Item(itemId) != null;

        public bool IsQuestItem(string itemId)
        {
            ItemDefinition item = Item(itemId);
            return item != null && item.Category == ItemCategory.Quest;
        }

        public string ItemName(string itemId)
        {
            ItemDefinition item = Item(itemId);
            if (item != null)
                return item.DisplayName;
            var planned = QuestRuntime.Planned(itemId);
            return planned.HasValue ? planned.Value.name : itemId;
        }

        public int TraderRank(string traderId) => TraderBuilt(traderId) ? state.Trader(traderId).level : 0;

        public bool TraderBuilt(string traderId)
        {
            string building = null;
            foreach (Dealer dealer in Dealers.All)
                if (dealer.StockId == traderId)
                    building = dealer.BuildingId;
            if (building == null)
                return false;
            foreach (PlacedObject placed in state.Layout.Objects)
                if (placed.definitionId == building)
                    return true;
            return false;
        }

        public bool MapAvailable(string mapId) => QuestRuntime.MapAvailable(mapId);

        public bool TutorialDone => state.TutorialDone;
        public bool CampDone => state.CampStep >= (int)Hub.CampStep.Done;
        public int PlayerLevel => state.Profile.Level;

        public void Grant(int coins, int crystals, int xp)
        {
            if (xp > 0)
                state.Profile.AddXp(state.XpGain(xp));
            if (coins > 0)
                state.Wallet.Add(Currency.Coins, coins);
            if (crystals > 0)
                state.Wallet.Add(Currency.Crystals, crystals);
        }

        public bool GiveCosmetic(string cosmeticId) =>
            cosmetics != null && cosmetics.TryGet(cosmeticId, out CosmeticDefinition cosmetic) && state.Wardrobe.Grant(cosmetic);

        public void HandedIn(string itemId, int count) => Progress.HandIn(Item(itemId), count);
    }
}
