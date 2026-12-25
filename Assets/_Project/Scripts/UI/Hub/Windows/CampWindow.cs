using Dustline.BaseBuilding;
using Dustline.Hub;
using Dustline.Loot;
using Dustline.Profile;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The camp screen: upgrade the buildings (B5) and give coins for renown (T8). Style in Resources/UI/Camp.uss.
    public class CampWindow : HubWindow
    {
        public enum Page { Buildings, Renown }

        Page page;
        readonly string focus;

        // focus: a building id whose card comes first (opened from the building itself)
        public CampWindow(Page page = Page.Buildings, string focus = null)
        {
            this.page = page;
            this.focus = focus;
        }

        public override string Title => "Camp";
        public override bool Wide => true;

        // The building id of a place in the hub, or null if it cannot be upgraded.
        public static string BuildingAt(HubPlace place)
        {
            switch (place)
            {
                case HubPlace.Storage: return "storage";
                case HubPlace.WeaponForge: return "weapon_forge";
                case HubPlace.ArmorForge: return "armor_forge";
                case HubPlace.Container: return "container";
                default: return null;
            }
        }

        public static string NameOf(string id)
        {
            string title = HubPlaceInfo.Title(HubPlaceInfo.ForBuilding(id));
            return string.IsNullOrEmpty(title) ? id : title;
        }

        // What the next level brings. The locker gets a slot only every second level: then it says when.
        public static string NextEffect(Save.GameState state, string id, int level)
        {
            string now = state.BuildingEffect(id, level);
            for (int l = level + 1; l <= BuildingLevels.MaxLevel; l++)
                if (state.BuildingEffect(id, l) != now)
                    return (l == level + 1 ? "Next: " : $"Level {l}: ") + state.BuildingEffect(id, l);
            return "";
        }

        // True if at least one upgrade could start right now (the red dot on the camp button).
        public static bool AnyUpgradeReady(Save.GameState state)
        {
            foreach (string id in BuildingLevels.Upgradable)
                if (BuildingService.Check(state, id) == UpgradeResult.Ok)
                    return true;
            return false;
        }

        // True while the page is open and was never looked at (the red dot on the camp button and on the tab).
        public static bool RenownWaiting(Save.GameState state) =>
            RenownIntro.Waiting(state.RenownIntro, state.Profile.Level, state.Renown);

        bool RenownOpen => RenownIntro.Open(Ctx.State.Profile.Level, Ctx.State.Renown);

        public override void OnOpen() => ExplainOnce();

        public override void Build(VisualElement body)
        {
            if (!RenownOpen)
                page = Page.Buildings;
            body.AddToClassList("camp-body");
            var bar = UiKit.Div("inv-bar");
            var tabs = UiKit.Div("tabs");
            foreach (Page value in System.Enum.GetValues(typeof(Page)))
            {
                Page wanted = value;
                bool closed = wanted == Page.Renown && !RenownOpen;
                var tab = UiKit.Btn(closed ? $"{wanted}  (level {RenownIntro.FromLevel})" : wanted.ToString(), () => { page = wanted; Ctx.Host.Rebuild(); ExplainOnce(); }, "tab", "plain");
                tab.name = "camp-tab-" + wanted.ToString().ToLowerInvariant();
                tab.EnableInClassList("selected", wanted == page);
                tab.SetEnabled(!closed);
                if (wanted == Page.Renown && RenownWaiting(Ctx.State))
                    UiKit.AddDot(tab, "tab-dot");
                tabs.Add(tab);
            }
            bar.Add(tabs);
            bar.Add(UiKit.Div("spacer"));

            if (page == Page.Buildings)
            {
                BuildingUpgrades b = Ctx.State.Buildings;
                var builders = UiKit.Div("camp-builders");
                builders.Add(UiKit.Icon(UiKit.UiIcon("bld_builder_house"), "camp-builders-icon"));
                builders.Add(UiKit.Text($"Builders {b.Builders - b.BusyBuilders} / {b.Builders} free", "camp-builders-text"));
                bar.Add(builders);
                body.Add(bar);
                BuildBuildings(body);
            }
            else
            {
                var help = UiKit.Btn("?", ShowIntro, "btn-small", "plain", "renown-help");
                help.name = "renown-help";
                bar.Add(help);
                body.Add(bar);
                BuildRenown(body);
            }
        }

        // ----- Buildings -----

        void BuildBuildings(VisualElement body)
        {
            var column = DragScroll.Carousel("camp-buildings");
            if (focus != null && BuildingLevels.IsUpgradable(focus))
                column.Add(CreateCard(focus));
            foreach (string id in BuildingLevels.Upgradable)
                if (id != focus)
                    column.Add(CreateCard(id));
            body.Add(column);
            UiKit.PopChildren(column);
        }

        static Rarity FrameFor(int level) =>
            level >= 10 ? Rarity.Legendary : level >= 9 ? Rarity.Epic : level >= 7 ? Rarity.Rare : level >= 4 ? Rarity.Uncommon : Rarity.Common;

        VisualElement CreateCard(string id)
        {
            Save.GameState state = Ctx.State;
            int level = state.Buildings.Level(id);
            int next = level + 1;
            bool max = level >= BuildingLevels.MaxLevel;
            long now = BuildingService.Now;

            var card = UiKit.Div("item-card", "camp-card");
            card.name = "camp-card-" + id;
            UiKit.Frame(card, FrameFor(level));
            card.Add(UiKit.Icon(UiKit.UiIcon("bld_" + id), "item-card-icon", "camp-card-icon"));
            card.Add(UiKit.Text(NameOf(id), "item-card-name"));

            var pips = UiKit.Div("camp-pips");
            for (int i = 1; i <= BuildingLevels.MaxLevel; i++)
                pips.Add(UiKit.Icon(UiKit.UiIcon(i <= level ? "ui_level_pip_on" : "ui_level_pip_off"), "camp-pip"));
            card.Add(pips);
            card.Add(UiKit.Text(max ? $"Level {level}  |  max" : $"Level {level}", "item-card-sub", "camp-level"));

            card.Add(UiKit.Text(state.BuildingEffect(id, level), "item-card-sub", "camp-effect"));
            if (!max)
                card.Add(UiKit.Text(NextEffect(state, id, level), "item-card-sub", "camp-next"));

            var foot = UiKit.Div("item-card-foot");
            if (state.Buildings.IsUpgrading(id))
                BuildRunning(foot, id, now);
            else if (!max)
                BuildCost(foot, id, next);
            card.Add(foot);
            return card;
        }

        void BuildCost(VisualElement foot, string id, int next)
        {
            Save.GameState state = Ctx.State;
            var needs = UiKit.Div("needs");
            needs.Add(Need(null, state.Wallet.Coins, BuildingLevels.CoinCost(next)));
            needs.Add(Need(Material(BuildingLevels.MetalId), BuildingService.CountOf(state, BuildingLevels.MetalId), BuildingLevels.MetalCost(next)));
            needs.Add(Need(Material(BuildingLevels.ElectronicsId), BuildingService.CountOf(state, BuildingLevels.ElectronicsId), BuildingLevels.ElectronicsCost(next)));
            foot.Add(needs);

            UpgradeResult check = BuildingService.Check(state, id);
            var go = IconButton($"Upgrade  {Duration(state.UpgradeSeconds(next))}", "ui_upgrade", () => Upgrade(id), "btn-primary");
            go.name = "upgrade-" + id;
            go.SetEnabled(check == UpgradeResult.Ok);
            foot.Add(go);
            if (check != UpgradeResult.Ok)
                foot.Add(UiKit.Text(BuildingService.Describe(check, next), "row-warn"));
        }

        void BuildRunning(VisualElement foot, string id, long now)
        {
            BuildingUpgrades b = Ctx.State.Buildings;
            foot.Add(UiKit.Text($"Upgrading to level {b.Level(id) + 1}", "item-card-sub", "camp-running"));
            var track = UiKit.Div("bar-track", "camp-track");
            var fill = UiKit.Div("bar-fill", "xp");
            track.Add(fill);
            foot.Add(track);
            var time = UiKit.Text("", "item-card-sub", "camp-time");
            foot.Add(time);

            var skip = IconButton("", "ui_crystal", () => Finish(id), "btn-accent", "camp-skip");
            skip.name = "finish-" + id;
            Label skipLabel = skip.Q<Label>(className: "btn-label");
            foot.Add(skip);

            void Tick()
            {
                long moment = BuildingService.Now;
                fill.style.width = Length.Percent(b.Progress(id, moment) * 100f);
                time.text = Duration(b.SecondsLeft(id, moment)) + " left";
                int cost = BuildingService.SkipCost(Ctx.State, id, moment);
                if (skipLabel != null)
                    skipLabel.text = $"Finish now  {cost}";
                skip.SetEnabled(Ctx.State.Wallet.Crystals >= cost);
            }

            Tick();
            foot.schedule.Execute(Tick).Every(500);
        }

        // no material = coins
        VisualElement Need(ItemDefinition material, int have, int need)
        {
            var chip = UiKit.Div("need");
            chip.EnableInClassList("missing", have < need);
            chip.Add(UiKit.Icon(material != null ? material.Icon : UiKit.UiIcon("ui_coin"), "need-icon"));
            chip.Add(UiKit.Text(material != null ? $"{Mathf.Min(have, 9999)}/{need}" : need.ToString(), "need-text"));
            ItemInfoCard.Opens(chip, Ctx, material, need);
            return chip;
        }

        ItemDefinition Material(string id) => Ctx.Items != null && Ctx.Items.TryGet(id, out ItemDefinition item) ? item : null;

        static Button IconButton(string text, string icon, System.Action onClick, params string[] classes)
        {
            Button b = UiKit.Btn(text, onClick, classes);
            Sprite sprite = UiKit.UiIcon(icon);
            if (sprite != null && !b.ClassListContains("has-icon"))
            {
                b.text = "";
                b.Add(UiKit.Icon(sprite, "btn-icon"));
                b.Add(UiKit.Text(text, "btn-label"));
                b.AddToClassList("has-icon");
            }
            return b;
        }

        // 5 min, 2 h, 1 h 30 min, 45 s
        public static string Duration(long seconds)
        {
            if (seconds < 60)
                return seconds + " s";
            long minutes = (seconds + 59) / 60;
            if (minutes < 60)
                return minutes + " min";
            long hours = minutes / 60, rest = minutes % 60;
            return rest == 0 ? hours + " h" : $"{hours} h {rest} min";
        }

        void Upgrade(string id)
        {
            UpgradeResult result = BuildingService.Start(Ctx.State, id, BuildingService.Now);
            int level = Ctx.State.Buildings.Level(id) + 1;
            Ctx.Toast(result == UpgradeResult.Ok ? $"The builders start on the {NameOf(id)} (level {level})" : BuildingService.Describe(result, level));
        }

        void Finish(string id)
        {
            UpgradeResult result = BuildingService.FinishNow(Ctx.State, id, BuildingService.Now);
            if (result != UpgradeResult.Ok)
                Ctx.Toast(BuildingService.Describe(result));
        }

        // ----- Renown -----

        // The first look at the page comes with the explanation.
        void ExplainOnce()
        {
            if (page == Page.Renown && RenownOpen && RenownIntro.Explain(Ctx.State.RenownIntro))
                ShowIntro();
        }

        // What it is, how you get it, what it gives. Mara speaks; read once it stays away, the ? brings it back.
        void ShowIntro()
        {
            var card = UiKit.Div("popup-card", "renown-intro");
            var head = UiKit.Div("renown-intro-head");
            var face = UiKit.Div("speech-face", "renown-intro-face");
            Portraits.Apply(face, "Mara");
            head.Add(face);
            var words = UiKit.Div("renown-intro-words");
            words.Add(UiKit.Text("The camp remembers", "renown-intro-title"));
            words.Add(UiKit.Text("\"Coins to spare? Give some to the camp. People here do not forget who helps.\"", "renown-intro-said"));
            head.Add(words);
            card.Add(head);

            var cards = UiKit.Div("renown-intro-cards");
            cards.Add(IntroCard("ui_flag", "What it is", "Your good name in the camp. It has levels of its own and never ends."));
            cards.Add(IntroCard("ui_coin", "How you get it", $"Give coins. The first level costs {Renown.CostFor(0)}, each one {(Renown.Growth - 1.0) * 100.0:0}% more. Coins you give are gone for good."));
            cards.Add(IntroCard("ui_gift", "What it gives you",
                $"+{Percent(Renown.SellBonusPermillePerLevel)}% sell price per level, up to +{Renown.SellBonusPermille(Renown.SellBonusLevelCap) / 10}%. A frame for your profile. A decoration every {Renown.DecorationEvery} levels."));
            card.Add(cards);

            var ok = UiKit.Btn("Got it", Ctx.Host.HidePopup, "btn-primary", "plain", "renown-intro-ok");
            ok.name = "renown-intro-ok";
            card.Add(ok);
            Ctx.Host.OnPopupDismissed(() =>
            {
                Ctx.Host.OnPopupDismissed(null);
                if (Ctx.State.RenownIntro != RenownIntroStep.Over)
                    Ctx.State.SetRenownIntro(RenownIntroStep.Over);
            });
            Ctx.Host.ShowPopup(card);
        }

        static VisualElement IntroCard(string icon, string title, string text)
        {
            var card = UiKit.Div("renown-intro-card");
            card.Add(UiKit.Icon(UiKit.UiIcon(icon), "renown-intro-icon"));
            card.Add(UiKit.Text(title, "renown-intro-name"));
            card.Add(UiKit.Text(text, "renown-intro-text"));
            return card;
        }

        static readonly int[] DonateSteps = { 100, 1000 };

        void BuildRenown(VisualElement body)
        {
            Renown renown = Ctx.State.Renown;
            int coins = Ctx.State.Wallet.Coins;

            var panel = UiKit.Div("renown");
            var head = UiKit.Div("renown-head");
            var badge = UiKit.Div("renown-badge", FrameClass(renown.Level));
            badge.Add(UiKit.Icon(UiKit.UiIcon("ui_flag"), "renown-flag"));
            badge.Add(UiKit.Text(renown.Level.ToString(), "renown-level"));
            head.Add(badge);

            var info = UiKit.Div("renown-info");
            info.Add(UiKit.Text("Renown", "section-title"));
            string frame = Renown.FrameName(renown.Level);
            info.Add(UiKit.Text(frame != null ? $"{frame} frame  |  sell prices +{Percent(renown.SellBonus)}%" : "Give the camp what you can spare.", "renown-sub"));
            var track = UiKit.Div("bar-track", "tall", "renown-track");
            var fill = UiKit.Div("bar-fill", "renown-fill");
            fill.style.width = Length.Percent(renown.Fraction * 100f);
            track.Add(fill);
            info.Add(track);
            info.Add(UiKit.Text($"{renown.Progress} / {Renown.CostFor(renown.Level)} coins to level {renown.Level + 1}", "renown-sub"));
            head.Add(info);
            panel.Add(head);

            // what comes next
            var goals = UiKit.Div("renown-goals");
            int nextDeco = (renown.Level / Renown.DecorationEvery + 1) * Renown.DecorationEvery;
            goals.Add(Goal("cat_decorations", $"Level {nextDeco}", $"Camp decoration: {DecorationName(Renown.DecorationFor(nextDeco))}"));
            int nextFrame = Renown.NextFrameLevel(renown.Level);
            if (nextFrame > 0)
                goals.Add(Goal("ui_profile", $"Level {nextFrame}", $"{Renown.FrameName(nextFrame)} frame on your profile"));
            if (renown.Level < Renown.SellBonusLevelCap)
                goals.Add(Goal("ui_coin", $"Level {renown.Level + 1}", $"Sell prices +{Percent(Renown.SellBonusPermille(renown.Level + 1))}%"));
            panel.Add(goals);

            var buttons = UiKit.Div("renown-buttons");
            foreach (int step in DonateSteps)
            {
                int amount = step;
                var give = IconButton($"Give {amount}", "ui_coin", () => Donate(amount), "btn-primary");
                give.name = "donate-" + amount;
                give.SetEnabled(coins >= amount);
                buttons.Add(give);
            }

            long toNext = renown.ToNext;
            var rest = IconButton($"Give {toNext}  (level up)", "ui_arrow_up", () => Donate((int)toNext), "btn-accent");
            rest.name = "donate-next";
            rest.SetEnabled(toNext > 0 && coins >= toNext);
            buttons.Add(rest);
            panel.Add(buttons);

            panel.Add(WindowParts.Hint($"Coins you give are gone for good. They buy the camp's respect, not power. Given so far: {renown.TotalDonated}."));
            body.Add(panel);
        }

        static string Percent(int permille) => (permille / 10f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);

        public static string FrameClass(int level)
        {
            string frame = Renown.FrameName(level);
            return frame == null ? "renown-none" : "renown-" + frame.ToLowerInvariant();
        }

        VisualElement Goal(string icon, string when, string what)
        {
            var row = UiKit.Div("renown-goal");
            row.Add(UiKit.Icon(UiKit.UiIcon(icon), "renown-goal-icon"));
            row.Add(UiKit.Text(when, "renown-goal-when"));
            row.Add(UiKit.Text(what, "renown-goal-what"));
            return row;
        }

        static string DecorationName(string id)
        {
            if (string.IsNullOrEmpty(id))
                return "-";
            return char.ToUpperInvariant(id[0]) + id.Substring(1);
        }

        void Donate(int coins)
        {
            int before = Ctx.State.Renown.Level;
            int gained = Ctx.State.Renown.Donate(Ctx.State.Wallet, coins);
            if (gained <= 0)
            {
                Ctx.Toast($"+{coins} toward renown");
                return;
            }

            int level = before + gained;
            string deco = null;
            for (int l = before + 1; l <= level; l++)
                deco = Renown.DecorationFor(l) ?? deco;
            Ctx.Toast(deco != null ? $"Renown {level}! The camp gives you a {DecorationName(deco)}" : $"Renown {level}!");
        }
    }
}
