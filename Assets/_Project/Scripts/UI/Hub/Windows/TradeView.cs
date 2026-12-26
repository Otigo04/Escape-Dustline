using System.Collections.Generic;
using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Save;
using Dustline.Trading;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The trade screen as in Tarkov: the goods as a grid of tiles with their price, a side panel for the chosen one with the
    // number of deals, and the button. What you buy goes straight into the storage. Barter deals (goods for goods) look the same
    // and show what you hand over. Remembers what is chosen while the window is rebuilt.
    public sealed class TradeView
    {
        // the deal itself, not its place: the list can change while the window is open
        TradeOffer selected;
        ItemDefinition selectedSale;
        GoodsPlace selectedPlace;
        int quantity = 1;

        public bool HasChoice => selected != null;

        public void ClearChoice()
        {
            selected = null;
            quantity = 1;
        }

        // ----- Buying -----

        // post: what the side panel shows while nothing is picked
        public void BuildBuy(VisualElement body, HubContext ctx, TraderStock stock, int level, VisualElement post)
        {
            List<TradeOffer> offers = stock.Offers();
            offers.Sort((a, b) => a.RequiredLevel != b.RequiredLevel ? a.RequiredLevel.CompareTo(b.RequiredLevel) : a.Coins.CompareTo(b.Coins));
            int chosen = selected != null ? offers.FindIndex(selected.Same) : -1;
            if (chosen < 0)
                ClearChoice();

            var root = UiKit.Div("trade");
            PageFit.Fill(body, root, 110f);
            var list = TileList("trade-buy-" + stock.Id, out VisualElement tiles);
            for (int i = 0; i < offers.Count; i++)
            {
                TradeOffer offer = offers[i];
                bool locked = offer.RequiredLevel > level;
                var tile = Tile(offer.Item, offer.Count > 1 ? "x" + offer.Count : null, chosen == i, locked);
                tile.name = "offer-" + offer.Item.Id + (offer.IsBarter ? "-barter" : "");
                if (locked)
                {
                    var padlock = UiKit.Icon(UiKit.UiIcon("ui_lock"), "trade-padlock");
                    padlock.pickingMode = PickingMode.Ignore;
                    tile.Add(padlock);
                }

                // goods for goods: a swap symbol in the corner
                if (offer.IsBarter)
                {
                    var swap = UiKit.Icon(UiKit.UiIcon("act_barter"), "trade-swap");
                    swap.pickingMode = PickingMode.Ignore;
                    tile.Add(swap);
                }

                VisualElement info = tile.Q(className: "trade-info");
                info.Add(locked ? UiKit.Text("Level " + offer.RequiredLevel, "trade-lock") : CostLine(ctx, offer, 1));
                if (!locked && offer.Limit <= 0)
                    tile.Q(className: "trade-look").Add(UiKit.Text("A lot", "trade-stock", "plenty"));
                else if (!locked)
                {
                    int left = TraderRestock.Left(ctx.State, offer, level);
                    tile.EnableInClassList("sold-out", left == 0);
                    tile.Q(className: "trade-look").Add(UiKit.Text(left == 0 ? "Sold out" : $"{left} left", "trade-stock"));
                }
                Audio.UiSounds.Taps(tile);
                tile.RegisterCallback<ClickEvent>(e =>
                {
                    // a second tap on the chosen one lets go of it
                    selected = offer.Same(selected) ? null : offer;
                    quantity = 1;
                    ctx.Host.Rebuild();
                });
                tiles.Add(tile);
            }

            if (offers.Count == 0)
                tiles.Add(WindowParts.Hint("Nothing for sale yet."));

            root.Add(list);

            var side = UiKit.Div("trade-side", "picked");
            if (chosen < 0)
            {
                side.Add(post);
            }
            else
            {
                TradeOffer offer = offers[chosen];
                bool locked = offer.RequiredLevel > level;
                int max = TradeService.MaxDeals(ctx.State, offer, level);
                quantity = Mathf.Clamp(quantity, 1, Mathf.Max(1, max));
                Details(ctx, side, offer.Item, $"In your storage: {ctx.State.CountOwned(offer.Item)}");
                if (offer.IsBarter)
                    side.Add(UiKit.Text("You hand over", "trade-label"));
                side.Add(CostLine(ctx, offer, quantity, true));
                if (offer.Count > 1)
                    side.Add(UiKit.Text($"{offer.Count * quantity} pieces", "trade-label"));
                int limit = TraderRestock.LimitOf(offer, level);
                if (!locked)
                    side.Add(UiKit.Text(limit > 0 ? $"In stock: {TraderRestock.Left(ctx.State, offer, level)} of {limit}" : "In stock: a lot", "trade-label"));
                side.Add(Stepper(ctx, max));

                string label = locked ? "Locked" : max <= 0 ? Reason(ctx, offer, level) : "Buy";
                var buy = UiKit.Btn(label, () => Buy(ctx, stock, offer, level), "btn-primary", "btn-big");
                buy.name = "trade-buy";
                buy.SetEnabled(!locked && max > 0);
                side.Add(buy);
            }

            root.Add(side);
            body.Add(root);
        }

        void Buy(HubContext ctx, TraderStock stock, TradeOffer offer, int level)
        {
            if (!stock.Offers().Exists(offer.Same))
            {
                ctx.Toast("The trader has changed this offer");
                ctx.Host.Rebuild();
                return;
            }
            TradeResult result = TradeService.BuyOffer(ctx.State, offer, quantity, level);
            ctx.Toast(result == TradeResult.Ok ? $"Bought {offer.Item.DisplayName} x{offer.Count * quantity}, now in your storage" : TradeService.Describe(result));
            quantity = 1;
            ctx.Host.Rebuild();
        }

        static string Reason(HubContext ctx, TradeOffer offer, int level)
        {
            TradeResult why = TradeService.Check(ctx.State, offer, 1, level);
            return why == TradeResult.SoldOut ? "Sold out" : why == TradeResult.NotEnoughCoins ? "Not enough coins" : why == TradeResult.NotEnoughItems ? "Goods missing" : why == TradeResult.StorageFull ? "Storage full" : "Buy";
        }

        // The price of the deals: coins and the goods that are handed over, red where something is missing.
        static VisualElement CostLine(HubContext ctx, TradeOffer offer, int deals, bool named = false)
        {
            var line = UiKit.Div("trade-cost");
            if (offer.Coins > 0 || !offer.IsBarter)
                line.Add(WindowParts.Price(offer.Coins * deals, 0, ctx.State.Wallet.CanAfford(Currency.Coins, offer.Coins * deals)));

            foreach (Ingredient pay in offer.Pay)
            {
                if (pay.item == null)
                    continue;

                int need = pay.count * deals;
                var chip = UiKit.Div("trade-pay");
                chip.EnableInClassList("short", ctx.State.CountOwned(pay.item) < need);
                chip.Add(UiKit.ItemIcon(pay.item, "trade-pay-icon"));
                chip.Add(UiKit.Text("x" + need, "trade-pay-count"));
                // beside the grid there is room for the name, and a tap tells more; in a tile it would take the tap of the tile
                if (named)
                {
                    chip.AddToClassList("named");
                    chip.Insert(1, UiKit.Text(pay.item.DisplayName, "trade-pay-name"));
                    ItemInfoCard.Opens(chip, ctx, pay.item, need);
                }
                line.Add(chip);
            }

            return line;
        }

        // ----- Selling -----

        public void BuildSell(VisualElement body, HubContext ctx, Dealer dealer)
        {
            // one tile per item and place, so nobody sells the ammo in his backpack while clearing out the storage.
            // The best first, what is packed for the next raid at the end.
            List<Dealers.Goods> order = Dealers.GoodsFor(ctx.State, dealer);
            order.Sort((a, b) => a.Packed != b.Packed ? a.Packed.CompareTo(b.Packed)
                : ((long)b.Item.SellValue * b.Count).CompareTo((long)a.Item.SellValue * a.Count));
            int chosen = order.FindIndex(g => g.Item == selectedSale && g.Place == selectedPlace);
            if (chosen < 0)
                selectedSale = null;

            var root = UiKit.Div("trade");
            PageFit.Fill(body, root, 110f);
            var list = TileList("trade-sell-" + dealer.BuildingId, out VisualElement tiles);
            for (int i = 0; i < order.Count; i++)
            {
                Dealers.Goods picked = order[i];
                var tile = Tile(picked.Item, "x" + picked.Count, i == chosen, false);
                tile.name = "sale-" + picked.Item.Id + (picked.Place == GoodsPlace.Storage ? "" : "-" + picked.Place.ToString().ToLowerInvariant());
                VisualElement info = tile.Q(className: "trade-info");
                int single = ctx.State.SalePrice(picked.Item, 1, picked.Place);
                // one round is worth less than a coin: the price of all of them, not a zero
                if (single == 0 && picked.Count > 1)
                    info.Add(UiKit.Text($"All {picked.Count}", "trade-place"));
                info.Add(WindowParts.Price(single > 0 ? single : ctx.State.SalePrice(picked.Item, picked.Count, picked.Place)));
                if (picked.Place != GoodsPlace.Storage)
                    info.Add(UiKit.Text(PlaceName(picked.Place), "trade-place"));
                Audio.UiSounds.Taps(tile);
                tile.RegisterCallback<ClickEvent>(e =>
                {
                    selectedSale = picked.Item;
                    selectedPlace = picked.Place;
                    quantity = single > 0 ? 1 : picked.Count;
                    ctx.Host.Rebuild();
                });
                tiles.Add(tile);
            }

            if (order.Count == 0)
                tiles.Add(WindowParts.Hint($"You have nothing that I buy. Bring me {Dealers.Describe(dealer.Buys)}."));
            root.Add(list);

            var side = UiKit.Div("trade-side", "picked");
            int worth = Dealers.ValueOfAll(ctx.State, dealer);
            if (selectedSale == null)
            {
                side.Add(UiKit.Text($"Buys {Dealers.Describe(dealer.Buys)}", "trade-title"));
                side.Add(UiKit.Text(order.Count > 0 ? "Pick what you want to sell." : "", "gv-hint"));
            }
            else
            {
                int have = order[chosen].Count;
                quantity = Mathf.Clamp(quantity, 1, have);
                Details(ctx, side, selectedSale, $"In your {PlaceName(selectedPlace).ToLowerInvariant()}: {have}");
                var get = UiKit.Div("trade-get");
                get.Add(UiKit.Text("You get", "trade-label"));
                get.Add(WindowParts.Price(ctx.State.SalePrice(selectedSale, quantity, selectedPlace)));
                side.Add(get);
                string hint = SellHint(ctx.State, selectedSale, quantity, selectedPlace);
                if (!string.IsNullOrEmpty(hint))
                    side.Add(UiKit.Text(hint, "trade-note"));
                side.Add(Stepper(ctx, have));
                var sell = UiKit.Btn("Sell", () =>
                {
                    Paid(ctx, Dealers.Sell(ctx.State, dealer, selectedSale, quantity, selectedPlace));
                    quantity = 1;
                    ctx.Host.Rebuild();
                }, "btn-primary", "btn-big");
                sell.name = "trade-sell";
                side.Add(sell);
            }

            if (worth > 0)
            {
                var all = UiKit.Btn($"Sell everything  ({worth} c)", () =>
                {
                    Paid(ctx, Dealers.SellAll(ctx.State, dealer));
                    selectedSale = null;
                    ctx.Host.Rebuild();
                }, "btn-accent", "btn-small");
                all.name = "sell-everything";
                side.Add(all);
                if (order.Exists(g => g.Packed))
                    side.Add(UiKit.Text("Packed supplies and gear stay with you", "trade-note"));
                else if (order.Exists(g => !Dealers.SoldWithAll(ctx.State, g)))
                    side.Add(UiKit.Text("Blueprints you can still learn stay with you", "trade-note"));
            }

            root.Add(side);
            body.Add(root);
        }

        static string PlaceName(GoodsPlace place) =>
            place == GoodsPlace.Backpack ? "Backpack" : place == GoodsPlace.Safe ? "Safe container" : "Storage";

        // "+0.9 % Renown, +5 % Perk": what raises the price.
        public static string SellHint(GameState state, ItemDefinition item, int count, GoodsPlace place = GoodsPlace.Storage)
        {
            int permille = state.Renown.SellBonus;
            int perk = state.SellBonus - permille;
            string renown = permille > 0 ? $"+{permille / 10f:0.#} % Renown" : null;
            if (perk > 0)
                renown = (renown != null ? renown + ", " : "") + $"+{perk / 10f:0.#} % Perk";
            float wear = WornWear(state, item, place);
            if (wear <= 0f)
                return renown;

            string worn = $"worn: -{Mathf.RoundToInt((1f - GearWear.SellFactor(wear)) * 100f)} %";
            return renown == null ? worn : renown + ", " + worn;
        }

        // The wear of the piece that would be sold first (0 when new or not gear).
        static float WornWear(GameState state, ItemDefinition item, GoodsPlace place)
        {
            foreach (GridInventory.Entry entry in state.GoodsAt(place).InTakeOrder())
                if (entry.Item == item)
                    return entry.Wear;
            return 0f;
        }

        static void Paid(HubContext ctx, int coins)
        {
            if (coins > 0)
                ctx.CoinBurst?.Invoke(coins);
        }

        // ----- Parts -----

        // picking a tile rebuilds the window: the list keeps its place (one per trader and buy/sell)
        static ScrollView TileList(string key, out VisualElement tiles)
        {
            var list = new ScrollView(ScrollViewMode.Vertical);
            DragScroll.Keep(list, key);
            list.AddToClassList("trade-list");
            // whole rows only (FitRows), nothing is cut at the edge
            list.AddToClassList(ScrollLook.NoFadeClass);
            list.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            list.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            list.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            DragScroll.Enable(list);
            // the wrapping rows need their own element: right in the scroll view they are squeezed into its height and cannot scroll
            tiles = UiKit.Div("trade-flow");
            list.Add(tiles);
            VisualElement flow = tiles;
            list.contentViewport.RegisterCallback<GeometryChangedEvent>(e => FitRows(flow, e.newRect.height));
            return list;
        }

        const int LongName = 17;   // letters that fit on one line of a tile
        const float TileGap = 10f, LowestTile = 180f;

        // Tiles as high as it takes for whole rows to fill the list: none is cut off at the lower edge.
        public static float TileHeight(float room)
        {
            int rows = Mathf.Max(1, Mathf.FloorToInt(room / (LowestTile + TileGap)));
            return Mathf.Floor(room / rows) - TileGap;
        }

        static void FitRows(VisualElement flow, float room)
        {
            if (float.IsNaN(room) || room <= 0f)
                return;
            float height = TileHeight(room);
            foreach (VisualElement tile in flow.Children())
                if (tile.ClassListContains("trade-tile"))
                    tile.style.height = height;
        }

        // Every list has it from DragScroll.Enable by now; kept for the pages that still ask for it.
        internal static void ScrollBar(ScrollView list) => ScrollLook.Apply(list);

        // One item of the grid in its rarity frame: name on top, picture and count on the left, price on the right.
        static VisualElement Tile(ItemDefinition item, string count, bool selected, bool locked)
        {
            var tile = UiKit.Div("trade-tile");
            UiKit.Frame(tile, item.Rarity);
            tile.EnableInClassList("selected", selected);
            tile.EnableInClassList("locked", locked);
            var look = UiKit.Div("trade-look");
            var icon = UiKit.ItemIcon(item, "trade-icon");
            look.Add(icon);
            if (count != null)
                icon.Add(UiKit.Text(count, "trade-count"));
            tile.Add(look);
            var info = UiKit.Div("trade-info");
            var name = UiKit.Text(item.DisplayName, "trade-name");
            name.style.color = RarityColors.Get(item.Rarity);
            // "Compactor's Scrap Launcher" takes two lines
            name.EnableInClassList("long", item.DisplayName.Length > LongName);
            tile.Insert(0, name);
            tile.Add(info);
            return tile;
        }

        // The chosen item: picture, name and how many the player has in one row, below it all that is known about it.
        static void Details(HubContext ctx, VisualElement side, ItemDefinition item, string owned)
        {
            var head = UiKit.Div("trade-pick");
            head.Add(UiKit.ItemIcon(item, "trade-big-icon"));
            var text = UiKit.Div("trade-pick-text");
            var name = UiKit.Text(item.DisplayName, "trade-title");
            name.style.color = RarityColors.Get(item.Rarity);
            name.EnableInClassList("long", item.DisplayName.Length > LongName);
            text.Add(name);
            text.Add(UiKit.Text(owned, "trade-label"));
            head.Add(text);
            side.Add(head);
            side.Add(WindowParts.About(item, "trade-about", ctx));
        }

        // minus, the number of deals, plus and the most that is possible
        VisualElement Stepper(HubContext ctx, int max)
        {
            var row = UiKit.Div("trade-qty");
            var minus = UiKit.Btn("-", () => { quantity = Mathf.Max(1, quantity - 1); ctx.Host.Rebuild(); }, "btn-small");
            minus.name = "qty-minus";
            minus.SetEnabled(quantity > 1);
            var plus = UiKit.Btn("+", () => { quantity = Mathf.Min(Mathf.Max(1, max), quantity + 1); ctx.Host.Rebuild(); }, "btn-small");
            plus.name = "qty-plus";
            plus.SetEnabled(quantity < max);
            var most = UiKit.Btn("Max", () => { quantity = Mathf.Max(1, max); ctx.Host.Rebuild(); }, "btn-small", "btn-accent");
            most.name = "qty-max";
            most.SetEnabled(quantity < max);
            row.Add(minus);
            row.Add(UiKit.Text(quantity.ToString(), "trade-qty-value"));
            row.Add(plus);
            row.Add(most);
            return row;
        }
    }
}
