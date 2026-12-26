using System;
using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Orders;
using Dustline.Pass;
using Dustline.Profile;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The gift button: the daily reward, the season pass and its challenges in one window (battle pass spec, section 7).
    // The layout has fixed sizes so nothing jumps when a reward is claimed. Style in Resources/UI/Pass.uss.
    public class GiftWindow : HubWindow
    {
        // new values go at the end: the last tab is saved as a number (SavedPass.lastTab)
        public enum Tab { Daily, Pass, Challenges, Orders }

        Tab tab;
        readonly bool withElder;
        bool jumped;
        bool summaryShown;
        // the order whose reroll waits for the second tap (it would lose progress)
        string rerollArmed;

        // withElder: opened at the camp elder (speech bubble, daily tab). Without a tab: the one that was open last.
        public GiftWindow(Tab? tab = null, bool withElder = false)
        {
            this.withElder = withElder;
            PassService pass = SeasonPass.Current;
            if (tab.HasValue)
                this.tab = tab.Value;
            else if (pass != null && pass.Save.lastTab >= 0)
                this.tab = (Tab)Mathf.Clamp(pass.Save.lastTab, 0, 3);
            else
                this.tab = pass != null && pass.Phase == PassPhase.Active && !Save.GameSession.Current.Daily.CanClaim(Today) ? Tab.Pass : Tab.Daily;
            this.tab = Available(this.tab, pass, DailyOrders.Current);
        }

        // Pass tabs need a season, the orders tab the order files; else the daily bonus.
        static Tab Available(Tab tab, PassService pass, OrderBoard orders)
        {
            if (tab == Tab.Orders)
                return orders != null ? tab : Tab.Daily;
            if (tab == Tab.Pass || tab == Tab.Challenges)
                return pass != null ? tab : Tab.Daily;
            return tab;
        }

        public override string Title => "Gifts";
        public override bool Wide => true;
        public override string Speaker => withElder ? "Mara (Camp Elder)" : null;

        public override string Speech
        {
            get
            {
                if (!withElder)
                    return null;
                return Ctx.State.Daily.CanClaim(Today) ? "Back again? Good. Take what the camp owes you today." : "Come back tomorrow. The camp gives to those who keep showing up.";
            }
        }

        static int Today => DailyBonus.DayNumber(DateTime.UtcNow);

        // The number on the gift button: daily reward, claimable tiers, finished challenges and orders, loyalty chests.
        public static int Pending(Save.GameState state)
        {
            int n = state.Daily.CanClaim(Today) ? 1 : 0;
            PassService pass = SeasonPass.Current;
            OrderBoard orders = DailyOrders.Current;
            return n + (pass != null ? pass.PendingCount : 0) + (orders != null ? OrdersWaiting(orders) : 0);
        }

        static int OrdersWaiting(OrderBoard orders) => orders.Pending + orders.Save.loyaltyChests;

        public override void Build(VisualElement body)
        {
            body.AddToClassList("gift-body");
            PassService pass = SeasonPass.Current;
            OrderBoard orders = DailyOrders.Current;
            tab = Available(tab, pass, orders);

            var bar = UiKit.Div("inv-bar", "gift-bar");
            var tabs = UiKit.Div("tabs");
            AddTab(tabs, Tab.Daily, "Daily Bonus", Ctx.State.Daily.CanClaim(Today) ? 1 : 0);
            if (orders != null)
                AddTab(tabs, Tab.Orders, "Orders", OrdersWaiting(orders));
            if (pass != null)
            {
                int tasks = pass.TasksPending;
                AddTab(tabs, Tab.Pass, "Season Pass", pass.PendingCount - tasks);
                AddTab(tabs, Tab.Challenges, "Challenges", tasks);
            }
            bar.Add(tabs);
            bar.Add(UiKit.Div("spacer"));
            if (pass != null && pass.Phase == PassPhase.Active)
                bar.Add(Chip("ui_crystal", Ctx.State.Wallet.Crystals.ToString(), "gift-crystals"));
            body.Add(bar);

            switch (tab)
            {
                case Tab.Pass: BuildPass(body, pass); break;
                case Tab.Challenges: BuildChallenges(body, pass); break;
                case Tab.Orders: BuildOrders(body, orders); break;
                default: BuildDaily(body, pass); break;
            }

            if (pass != null && !summaryShown && pass.LastSettlement.Count > 0)
            {
                summaryShown = true;
                ShowSettlement(pass);
            }
        }

        void AddTab(VisualElement tabs, Tab value, string label, int count)
        {
            var b = UiKit.Btn(label, () =>
            {
                tab = value;
                PassService pass = SeasonPass.Current;
                if (pass != null)
                    pass.Save.lastTab = (int)value;
                Ctx.Host.Rebuild();
            }, "tab", "plain");
            b.name = "gift-tab-" + value.ToString().ToLowerInvariant();
            b.EnableInClassList("selected", value == tab);
            // the count sits next to the button, not inside it: a child would change the size of the tab
            var holder = UiKit.Div("gift-tab");
            holder.Add(b);
            if (count > 0)
            {
                var badge = UiKit.Text(count.ToString(), "gift-tab-count");
                badge.pickingMode = PickingMode.Ignore;
                holder.Add(badge);
            }
            tabs.Add(holder);
        }

        static VisualElement Chip(string icon, string text, params string[] classes)
        {
            var chip = UiKit.Div(classes);
            chip.AddToClassList("gift-chip");
            chip.Add(UiKit.Icon(UiKit.UiIcon(icon), "gift-chip-icon"));
            chip.Add(UiKit.Text(text, "gift-chip-text"));
            return chip;
        }

        // ----- Daily bonus (the old daily window, behaviour unchanged) -----

        void BuildDaily(VisualElement body, PassService pass)
        {
            DailyBonus daily = Ctx.State.Daily;
            bool canClaim = daily.CanClaim(Today);
            int next = daily.NextDay(Today);

            var head = UiKit.Div("gift-daily-head");
            head.Add(UiKit.Text($"Streak: {daily.Streak} {UiKit.Plural(daily.Streak, "day", "days")}", "section-title"));
            head.Add(UiKit.Div("spacer"));
            if (pass != null && pass.Phase == PassPhase.Active && SourceSp(pass, "daily_claim") > 0)
                head.Add(UiKit.Text($"+{SourceSp(pass, "daily_claim")} SP Season Pass", "gift-daily-sp"));
            body.Add(head);

            var days = UiKit.Div("days");
            for (int day = 1; day <= DailyBonus.CycleLength; day++)
            {
                var card = UiKit.Div("day");
                bool done = canClaim ? day < next : day <= daily.Streak;
                bool today = canClaim && day == next;
                card.EnableInClassList("done", done);
                card.EnableInClassList("today", today);

                card.Add(UiKit.Text($"Day {day}", "day-title"));
                card.Add(UiKit.Icon(UiKit.UiIcon(DailyBonus.CrystalsFor(day) > 0 ? "ui_crystal" : "ui_coin"), "day-icon"));
                card.Add(UiKit.Text(DailyBonus.CoinsFor(day, Ctx.State.DailyExtraPercent).ToString(), "day-value"));
                if (DailyBonus.CrystalsFor(day) > 0)
                    card.Add(UiKit.Text($"+{DailyBonus.CrystalsFor(day)} crystals", "day-bonus"));
                if (done)
                    card.Add(WindowParts.Tag("Claimed", "tag-ok"));
                days.Add(card);
            }
            body.Add(days);
            UiKit.PopChildren(days, 45);

            var claim = UiKit.Btn(canClaim ? "Claim reward" : "Come back tomorrow", ClaimDaily, "btn-primary", "btn-big");
            claim.name = "gift-daily-claim";
            claim.SetEnabled(canClaim);
            claim.style.marginTop = 24;
            body.Add(claim);
        }

        static int SourceSp(PassService pass, string ev)
        {
            foreach (PassSource s in pass.Pack.season_pass.sp.sources)
                if (s.@event == ev)
                    return s.sp;
            return 0;
        }

        void ClaimDaily()
        {
            int extra = Ctx.State.DailyExtraPercent;
            int day = Ctx.State.Daily.Claim(Today, Ctx.State.Wallet, extra);
            if (day <= 0)
                return;

            int crystals = DailyBonus.CrystalsFor(day);
            Ctx.Toast(crystals > 0 ? $"Day {day}: +{DailyBonus.CoinsFor(day, extra)} coins and +{crystals} crystals" : $"Day {day}: +{DailyBonus.CoinsFor(day, extra)} coins");
            Progress.Emit("daily_claim");
            Ctx.State.NotifySettingsChanged();
        }

        // ----- Season pass -----

        void BuildPass(VisualElement body, PassService pass)
        {
            PassPhase phase = pass.Phase;
            var head = UiKit.Div("pass-head");

            var title = UiKit.Div("pass-title");
            title.Add(UiKit.Text(pass.Pack.DisplayName.ToUpperInvariant(), "pass-season"));
            title.Add(UiKit.Text(phase == PassPhase.Upcoming ? "Starts in " + Duration(pass.UntilStart)
                : phase == PassPhase.Grace ? "Ended. Claim within " + Duration(pass.TimeLeft)
                : phase == PassPhase.Over ? "Season over" : Duration(pass.TimeLeft) + " left", "pass-time"));
            head.Add(title);

            var tierBadge = UiKit.Div("pass-tier-badge");
            tierBadge.Add(UiKit.Text("TIER", "pass-tier-caption"));
            tierBadge.Add(UiKit.Text(pass.Tier.ToString(), "pass-tier-number"));
            head.Add(tierBadge);

            var progress = UiKit.Div("pass-progress");
            var (into, size) = pass.TierProgress;
            bool finished = pass.Tier >= pass.Pack.TierCount;
            var track = UiKit.Div("bar-track", "tall", "pass-track");
            var fill = UiKit.Div("bar-fill", "pass-fill");
            fill.style.width = Length.Percent(size > 0 ? Mathf.Clamp01(into / (float)size) * 100f : 0f);
            track.Add(fill);
            progress.Add(track);
            string next = finished ? $"Overflow {pass.Overflow} / {pass.Pack.season_pass.overflow.max}" : $"to tier {pass.Tier + 1}";
            progress.Add(UiKit.Text($"{into} / {size} SP  {next}", "pass-sp"));
            string today = $"Today {pass.TodaySp} / {pass.DailyCap} SP";
            if (pass.CatchingUp)
                today += "   catch-up x" + pass.Pack.season_pass.sp.catchup.mult.ToString("0.##");
            progress.Add(UiKit.Text(today, "pass-today"));
            head.Add(progress);

            var buttons = UiKit.Div("pass-buttons");
            if (!pass.Save.premium)
            {
                var unlock = IconBtn($"Premium  {pass.PremiumPrice}", "ui_crystal", () => ShowPremium(pass), "btn-accent");
                unlock.name = "pass-premium";
                unlock.SetEnabled(pass.CanBuyPremium);
                buttons.Add(unlock);
            }
            else
            {
                VisualElement on = Chip("ui_check", "PREMIUM", "pass-premium-on");
                Audio.UiSounds.Taps(on);
                on.RegisterCallback<ClickEvent>(_ => ShowPremium(pass));
                buttons.Add(on);
            }

            var skip = IconBtn($"Skip tier  {pass.SkipPrice}", "ui_crystal", () => ShowSkip(pass), "btn-small");
            skip.name = "pass-skip";
            // stays open without enough crystals: the card says how many are missing
            skip.SetEnabled(pass.CheckSkip() == PassResult.Ok || pass.CheckSkip() == PassResult.NotEnoughCrystals);
            buttons.Add(skip);
            head.Add(buttons);
            body.Add(head);

            // the two tracks: labels on the left, one column per tier, swiped sideways
            var ladder = UiKit.Div("pass-ladder");
            var labels = UiKit.Div("pass-labels");
            labels.Add(UiKit.Div("pass-label-gap"));
            var premiumLabel = UiKit.Div("pass-label", "premium");
            if (!pass.Save.premium)
                premiumLabel.Add(UiKit.Icon(UiKit.UiIcon("ui_lock"), "pass-label-lock"));
            premiumLabel.Add(UiKit.Text("PREMIUM", "pass-label-text"));
            labels.Add(premiumLabel);
            var freeLabel = UiKit.Div("pass-label", "free");
            freeLabel.Add(UiKit.Text("FREE", "pass-label-text"));
            labels.Add(freeLabel);
            ladder.Add(labels);

            ScrollView row = DragScroll.Carousel("pass-tiers");
            row.AddToClassList("pass-row");
            int firstOpen = 0;
            for (int t = 1; t <= pass.Pack.TierCount; t++)
            {
                row.Add(TierColumn(pass, t));
                if (firstOpen == 0 && (pass.Claimable(t, false) || pass.Claimable(t, true) || !pass.Reached(t)))
                    firstOpen = t;
            }
            row.Add(OverflowColumn(pass));
            ladder.Add(row);
            body.Add(ladder);

            // jump to the first open tier once (rebuilds keep the swiped place)
            if (!jumped)
            {
                jumped = true;
                int index = Mathf.Max(0, firstOpen - 2);
                row.RegisterCallback<GeometryChangedEvent>(e =>
                {
                    if (row.userData != null)
                        return;
                    row.userData = true;
                    row.scrollOffset = new Vector2(index * ColumnWidth, 0f);
                });
            }

            var foot = UiKit.Div("pass-foot");
            int pending = pass.PendingCount - pass.TasksPending;
            var all = UiKit.Btn("Claim all", () => ClaimAll(pass), "btn-primary");
            all.name = "pass-claim-all";
            all.SetEnabled(pending > 0);
            foot.Add(all);
            var hints = UiKit.Div("pass-hints");
            hints.Add(UiKit.Text(phase == PassPhase.Active ? "Daily limit resets at 04:00. Rewards you reach are never lost." : "Everything reached is paid out when the season closes.", "pass-hint"));
            if (Ctx.State.OwnedPerks.Count > 0)
                hints.Add(UiKit.Text("Active perks: " + PerkNames(Ctx.State), "pass-hint", "pass-perks-on"));
            foot.Add(hints);
            body.Add(foot);
        }

        // column width incl. margin, see .pass-col in Pass.uss
        const float ColumnWidth = 224f;

        VisualElement TierColumn(PassService pass, int t)
        {
            PassTier tier = pass.Pack.season_pass.tiers[t - 1];
            bool reached = pass.Reached(t);
            var col = UiKit.Div("pass-col");
            col.name = "pass-tier-" + t;
            col.EnableInClassList("reached", reached);
            col.EnableInClassList("milestone", t % 5 == 0);
            col.Add(UiKit.Text(t.ToString(), "pass-col-number"));
            col.Add(Cell(pass, t, tier.premium, true));
            col.Add(Cell(pass, t, tier.free, false));
            return col;
        }

        VisualElement Cell(PassService pass, int t, List<PassReward> rewards, bool premium)
        {
            var cell = UiKit.Div("pass-cell", premium ? "premium" : "free");
            bool claimed = pass.Claimed(t, premium);
            bool locked = premium && !pass.Save.premium;
            bool reached = pass.Reached(t);
            cell.EnableInClassList("claimed", claimed);
            cell.EnableInClassList("locked", locked);
            cell.EnableInClassList("reached", reached && !claimed && !locked);

            var rewardRow = UiKit.Div("pass-rewards");
            foreach (PassReward r in rewards)
                rewardRow.Add(RewardView(claimed ? r : Paid(r)));
            rewardRow.EnableInClassList("two", rewards.Count > 1);
            cell.Add(rewardRow);

            var state = UiKit.Div("pass-cell-state");
            if (claimed)
                state.Add(UiKit.Icon(UiKit.UiIcon("ui_check"), "pass-state-icon"));
            else if (locked)
                state.Add(UiKit.Icon(UiKit.UiIcon("ui_lock"), "pass-state-icon"));
            else if (reached && pass.CanClaimPhase)
            {
                var claim = UiKit.Btn("Claim", () => ClaimTier(pass, t, premium), "btn-small", "btn-primary", "plain", "pass-claim");
                claim.name = $"pass-claim-{t}-{(premium ? "p" : "f")}";
                state.Add(claim);
            }
            cell.Add(state);
            // gear waits for a level: said before anybody pays for it
            if (premium && !claimed && !pass.LevelMet(t))
            {
                state.Clear();
                state.Add(UiKit.Text($"Level {pass.PremiumLevel(t)}", "pass-level"));
            }

            // a perk says what it does; not while the claim button is there, its tap would open the card as well
            if (locked || rewards.Exists(r => r.kind == "PERK") && !pass.Claimable(t, premium))
            {
                Audio.UiSounds.Taps(cell);
                cell.RegisterCallback<ClickEvent>(_ => ShowPremium(pass));
            }
            return cell;
        }

        VisualElement OverflowColumn(PassService pass)
        {
            PassOverflow o = pass.Pack.season_pass.overflow;
            var col = UiKit.Div("pass-col", "pass-overflow");
            col.Add(UiKit.Text("+", "pass-col-number"));
            var card = UiKit.Div("pass-cell", "overflow-cell");
            card.Add(UiKit.Text("OVERFLOW", "pass-overflow-title"));
            var rewards = UiKit.Div("pass-rewards");
            foreach (PassReward r in o.reward)
                rewards.Add(RewardView(r));
            card.Add(rewards);
            var pips = UiKit.Div("pass-pips");
            for (int i = 1; i <= o.max; i++)
                pips.Add(UiKit.Icon(UiKit.UiIcon(i <= pass.Overflow ? "ui_level_pip_on" : "ui_level_pip_off"), "pass-pip"));
            card.Add(pips);
            card.Add(UiKit.Text($"every {o.every_sp} SP", "pass-overflow-sub"));
            if (pass.OverflowClaimable > 0)
                card.Add(UiKit.Btn("Claim", () => Report(pass.ClaimOverflow(), "Overflow reward claimed"), "btn-small", "btn-primary", "plain", "pass-claim"));
            col.Add(card);
            return col;
        }

        VisualElement RewardView(PassReward r) => RewardView(Ctx, r);

        // Also for the gifts in letters.
        internal static VisualElement RewardView(HubContext ctx, PassReward r)
        {
            var view = UiKit.Div("pass-reward");
            Sprite icon = null;
            string text = r.count.ToString();
            Rarity rarity = Rarity.Common;
            switch (r.kind)
            {
                case "COINS": icon = UiKit.UiIcon("ui_coin"); break;
                case "CRYSTALS": icon = UiKit.UiIcon("ui_crystal"); rarity = Rarity.Rare; break;
                case "ITEM":
                    if (ctx.Items != null && ctx.Items.TryGet(r.id, out ItemDefinition item))
                    {
                        icon = item.Icon;
                        rarity = item.Rarity;
                    }
                    text = "x" + r.count;
                    break;
                case "COSMETIC":
                    icon = UiKit.UiIcon(r.id);
                    text = CosmeticName(ctx, r.id);
                    rarity = Rarity.Epic;
                    break;
                case "WEAPON_SKIN":
                    icon = UiKit.UiIcon("tab_skin");
                    text = "Weapon skin";
                    rarity = Rarity.Legendary;
                    break;
                case "CRATE":
                    icon = UiKit.UiIcon("crate_" + r.id);
                    text = "x" + r.count;
                    rarity = Rarity.Epic;
                    break;
                case "PERK":
                    view.AddToClassList("perk");
                    icon = UiKit.UiIcon(Perks.Get(r.id)?.Icon);
                    text = "Forever";
                    rarity = Rarity.Legendary;
                    break;
                case "CASE":
                    icon = UiKit.UiIcon(Case(r.id)?.Icon);
                    text = Case(r.id)?.Name ?? r.id;
                    rarity = Rarity.Rare;
                    break;
            }
            view.AddToClassList("rarity-" + rarity.ToString().ToLowerInvariant());
            view.Add(UiKit.Icon(icon, "pass-reward-icon"));
            view.Add(UiKit.Text(text, "pass-reward-text"));
            return view;
        }

        string CosmeticName(string id) => CosmeticName(Ctx, id);

        static string CosmeticName(HubContext ctx, string id) =>
            ctx.Cosmetics != null && ctx.Cosmetics.TryGet(id, out CosmeticDefinition c) ? c.DisplayName : id;

        static StorageCaseDefinition Case(string id) => System.Array.Find(StorageCases.All, c => c.Id == id);

        // What a reward pays this player: a perk he owns already comes as a crate.
        PassReward Paid(PassReward r) =>
            r.kind == "PERK" && Ctx.State.HasPerk(r.id) ? new PassReward { kind = "CRATE", id = Perks.ReplacementCrate, count = 1 } : r;

        // "Master Builder, Night Shift"
        public static string PerkNames(Save.GameState state)
        {
            var names = new List<string>();
            foreach (Perk perk in Perks.All)
                if (state.HasPerk(perk.Id))
                    names.Add(perk.Name);
            return string.Join(", ", names);
        }

        // Everything premium gives forever, with the tier it comes at.
        VisualElement ForeverBlock(PassService pass)
        {
            var block = UiKit.Div("pass-forever");
            block.Add(UiKit.Text("YOURS FOREVER, ALSO AFTER THE SEASON", "pass-forever-title"));
            var list = UiKit.Div("pass-forever-list");
            foreach (PassReward r in pass.Pack.season_pass.premium.instant)
                AddPerk(list, r, "at once");
            foreach (PassTier t in pass.Pack.season_pass.tiers)
                foreach (PassReward r in t.premium)
                    AddPerk(list, r, "tier " + t.tier);
            block.Add(list);
            return block;
        }

        void AddPerk(VisualElement list, PassReward r, string when)
        {
            Perk perk = r.kind == "PERK" ? Perks.Get(r.id) : null;
            if (perk == null)
                return;
            bool active = Ctx.State.HasPerk(perk.Id);
            var row = UiKit.Div("pass-perk");
            row.EnableInClassList("active", active);
            row.Add(UiKit.Icon(UiKit.UiIcon(perk.Icon), "pass-perk-icon"));
            var texts = UiKit.Div("pass-perk-texts");
            texts.Add(UiKit.Text($"{perk.Name}  |  {(active ? "active" : when)}", "pass-perk-name"));
            texts.Add(UiKit.Text(perk.Effect, "pass-perk-effect"));
            row.Add(texts);
            list.Add(row);
        }

        string Describe(PassReward r)
        {
            switch (r.kind)
            {
                case "COINS": return $"{r.count} coins";
                case "CRYSTALS": return $"{r.count} crystals";
                case "ITEM": return Ctx.Items != null && Ctx.Items.TryGet(r.id, out ItemDefinition item) ? $"{r.count} {item.DisplayName}" : r.id;
                case "COSMETIC": return CosmeticName(r.id);
                case "WEAPON_SKIN": return Mastery.WeaponSkins.Find(r.id)?.Name + " skin for all weapons";
                case "CRATE": return $"{r.count} {Economy.Crates.Get(r.id)?.Name}";
                case "PERK": return $"{Perks.Get(r.id)?.Name} forever";
                case "CASE": return "bigger " + Case(r.id)?.Name;
                default: return r.id;
            }
        }

        static Button IconBtn(string text, string icon, Action onClick, params string[] classes)
        {
            var b = UiKit.Btn("", onClick, classes);
            b.AddToClassList("has-icon");
            b.Add(UiKit.Text(text, "btn-label"));
            b.Add(UiKit.Icon(UiKit.UiIcon(icon), "btn-icon", "btn-icon-after"));
            return b;
        }

        void ClaimTier(PassService pass, int t, bool premium)
        {
            List<PassReward> rewards = premium ? pass.Pack.season_pass.tiers[t - 1].premium : pass.Pack.season_pass.tiers[t - 1].free;
            // read before claiming: afterwards a new perk looks like one that was owned already
            string got = string.Join(", ", rewards.ConvertAll(r => Describe(Paid(r))));
            Report(pass.Claim(t, premium), "Tier " + t + ": " + got, rewards);
        }

        void ClaimAll(PassService pass)
        {
            int coins = Ctx.State.Wallet.Coins;
            int n = pass.ClaimAll();
            if (n <= 0)
            {
                Ctx.Toast(PassService.Describe(PassResult.StorageFull));
                return;
            }
            Ctx.Toast($"{n} {UiKit.Plural(n, "reward", "rewards")} claimed");
            if (Ctx.State.Wallet.Coins > coins)
                Ctx.CoinBurst?.Invoke(Ctx.State.Wallet.Coins - coins);
        }

        void Report(PassResult result, string ok, List<PassReward> rewards = null)
        {
            if (result != PassResult.Ok)
            {
                Ctx.Toast(PassService.Describe(result));
                return;
            }
            Ctx.Toast(ok);
            if (rewards != null)
                foreach (PassReward r in rewards)
                    if (r.kind == "COINS")
                        Ctx.CoinBurst?.Invoke(r.count);
        }

        void ShowPremium(PassService pass)
        {
            var panel = UiKit.Div("popup-card", "pass-popup", "pass-popup-wide");
            panel.Add(UiKit.Text("Season Pass Premium", "popup-name"));
            panel.Add(ForeverBlock(pass));
            if (pass.Save.premium)
            {
                panel.Add(UiKit.Text("Premium is unlocked for this season.", "popup-text"));
                panel.Add(UiKit.Btn("OK", Ctx.Host.HidePopup, "btn-small", "btn-primary", "plain"));
                Ctx.Host.ShowPopup(panel);
                return;
            }

            int back = pass.RetroactiveCrystals;
            int total = 0;
            foreach (PassTier t in pass.Pack.season_pass.tiers)
                foreach (PassReward r in t.premium)
                    if (r.kind == "CRYSTALS")
                        total += r.count;
            panel.Add(UiKit.Text($"At once: {string.Join(", ", pass.Pack.season_pass.premium.instant.ConvertAll(r => Describe(Paid(r))))}. Then a second reward on every tier: an epic Battle Rifle on tier 5, more epic gear, a legendary rifle on the last one, crates, the Glacier outfit and {total} crystals back. Strong gear also needs a player level, shown on its card.", "popup-text"));
            panel.Add(UiKit.Text(back > 0 ? $"You get {back} crystals back right away for the tiers you already reached." : "Tiers you reach later pay out as you go.", "popup-sub"));
            panel.Add(UiKit.Text($"Price {pass.PremiumPrice} crystals for the rewards of this season. It ends in {Duration(pass.TimeLeft)}.", "popup-sub"));
            panel.Add(UiKit.Text(Profile.GearLoss.ShopNote, "popup-sub"));

            int crystals = Ctx.State.Wallet.Crystals;
            var buttons = UiKit.Div("pass-popup-buttons");
            buttons.Add(UiKit.Btn("Not now", Ctx.Host.HidePopup, "btn-small", "plain"));
            if (crystals >= pass.PremiumPrice)
            {
                var buy = IconBtn($"Unlock  {pass.PremiumPrice}", "ui_crystal", () =>
                {
                    PassResult result = pass.BuyPremium(new CrystalPurchase());
                    Ctx.Host.HidePopup();
                    Report(result, back > 0 ? $"Premium unlocked! +{back} crystals back" : "Premium unlocked!");
                }, "btn-accent");
                buy.name = "pass-premium-buy";
                buttons.Add(buy);
            }
            else
                WindowParts.AddMissingCrystals(panel, buttons, pass.PremiumPrice - crystals, Ctx);
            panel.Add(buttons);
            Ctx.Host.ShowPopup(panel);
        }

        void ShowSkip(PassService pass)
        {
            int tier = pass.Tier + 1;
            var panel = UiKit.Div("popup-card", "pass-popup");
            panel.Add(UiKit.Text($"Skip to tier {tier}?", "popup-name"));
            panel.Add(UiKit.Text($"Costs {pass.SkipPrice} crystals. The next one costs more. {pass.SkipsLeft} left this season, up to tier {pass.Pack.season_pass.skip.max_tier}. Rewards are paid at once, gear only with the level for it.", "popup-text"));
            var buttons = UiKit.Div("pass-popup-buttons");
            buttons.Add(UiKit.Btn("Not now", Ctx.Host.HidePopup, "btn-small", "plain"));
            int missing = pass.SkipPrice - Ctx.State.Wallet.Crystals;
            if (missing > 0)
                WindowParts.AddMissingCrystals(panel, buttons, missing, Ctx);
            else
            {
                var go = IconBtn($"Skip  {pass.SkipPrice}", "ui_crystal", () =>
                {
                    PassResult result = pass.Skip();
                    Ctx.Host.HidePopup();
                    Report(result, $"Tier {tier} reached");
                }, "btn-accent");
                go.name = "pass-skip-buy";
                buttons.Add(go);
            }
            panel.Add(buttons);
            Ctx.Host.ShowPopup(panel);
        }

        void ShowSettlement(PassService pass)
        {
            var panel = UiKit.Div("popup-card", "pass-popup");
            panel.Add(UiKit.Text(pass.Pack.DisplayName + " is over", "popup-name"));
            panel.Add(UiKit.Text("Everything you reached and did not claim was paid out:", "popup-text"));
            var rewards = UiKit.Div("pass-rewards", "pass-summary");
            foreach (PassReward r in pass.LastSettlement)
                rewards.Add(RewardView(r));
            panel.Add(rewards);
            panel.Add(UiKit.Btn("OK", () => { pass.LastSettlement.Clear(); Ctx.Host.HidePopup(); }, "btn-small", "btn-primary", "plain"));
            Ctx.Host.ShowPopup(panel);
        }

        // ----- Challenges -----

        void BuildChallenges(VisualElement body, PassService pass)
        {
            var head = UiKit.Div("ch-head");
            head.Add(UiKit.Text(pass.Phase == PassPhase.Active ? $"New daily challenges in {Duration(pass.UntilNextDay)}" : "The season is not running", "ch-next"));
            head.Add(UiKit.Div("spacer"));
            head.Add(UiKit.Text($"Today {pass.TodaySp} / {pass.DailyCap} SP", "pass-today"));
            body.Add(head);

            var columns = UiKit.Div("ch-columns");
            columns.Add(ChallengeColumn(pass, "daily", "TODAY"));
            columns.Add(ChallengeColumn(pass, "weekly", "THIS WEEK"));
            columns.Add(ChallengeColumn(pass, "season", "SEASON"));
            body.Add(columns);
        }

        VisualElement ChallengeColumn(PassService pass, string scope, string title)
        {
            var col = UiKit.Div("ch-col");
            col.Add(UiKit.Text(title, "ch-title"));
            foreach (PassTask task in pass.Save.tasks)
            {
                if (task.scope != scope)
                    continue;
                PassChallenge c = pass.Pack.Challenge(task.id);
                if (c != null)
                    col.Add(ChallengeRow(pass, task, c));
            }
            return col;
        }

        VisualElement ChallengeRow(PassService pass, PassTask task, PassChallenge c)
        {
            bool open = pass.Unlocked(c);
            Action claim = task.done && !task.claimed && pass.CanClaimPhase ? () => Report(pass.ClaimTask(task.id), $"+{c.sp} SP") : (Action)null;
            VisualElement row = TaskRow(c, task, null, open ? $"{task.count} / {c.count}" : $"from week {c.weeks[0]}", new[] { $"+{c.sp} SP" }, claim);
            row.EnableInClassList("locked", !open);
            return row;
        }

        // One task row, the same for season challenges and orders: icon, text, bar, count, rewards, claim button.
        static VisualElement TaskRow(PassChallenge c, PassTask task, string title, string count, string[] rewards, Action claim)
        {
            var row = UiKit.Div("ch-row");
            row.name = "ch-" + c.id;
            row.EnableInClassList("done", task.done);
            row.Add(UiKit.Icon(UiKit.UiIcon(ChallengeIcon(c.@event)), "ch-icon"));

            var info = UiKit.Div("ch-info");
            if (!string.IsNullOrEmpty(title))
                info.Add(UiKit.Text(title, "ch-name"));
            info.Add(UiKit.Text(ChallengeText(c), "ch-text"));
            var track = UiKit.Div("bar-track", "ch-track");
            var fill = UiKit.Div("bar-fill", "ch-fill");
            fill.style.width = Length.Percent(Mathf.Clamp01(task.count / (float)Mathf.Max(1, c.count)) * 100f);
            track.Add(fill);
            // bar and count in one line: a long task may take two
            var foot = UiKit.Div("ch-foot");
            foot.Add(track);
            foot.Add(UiKit.Text(count, "ch-count"));
            info.Add(foot);
            row.Add(info);

            var right = UiKit.Div("ch-right");
            foreach (string reward in rewards)
                right.Add(UiKit.Text(reward, "ch-sp"));
            if (task.claimed)
                right.Add(WindowParts.Tag("Claimed", "tag-ok"));
            else if (claim != null)
            {
                var button = UiKit.Btn("Claim", claim, "btn-small", "btn-primary", "plain", "pass-claim");
                button.name = "ch-claim-" + c.id;
                right.Add(button);
            }
            row.Add(right);
            return row;
        }

        // ----- Orders (daily and weekly, all year; questline masterplan 11.1/11.2) -----

        void BuildOrders(VisualElement body, OrderBoard orders)
        {
            body.AddToClassList("orders-body");
            var head = UiKit.Div("ch-head");
            head.Add(UiKit.Text($"New orders in {Duration(orders.UntilNextDay)}", "ch-next"));
            head.Add(UiKit.Div("spacer"));
            if (orders.Pending > 1)
            {
                var all = UiKit.Btn("Claim all", () =>
                {
                    int xp = 0;
                    foreach (PassTask t in orders.Save.tasks)
                        if (t.done && !t.claimed && orders.Def(t.id) != null)
                            xp += Ctx.State.XpGain(orders.Def(t.id).xp);
                    if (orders.ClaimAll() > 0)
                        Ctx.Toast($"+{xp} XP");
                    Ctx.Host.Rebuild();
                }, "btn-small", "btn-primary", "plain", "pass-claim");
                all.name = "orders-claim-all";
                head.Add(all);
            }
            body.Add(head);

            var columns = UiKit.Div("ch-columns");
            VisualElement today = OrderColumn(orders, "daily", "TODAY", null);
            today.Add(LoyaltyRow(orders));
            columns.Add(today);
            columns.Add(OrderColumn(orders, "weekly", "THIS WEEK", $"ends in {Duration(orders.UntilNextWeek)}"));
            body.Add(columns);
        }

        VisualElement OrderColumn(OrderBoard orders, string scope, string title, string note)
        {
            var col = UiKit.Div("ch-col");
            var head = UiKit.Div("ch-col-head");
            head.Add(UiKit.Text(title, "ch-title"));
            if (note != null)
                head.Add(UiKit.Text(note, "ch-note"));
            col.Add(head);
            foreach (PassTask task in orders.Tasks(scope))
            {
                OrderDef o = orders.Def(task.id);
                if (o == null)
                    continue;
                Action claim = task.done && !task.claimed ? () => ClaimOrder(orders, o) : (Action)null;
                string coins = o.crystals > 0 ? $"{o.coins} c  {o.crystals} crystals" : $"{o.coins} coins";
                VisualElement row = TaskRow(o, task, o.name, $"{task.count} / {o.count}", new[] { $"+{Ctx.State.XpGain(o.xp)} XP", coins }, claim);
                row.AddToClassList("order");
                if (orders.CanReroll(o.id))
                    row.Q(className: "ch-right").Add(RerollButton(orders, task, o));
                col.Add(row);
            }
            return col;
        }

        // Costs coins; with progress on the order the first tap only asks.
        Button RerollButton(OrderBoard orders, PassTask task, OrderDef o)
        {
            bool armed = rerollArmed == o.id;
            var button = UiKit.Btn(armed ? "Lose progress?" : $"Reroll  {OrderBoard.RerollCost(o)} c", () =>
            {
                if (task.count > 0 && rerollArmed != o.id)
                {
                    rerollArmed = o.id;
                    Ctx.Host.Rebuild();
                    return;
                }
                rerollArmed = null;
                OrderResult result = DailyOrders.Reroll(Ctx.State, orders, o.id);
                if (result == OrderResult.NoCoins)
                    Ctx.Toast("Not enough coins");
                else if (result != OrderResult.Ok)
                    Ctx.Toast("No other order right now");
                Ctx.Host.Rebuild();
            }, "btn-small", "plain", "order-reroll");
            button.name = "order-reroll-" + o.id;
            button.EnableInClassList("armed", armed);
            return button;
        }

        // A daily order on seven days in a row earns a chest with a valuable.
        VisualElement LoyaltyRow(OrderBoard orders)
        {
            int chests = orders.Save.loyaltyChests;
            int days = chests > 0 ? OrderBoard.LoyaltyGoal : orders.LoyaltyDays;
            var row = UiKit.Div("ch-row", "order", "loyalty");
            row.name = "loyalty-row";
            row.EnableInClassList("done", chests > 0);
            row.Add(UiKit.Icon(UiKit.UiIcon("crate_treasure"), "ch-icon"));

            var info = UiKit.Div("ch-info");
            info.Add(UiKit.Text("Loyalty chest", "ch-name"));
            info.Add(UiKit.Text("Finish an order 7 days in a row", "ch-text"));
            var track = UiKit.Div("bar-track", "ch-track");
            var fill = UiKit.Div("bar-fill", "ch-fill");
            fill.style.width = Length.Percent(days * 100f / OrderBoard.LoyaltyGoal);
            track.Add(fill);
            var foot = UiKit.Div("ch-foot");
            foot.Add(track);
            foot.Add(UiKit.Text($"{days} / {OrderBoard.LoyaltyGoal} days", "ch-count"));
            info.Add(foot);
            row.Add(info);

            var right = UiKit.Div("ch-right");
            right.Add(UiKit.Text(chests > 1 ? $"{chests} chests" : "1 valuable", "ch-sp"));
            if (chests > 0)
            {
                var open = UiKit.Btn("Open", () => OpenChest(orders), "btn-small", "btn-primary", "plain", "pass-claim");
                open.name = "loyalty-open";
                right.Add(open);
            }
            row.Add(right);
            return row;
        }

        void OpenChest(OrderBoard orders)
        {
            OrderResult result = DailyOrders.OpenChest(Ctx.State, orders, Resources.Load<ItemCatalog>("ItemCatalog"), out ItemDefinition item);
            if (result == OrderResult.Ok)
                Ctx.Toast($"Loyalty chest: {item.DisplayName}");
            else if (result == OrderResult.StorageFull)
                Ctx.Toast($"No room in the storage for {item.DisplayName}");
            Ctx.Host.Rebuild();
        }

        void ClaimOrder(OrderBoard orders, OrderDef o)
        {
            if (orders.Claim(o.id) == OrderResult.Ok)
            {
                Ctx.Toast($"{o.name}: {OrderBoard.RewardText(o)}");
                if (o.coins > 0)
                    Ctx.CoinBurst?.Invoke(o.coins);
            }
            Ctx.Host.Rebuild();
        }

        static string ChallengeIcon(string ev)
        {
            switch (ev)
            {
                case "kill": return "quest_kill";
                case "boss_kill": return "quest_boss";
                case "search": return "quest_search";
                case "handin_tag":
                case "handin_cat":
                case "sell_coins": return "quest_handin";
                case "craft": return "act_craft";
                default: return "quest_extract";
            }
        }

        // one wording for challenges, orders and the goal line
        public static string ChallengeText(PassChallenge c) => Progression.NextGoal.TaskText(c);

        static string Duration(TimeSpan span)
        {
            if (span.TotalSeconds <= 0)
                return "0m";
            if (span.TotalDays >= 1)
                return $"{(int)span.TotalDays}d {span.Hours}h";
            if (span.TotalHours >= 1)
                return $"{(int)span.TotalHours}h {span.Minutes}m";
            return $"{Math.Max(1, span.Minutes)}m";
        }
    }
}
