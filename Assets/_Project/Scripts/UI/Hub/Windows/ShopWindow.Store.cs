using System;
using Dustline.BaseBuilding;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Mastery;
using Dustline.Store;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The SHOP category: bundles and crystals for real money, crates for crystals.
    public partial class ShopWindow
    {
        // ----- Bundles for real money -----

        // Every bundle opens its full contents first; the button that buys is only there.
        void BuildBundles(VisualElement body)
        {
            OfferStore store = GameStore.Current;
            body.Add(Head(ShopTab.Bundles));
            body.Add(Status(store, true));

            var row = DragScroll.Carousel("shop-bundles-row");
            foreach (StoreBundle bundle in StoreBundles.All)
                row.Add(BundleCard(store, bundle));
            body.Add(row);
        }

        VisualElement BundleCard(OfferStore store, StoreBundle bundle)
        {
            bool owned = store.Owns(bundle);
            var card = UiKit.Div("store-card", "bundle-card");
            card.EnableInClassList("founder", bundle.HasPermanent);
            card.Add(UiKit.Icon(Resources.Load<Sprite>("Icons/" + bundle.Icon), "bundle-icon"));
            card.Add(UiKit.Text(bundle.Name, "store-name"));
            card.Add(UiKit.Text(bundle.About, "store-about"));
            card.Add(UiKit.Text(Limit(bundle), "bundle-limit"));
            card.Add(UiKit.Text(owned ? bundle.OneTime ? "OWNED" : "BOUGHT" : store.IsDeferred(bundle) ? "Waiting for approval" : store.Price(bundle) ?? "Not available", "bundle-price"));
            var open = UiKit.Btn("What is inside", () => ShowBundle(store, bundle), "btn-accent", "crystal-buy", "plain");
            open.name = "bundle-" + bundle.Sku.Substring(bundle.Sku.LastIndexOf('_') + 1);
            card.Add(open);
            return card;
        }

        static string Limit(StoreBundle bundle) => bundle.OneTime ? "Once per store account" : bundle.OncePerSave ? "Once per game" : "";

        // The exact contents, the rules and the price.
        void ShowBundle(OfferStore store, StoreBundle bundle)
        {
            var panel = UiKit.Div("odds", "bundle-view");
            panel.Add(UiKit.Text(bundle.Name, "gv-title"));

            var columns = UiKit.Div("odds-columns");
            if (bundle.HasPermanent)
            {
                var good = UiKit.Div("odds-column");
                good.Add(UiKit.Text("Yours for good", "odds-title"));
                if (bundle.Skin != null)
                    good.Add(SkinStage(bundle.Skin));
                good.Add(PermanentList(bundle));
                columns.Add(good);
            }

            var once = UiKit.Div("odds-column");
            once.Add(UiKit.Text("Supplies", "odds-title"));
            var list = new ScrollView(ScrollViewMode.Vertical);
            list.AddToClassList("odds-list");
            list.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            DragScroll.Enable(list);
            if (bundle.Crystals > 0)
                list.Add(PartRow(UiKit.UiIcon("ui_crystal"), "Crystals", bundle.Crystals, new Color(0.47f, 0.84f, 1f)));
            foreach (BundlePart crate in bundle.Crates)
            {
                CrateType type = Crates.Get(crate.Id);
                VisualElement row = PartRow(Resources.Load<Sprite>("Icons/crate_" + crate.Id), type?.Name ?? crate.Id, crate.Count, type?.Color ?? Color.white);
                // random contents: the chances are one tap away before the purchase, too
                if (type != null)
                    row.Add(UiKit.Btn("Odds", () => ShowOdds(type, () => ShowBundle(store, bundle)), "btn-small", "plain"));
                list.Add(row);
            }
            foreach (BundlePart part in bundle.Items)
                if (Ctx.Items != null && Ctx.Items.TryGet(part.Id, out ItemDefinition item))
                    list.Add(PartRow(item.Icon, item.IsEquipment ? $"{item.DisplayName} ({item.Rarity})" : item.DisplayName, part.Count, RarityColors.Get(item.Rarity)));
            once.Add(list);
            columns.Add(once);
            panel.Add(columns);

            string rules = "Items arrive in your mailbox and wait there until you have room. They are ordinary gear: packed in your backpack they are lost when you die in a raid, worn gear stays but wears down.";
            if (bundle.OneTime)
                rules = "Can be bought once. \"Yours for good\" is never lost and comes back with Restore purchases; supplies are handed out once and do not come back. " + rules;
            else if (bundle.OncePerSave)
                rules = "Can be bought once per game. It cannot be restored: after a reinstall or a new game its contents are gone, and it can be bought again for the full price. " + rules;
            else
                rules = "Can be bought as often as you like. It cannot be restored. " + rules;
            panel.Add(UiKit.Text(rules, "store-about", "bundle-rules"));

            var buttons = UiKit.Div("popup-buttons");
            buttons.Add(UiKit.Btn("Not now", Ctx.Host.HidePopup, "btn-small", "plain"));
            string price = store.Price(bundle);
            var buy = UiKit.Btn(store.Owns(bundle) ? bundle.OneTime ? "Owned" : "Bought" : price != null ? "Buy for " + price : "Not available", () =>
            {
                Ctx.Host.HidePopup();
                BuyOffer(store, bundle);
            }, "btn-accent", "plain", "bundle-buy");
            buy.name = "bundle-buy";
            buy.SetEnabled(price != null && store.Buying == null && !store.Owns(bundle) && !(bundle.Limited && store.IsDeferred(bundle)));
            buttons.Add(buy);
            panel.Add(buttons);
            Ctx.Host.OnPopupDismissed(DisposePreview);
            Ctx.Host.ShowPopup(panel);
        }

        VisualElement PermanentList(StoreBundle bundle)
        {
            var list = UiKit.Div();
            WeaponSkin skin = WeaponSkins.Find(bundle.Skin);
            if (skin != null)
                list.Add(UiKit.Text($"{skin.Name} skin for every weapon, also weapons that come later", "odds-name"));
            foreach (string id in bundle.Outfit)
                if (Ctx.Cosmetics != null && Ctx.Cosmetics.TryGet(id, out Profile.CosmeticDefinition piece))
                    list.Add(PartRow(Resources.Load<Sprite>("Icons/" + id), piece.DisplayName, 1, RarityColors.Get(piece.Rarity)));
            if (bundle.PlayerTitle != null)
                list.Add(UiKit.Text($"Title \"{bundle.PlayerTitle}\"", "odds-name"));
            return list;
        }

        static VisualElement PartRow(Sprite icon, string text, int count, Color color)
        {
            var row = UiKit.Div("odds-row", "bundle-row");
            row.Add(UiKit.Icon(icon, "bundle-part-icon"));
            var name = UiKit.Text(count > 1 ? $"{Number(count)} x {text}" : text, "odds-name", "bundle-part-name");
            name.style.color = color;
            row.Add(name);
            return row;
        }

        // The skin on the weapon in hand, turning.
        WeaponPreview preview;
        IVisualElementScheduledItem ticker;

        VisualElement SkinStage(string skinId)
        {
            var stage = UiKit.Div("bundle-stage");
            ItemDefinition weapon = Ctx.State.Equipment.WeaponItem;
            if (weapon == null)
                return stage;
            preview ??= new WeaponPreview();
            preview.Show(weapon, WeaponSkins.Find(skinId));
            stage.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(preview.Texture));
            ticker?.Pause();
            ticker = stage.schedule.Execute(() => preview?.Tick(Time.unscaledDeltaTime)).Every(16);
            return stage;
        }

        void DisposePreview()
        {
            ticker?.Pause();
            ticker = null;
            preview?.Dispose();
            preview = null;
        }

        // ----- Crystals for real money -----

        // Amount, bonus, sum and the price of the store on every card, all cards alike: nothing is pushed.
        void BuildCrystals(VisualElement body)
        {
            OfferStore store = GameStore.Current;
            body.Add(Head(ShopTab.Crystals));

            body.Add(Status(store, false));

            var row = DragScroll.Carousel("shop-crystals-row");
            foreach (CrystalPack pack in CrystalPacks.All)
                row.Add(PackCard(store, pack));
            body.Add(row);

            body.Add(UiKit.Text("One-time purchase, paid through the store of your phone. Crystals buy crates, the season pass, decorations and waiting time. "
                + "You also earn them by playing. They are kept in the save on this device.", "crystal-note"));
        }

        // What the store is doing, with the button that helps.
        VisualElement Status(OfferStore store, bool restore)
        {
            var status = UiKit.Div("crystal-status");
            status.Add(UiKit.Text(StatusText(store), "crystal-status-text"));
            if (store.State == StoreState.Unavailable)
            {
                var again = UiKit.Btn("Try again", store.Connect, "btn-small", "plain");
                again.name = "store-retry";
                status.Add(again);
            }
            else if (restore && store.State == StoreState.Ready)
            {
                var button = UiKit.Btn("Restore purchases", store.Restore, "btn-small", "plain", "store-restore");
                button.name = "store-restore";
                button.SetEnabled(!store.Restoring);
                status.Add(button);
            }
            return status;
        }

        static string StatusText(OfferStore store)
        {
            if (store.WaitingCount > 0)
                return "A purchase is being booked...";
            if (store.Buying != null || store.Restoring)
                return "Waiting for the store...";
            switch (store.State)
            {
                case StoreState.Ready: return store.IsTest ? "TEST STORE: no real money, development build only" : "";
                case StoreState.Connecting: return "Connecting to the store...";
                case StoreState.Unavailable: return "The store cannot be reached. Nothing can be bought right now.";
                default: return "Nothing is on sale for real money in this version.";
            }
        }

        VisualElement PackCard(OfferStore store, CrystalPack pack)
        {
            var card = UiKit.Div("store-card", "crystal-card");
            card.Add(UiKit.Icon(UiKit.UiIcon("ui_crystal"), "crystal-icon"));
            card.Add(UiKit.Text(Number(pack.Amount), "crystal-amount"));
            card.Add(UiKit.Text(pack.Bonus > 0 ? $"+{Number(pack.Bonus)} bonus" : "", "crystal-bonus"));
            card.Add(UiKit.Text($"{Number(pack.CrystalTotal)} crystals in total", "store-about"));

            string price = store.Price(pack);
            var buy = UiKit.Btn(price ?? "Not available", () => BuyOffer(store, pack), "btn-accent", "crystal-buy", "plain");
            buy.name = "crystals-" + pack.Amount;
            buy.SetEnabled(price != null && store.Buying == null);
            card.Add(buy);
            card.Add(UiKit.Text(store.IsDeferred(pack) ? "Waiting for approval" : "", "crystal-wait"));
            return card;
        }

        static string Number(int n) => n.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);

        void BuyOffer(OfferStore store, StoreOffer offer)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (store.IsTest)
            {
                AskTestStore(store, offer);
                return;
            }
#endif
            StartPurchase(store, offer);
        }

        void StartPurchase(OfferStore store, StoreOffer offer)
        {
            BuyResult result = store.Buy(offer);
            if (result == BuyResult.Busy)
                Ctx.Toast("Another purchase is still open");
            else if (result == BuyResult.AlreadyOwned)
                Ctx.Toast(OfferStore.Describe(StoreFailure.AlreadyOwned));
            else if (result == BuyResult.Unavailable)
                Ctx.Toast(OfferStore.Describe(StoreFailure.Unavailable));
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // stands in for the payment sheet of the phone
        void AskTestStore(OfferStore store, StoreOffer offer)
        {
            var panel = UiKit.Div("popup-card", "pass-popup");
            panel.Add(UiKit.Text("Test store", "popup-name"));
            panel.Add(UiKit.Text($"{offer.Sku}\n{store.Price(offer)}, no real money. What should the store answer?", "popup-text"));
            var buttons = UiKit.Div("popup-buttons");
            foreach (TestStore.Answer answer in Enum.GetValues(typeof(TestStore.Answer)))
            {
                TestStore.Answer value = answer;
                var button = UiKit.Btn(value.ToString(), () =>
                {
                    TestStore.Next = value;
                    Ctx.Host.HidePopup();
                    StartPurchase(store, offer);
                }, "btn-small", "plain");
                button.name = "test-store-" + value.ToString().ToLowerInvariant();
                buttons.Add(button);
            }
            panel.Add(buttons);
            Ctx.Host.ShowPopup(panel);
        }
#endif

        // ----- Crates for crystals -----

        VisualElement CrateCard(CrateType crate)
        {
            var card = UiKit.Div("store-card", "crate-card");
            card.style.borderTopColor = card.style.borderBottomColor = card.style.borderLeftColor = card.style.borderRightColor = crate.Color;
            card.Add(UiKit.Icon(Resources.Load<Sprite>("Icons/crate_" + crate.Id), "crate-icon"));
            var name = UiKit.Text(crate.Name, "store-name");
            name.style.color = crate.Color;
            card.Add(name);
            card.Add(UiKit.Text(crate.Blurb, "store-about"));
            card.Add(UiKit.Text($"{CrateType.RewardsPerCrate} rewards", "store-state"));
            int paid = Ctx.State.StoreSave.Crates(crate.Id);
            if (paid > 0)
                card.Add(UiKit.Text($"{paid} paid already", "store-state"));
            else
                card.Add(WindowParts.Price(0, crate.Price, Ctx.State.Wallet.CanAfford(Currency.Crystals, crate.Price)));

            var buttons = UiKit.Div("crate-buttons");
            buttons.Add(UiKit.Btn("Odds", () => ShowOdds(crate), "btn-small"));
            var open = UiKit.Btn("Open!", () =>
            {
                if (Crates.CanOpen(crate, Ctx.State))
                    openCrate(crate);
                else
                    WindowParts.ShowMissingCrystals(Ctx, crate.Name, crate.Price);
            }, "btn-accent");
            open.name = "crate-" + crate.Id;
            buttons.Add(open);
            card.Add(buttons);
            return card;
        }

        void ShowOdds(CrateType crate, Action done = null)
        {
            var panel = UiKit.Div("odds");
            panel.Add(UiKit.Text(crate.Name, "gv-title"));

            // everything that can come out with its chance, for both kinds of draw
            var columns = UiKit.Div("odds-columns");
            columns.Add(OddsColumn(crate, crate.Guaranteed, $"1 reward, {crate.Guaranteed} or better"));
            columns.Add(OddsColumn(crate, Rarity.Common, $"{CrateType.RewardsPerCrate - 1} more rewards, each"));
            panel.Add(columns);

            panel.Add(UiKit.Text("Outfits you already own turn into coins. Items that do not fit into your storage go to the mailbox.", "store-about"));
            panel.Add(UiKit.Btn("OK", done ?? Ctx.Host.HidePopup, "btn-small", "btn-primary"));
            Ctx.Host.ShowPopup(panel);
        }

        VisualElement OddsColumn(CrateType crate, Rarity atLeast, string title)
        {
            var column = UiKit.Div("odds-column");
            column.Add(UiKit.Text(title, "odds-title"));
            var list = new ScrollView(ScrollViewMode.Vertical);
            list.AddToClassList("odds-list");
            list.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            DragScroll.Enable(list);
            foreach (var (drop, chance) in CrateOdds.PerReward(crate, atLeast))
            {
                var row = UiKit.Div("odds-row");
                string count = drop.Min == drop.Max ? drop.Max > 1 ? $" x{drop.Max}" : "" : $" x{drop.Min}-{drop.Max}";
                var name = UiKit.Text(DropName(drop) + count, "odds-name");
                name.style.color = RarityColors.Get(RealRarity(drop));
                row.Add(name);
                row.Add(UiKit.Text(CrateOdds.Percent(chance), "odds-chance"));
                list.Add(row);
            }
            column.Add(list);
            return column;
        }

        // the rarity of the item itself, a crate rates some of its piles higher
        Rarity RealRarity(CrateDrop drop) =>
            drop.Kind == CrateRewardKind.Item && Ctx.Items != null && Ctx.Items.TryGet(drop.Id, out ItemDefinition item) ? item.Rarity : drop.Rarity;

        string DropName(CrateDrop drop)
        {
            switch (drop.Kind)
            {
                case CrateRewardKind.Coins:
                    return "Coins";
                case CrateRewardKind.Cosmetic:
                    return Ctx.Cosmetics != null && Ctx.Cosmetics.TryGet(drop.Id, out Profile.CosmeticDefinition cosmetic) ? cosmetic.DisplayName : drop.Id;
                case CrateRewardKind.Decoration:
                    foreach (DecorationDefinition d in catalog.Decorations)
                        if (d != null && d.Id == drop.Id)
                            return d.DisplayName;
                    return drop.Id;
                default:
                    return Ctx.Items != null && Ctx.Items.TryGet(drop.Id, out ItemDefinition item) ? item.DisplayName : drop.Id;
            }
        }
    }
}
