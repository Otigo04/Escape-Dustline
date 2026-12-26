using System;
using System.Collections.Generic;
using System.IO;
using Dustline.Crafting;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Trading
{
    // The goods the owner of the server has put on the shelves in the portal. Without a word from there a trader sells what
    // his asset says (TraderStock). The last answer stays on the device, so without a net no old prices come back.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class TraderShelves
    {
        // the answer of trade_get
        [Serializable]
        public sealed class Answer
        {
            public int rev;
            public List<Shelf> traders = new List<Shelf>();
        }

        [Serializable]
        public sealed class Shelf
        {
            // of the trader (TraderStock.Id)
            public string id = "";
            // true: only these deals, also when there are none
            public bool own;
            public List<Deal> deals = new List<Deal>();
            // changes when the shelves are filled for everybody; a mark, not a time to compare
            public long restock;
        }

        [Serializable]
        public sealed class Deal
        {
            public string item = "";
            public int count = 1, coins, level = 1;
            // per restock, 0: no limit
            public int limit;
            public List<Pay> pay = new List<Pay>();
        }

        [Serializable]
        public sealed class Pay
        {
            public string item = "";
            public int count = 1;
        }

        public const string FileName = "trade.json";

        static Answer known;
        static string path;
        static ItemCatalog items;

        // the revision that was fetched last, 0: never
        public static int Rev => known != null ? known.rev : 0;
        // an open trader draws its goods again
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Forget();
            Changed = null;
        }

        public static void Forget()
        {
            known = null;
            path = null;
            items = null;
        }

        // The last answer from the device. A file that cannot be read counts as none.
        public static void Open(string folder, ItemCatalog catalog)
        {
            path = Path.Combine(folder, FileName);
            items = catalog;
            try
            {
                known = File.Exists(path) ? JsonUtility.FromJson<Answer>(File.ReadAllText(path)) : null;
            }
            catch (Exception e)
            {
                known = null;
                Debug.LogWarning($"[Trade] {FileName}: {e.Message}");
            }
        }

        public static void Take(Answer answer)
        {
            if (answer == null || answer.traders == null)
                return;
            known = answer;
            try
            {
                if (path != null)
                {
                    File.WriteAllText(path + ".tmp", JsonUtility.ToJson(answer));
                    if (File.Exists(path))
                        File.Delete(path);
                    File.Move(path + ".tmp", path);
                }
            }
            catch (Exception e)
            {
                // it is asked for again at the next start
                Debug.LogWarning($"[Trade] {FileName}: {e.Message}");
            }
            Changed?.Invoke();
        }

        public static Shelf Of(string traderId) => known?.traders?.Find(s => s != null && s.id == traderId);

        // null: the trader sells what the game was built with. required: the level an item needs after all (quests open some early).
        internal static List<TradeOffer> Offers(string traderId, Func<ItemDefinition, int, int> required)
        {
            Shelf shelf = Of(traderId);
            if (shelf == null || !shelf.own || items == null)
                return null;
            var offers = new List<TradeOffer>();
            foreach (Deal deal in shelf.deals ?? new List<Deal>())
            {
                if (deal == null || deal.count <= 0 || !items.TryGet(deal.item, out ItemDefinition item))
                    continue;
                // an item this version does not know: the whole deal goes, or it would be cheaper than meant
                var pay = new List<Ingredient>();
                bool whole = true;
                foreach (Pay part in deal.pay ?? new List<Pay>())
                    if (part != null && part.count > 0 && items.TryGet(part.item, out ItemDefinition good))
                        pay.Add(new Ingredient { item = good, count = part.count });
                    else
                        whole = false;
                if (!whole || deal.coins < 0 || deal.coins == 0 && pay.Count == 0)
                    continue;
                offers.Add(new TradeOffer { Item = item, Count = deal.count, Coins = deal.coins, Pay = pay.ToArray(), RequiredLevel = required(item, Math.Max(1, deal.level)), TraderId = traderId, Limit = Math.Max(0, deal.limit) });
            }
            return offers;
        }

        // The owner has filled the shelves for everybody.
        internal static void Refresh(TraderProgress progress)
        {
            Shelf shelf = Of(progress.id);
            if (shelf == null || shelf.restock == progress.mark)
                return;
            progress.mark = shelf.restock;
            progress.sold.Clear();
        }
    }
}
