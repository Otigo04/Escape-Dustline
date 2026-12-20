using System;
using System.Collections.Generic;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Save;
using UnityEngine;

namespace Dustline.Pass
{
    // The season pass of the running game: loads the bundled season packs (Resources/Packs), checks them and keeps one
    // PassService for the current GameState. A pack that fails the checks is skipped: no pass, never a crash.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class SeasonPass
    {
        public const string PackFolder = "Packs";

        static List<PassPack> packs;
        static PassService service;
        static GameState owner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            packs = null;
            service = null;
            owner = null;
            Progress.Emitted -= OnEvent;
            Progress.Emitted += OnEvent;
        }

        // only while the game runs: edit mode tests emit events too and must not touch the player's save
        static void OnEvent(ProgressEvent e)
        {
            if (Application.isPlaying)
                Current?.OnEvent(e);
        }

        // The pass of the running game, or null if no season is bundled (or none is valid).
        public static PassService Current
        {
            get
            {
                GameState state = GameSession.Current;
                if (state == null)
                    return null;
                if (owner != state)
                {
                    owner = state;
                    service = null;
                    PassPack pack = Pick(Packs, state.Clock.NowLocal);
                    if (pack != null)
                        service = new PassService(pack, state.PassSave, state.PassHistory, state.Clock, new GameStateRewards(state),
                            MapAvailable, state.NotifyStatsChanged);
                }
                else
                    service?.Refresh();
                return service;
            }
        }

        static bool MapAvailable(string id)
        {
            foreach (Raid.RaidMap map in Raid.RaidMaps.All)
                if (map.Id == id)
                    return map.Available;
            return false;
        }

        static List<PassPack> Packs
        {
            get
            {
                if (packs != null)
                    return packs;

                packs = new List<PassPack>();
                var items = Resources.Load<ItemCatalog>("ItemCatalog");
                var cosmetics = Resources.Load<CosmeticCatalog>("CosmeticCatalog");
                var checks = new PassChecks
                {
                    Item = items != null ? id => items.TryGet(id, out ItemDefinition item) ? item : null : (Func<string, ItemDefinition>)null,
                    CosmeticExists = cosmetics != null ? id => cosmetics.TryGet(id, out _) : (Func<string, bool>)null
                };

                foreach (TextAsset file in Resources.LoadAll<TextAsset>(PackFolder))
                {
                    var errors = new List<string>();
                    PassPack pack = PassPack.Load(file.text, checks, errors);
                    if (pack != null)
                        packs.Add(pack);
                    else
                        Debug.LogWarning($"Season pack '{file.name}' is hidden: {string.Join("; ", errors)}");
                }
                return packs;
            }
        }

        // The season that runs (or is in grace) now; else the next one to start; else the last one that ended (to settle it).
        public static PassPack Pick(List<PassPack> all, DateTime nowLocal)
        {
            PassPack running = null, next = null, last = null;
            foreach (PassPack p in all)
            {
                if (p.Start <= nowLocal && nowLocal < p.GraceEnd)
                {
                    if (running == null || p.Start > running.Start)
                        running = p;
                }
                else if (p.Start > nowLocal)
                {
                    if (next == null || p.Start < next.Start)
                        next = p;
                }
                else if (last == null || p.GraceEnd > last.GraceEnd)
                    last = p;
            }
            return running ?? next ?? last;
        }
    }

    // Pays pass rewards into the game state. Items that do not fit are paid as coins at their sell value.
    public class GameStateRewards : IPassRewards
    {
        readonly GameState state;
        readonly ItemCatalog items;
        readonly CosmeticCatalog cosmetics;

        public GameStateRewards(GameState state, ItemCatalog items = null, CosmeticCatalog cosmetics = null)
        {
            this.state = state;
            this.items = items != null ? items : Resources.Load<ItemCatalog>("ItemCatalog");
            this.cosmetics = cosmetics != null ? cosmetics : Resources.Load<CosmeticCatalog>("CosmeticCatalog");
        }

        public int Crystals => state.Wallet.Crystals;

        public bool TrySpendCrystals(int amount) => state.Wallet.TrySpend(Currency.Crystals, amount);

        public bool CanFit(IEnumerable<PassReward> rewards)
        {
            GridInventory scratch = state.Storage.Clone();
            foreach (PassReward r in rewards)
                if (r.kind == "ITEM" && items != null && items.TryGet(r.id, out ItemDefinition item) && scratch.Add(item, r.count) > 0)
                    return false;
            return true;
        }

        public void Grant(PassReward r)
        {
            switch (r.kind)
            {
                case "COINS":
                    state.Wallet.Add(Currency.Coins, r.count);
                    break;
                case "CRYSTALS":
                    state.Wallet.Add(Currency.Crystals, r.count);
                    break;
                case "ITEM":
                    if (items != null && items.TryGet(r.id, out ItemDefinition item))
                    {
                        int left = state.Storage.Add(item, r.count);
                        if (left > 0)
                            state.Wallet.Add(Currency.Coins, left * item.SellValue);
                    }
                    break;
                case "COSMETIC":
                    if (cosmetics != null && cosmetics.TryGet(r.id, out CosmeticDefinition cosmetic))
                        state.Wardrobe.Grant(cosmetic);
                    break;
            }
        }
    }
}
