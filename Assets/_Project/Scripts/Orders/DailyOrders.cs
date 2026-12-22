using System.Collections.Generic;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Pass;
using Dustline.Save;
using UnityEngine;

namespace Dustline.Orders
{
    // The order board of the running game: loads the order files (Resources/Orders), keeps one OrderBoard for the current
    // GameState and feeds it the progress bus. Orders run all year, with or without a season; the season pass counts
    // their quest_daily and quest_weekly events. A broken file is skipped with a warning, never a crash.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class DailyOrders
    {
        public const string Folder = "Orders";

        static OrderPack pack;
        static bool loaded;
        static OrderBoard board;
        static GameState owner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            pack = null;
            loaded = false;
            board = null;
            owner = null;
            Progress.Emitted -= OnEvent;
            Progress.Emitted += OnEvent;
        }

        // only while the game runs (edit mode tests emit too); the board counts its own quest_daily, so it skips the echo
        static void OnEvent(ProgressEvent e)
        {
            if (!Application.isPlaying || e.Name == "quest_daily" || e.Name == "quest_weekly")
                return;
            Current?.OnEvent(e);
        }

        // The board of the running game, or null without order files.
        public static OrderBoard Current
        {
            get
            {
                GameState state = GameSession.Current;
                if (state == null)
                    return null;
                if (owner != state)
                {
                    owner = state;
                    board = Pack != null ? For(state, Pack) : null;
                }
                else
                    board?.Refresh();
                return board;
            }
        }

        public static OrderBoard For(GameState state, OrderPack orders) =>
            new OrderBoard(orders, state.OrdersSave, state.Clock, def => Grant(state, def), MapAvailable, () => state.Profile.Level,
                state.NotifyStatsChanged, name => Progress.Emit(name));

        public static void Grant(GameState state, OrderDef def)
        {
            if (def.xp > 0)
                state.Profile.AddXp(def.xp);
            if (def.coins > 0)
                state.Wallet.Add(Currency.Coins, def.coins);
            if (def.crystals > 0)
                state.Wallet.Add(Currency.Crystals, def.crystals);
        }

        // Takes the coins and swaps the order.
        public static OrderResult Reroll(GameState state, OrderBoard orders, string orderId) =>
            orders.Reroll(orderId, cost => state.Wallet.TrySpend(Currency.Coins, cost));

        // Opens a loyalty chest into the storage.
        public static OrderResult OpenChest(GameState state, OrderBoard orders, ItemCatalog catalog, out ItemDefinition item)
        {
            item = null;
            if (catalog == null)
                return OrderResult.NoChest;
            return orders.OpenChest(catalog.Items, i => state.CanStore(i, 1) && state.StoreItem(i, 1) == 0, out item);
        }

        static bool MapAvailable(string id)
        {
            foreach (Raid.RaidMap map in Raid.RaidMaps.All)
                if (map.Id == id)
                    return map.Available;
            return false;
        }

        public static OrderPack Pack
        {
            get
            {
                if (loaded)
                    return pack;
                loaded = true;

                var all = new List<OrderPack>();
                foreach (TextAsset file in Resources.LoadAll<TextAsset>(Folder))
                {
                    var errors = new List<string>();
                    OrderPack p = OrderPack.Load(file.text, errors);
                    if (p != null)
                        all.Add(p);
                    else
                        Debug.LogWarning($"Order file '{file.name}' is skipped: {string.Join("; ", errors)}");
                }
                pack = OrderPack.Merge(all);
                return pack;
            }
        }
    }
}
