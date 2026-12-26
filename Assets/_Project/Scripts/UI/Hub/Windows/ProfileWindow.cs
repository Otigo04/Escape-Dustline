using Dustline.Profile;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The character screen: name and level, the quest journal (every open quest and Mara's story, QuestsView), the achievements
    // (AchievementsView), the skill tree (T9), the codex (CodexView), the weapon mastery (MasteryView), the skills that grow by
    // use, and everything the survivor has done so far. The profile card and the Character button open it; their red dot means
    // something waits in there. Styled in Resources/UI/Profile.uss, the tree in Resources/UI/SkillTree.uss.
    public class ProfileWindow : HubWindow
    {
        enum Page { Overview, Quests, Achievements, Codex, Weapons, Tree, Practice, Statistics }

        Page page;
        bool respecArmed;
        QuestsView journal = QuestsView.Journal();
        readonly CodexView codex = new CodexView();
        readonly MasteryView mastery = new MasteryView();
        readonly AchievementsView achievements = new AchievementsView();

        public ProfileWindow(bool skillsFirst = false) => page = skillsFirst ? Page.Tree : Page.Overview;

        // The journal at one quest (null: the one that needs the player most), or on Mara's main story.
        public static ProfileWindow Journal(string questId = null, bool story = false) =>
            new ProfileWindow { page = Page.Quests, journal = QuestsView.Journal(questId, story) };

        // Whether the journal has something new or something to turn in (the red dot on the profile card).
        public static bool JournalWaiting()
        {
            Quests.QuestBook book = Quests.QuestRuntime.Current;
            return book != null && book.Waiting() > 0;
        }

        // A codex milestone can be claimed.
        public static bool CodexWaiting(Save.GameState state)
        {
            Codex.CodexBook book = Codex.CodexTracker.Of(state);
            return book != null && book.Waiting() > 0;
        }

        // An achievement can be claimed.
        public static bool AchievementsWaiting(Save.GameState state) => state != null && new Achievements.AchievementBook(state).Waiting() > 0;

        // The screen at what is waiting: the journal first, then the achievements and the codex.
        public static ProfileWindow Open(Save.GameState state)
        {
            if (JournalWaiting())
                return Journal();
            if (AchievementsWaiting(state))
                return new ProfileWindow { page = Page.Achievements };
            return CodexWaiting(state) ? new ProfileWindow { page = Page.Codex } : new ProfileWindow();
        }

        static string TabName(Page p) => p == Page.Tree ? "Skill tree" : p.ToString();

        public override string Title => "Character";
        public override bool Wide => true;
        public override bool RebuildOnChange => false;

        public override void OnClose() => mastery.Dispose();

        public override void Build(VisualElement body)
        {
            AddStyle(body, "UI/SkillTree");
            AddStyle(body, "UI/Profile");

            var tabs = UiKit.Div("tabs", "profile-tabs");
            Quests.QuestBook book = Quests.QuestRuntime.Current;
            foreach (Page p in System.Enum.GetValues(typeof(Page)))
            {
                Page value = p;
                if (value == Page.Quests && book == null)
                    continue;
                var tab = UiKit.Btn(TabName(value), () => { page = value; respecArmed = false; Ctx.Host.Rebuild(); }, "tab");
                tab.name = "page-" + value.ToString().ToLowerInvariant();
                tab.EnableInClassList("selected", value == page);
                if (value != page && (value == Page.Quests && book.Waiting() > 0 || value == Page.Codex && CodexWaiting(Ctx.State) || value == Page.Achievements && AchievementsWaiting(Ctx.State)))
                    UiKit.AddDot(tab, "tab-dot");
                tabs.Add(tab);
            }

            body.Add(tabs);

            if (page == Page.Quests && book == null)
                page = Page.Overview;
            // its 3D view only runs while the page is shown
            if (page != Page.Weapons)
                mastery.Dispose();
            switch (page)
            {
                case Page.Quests: journal.Build(body, Ctx, null, book); break;
                case Page.Achievements: achievements.Build(body, Ctx); break;
                case Page.Codex: codex.Build(body, Ctx); break;
                case Page.Weapons: mastery.Build(body, Ctx); break;
                case Page.Tree: BuildTree(body); break;
                case Page.Practice: BuildSkills(body); break;
                case Page.Statistics: BuildStatistics(body); break;
                default: BuildOverview(body); break;
            }
        }

        internal static void AddStyle(VisualElement body, string path)
        {
            var style = Resources.Load<StyleSheet>(path);
            if (style != null && !body.styleSheets.Contains(style))
                body.styleSheets.Add(style);
        }

        // A page takes all the room below the tabs, so the window does not have to shrink it.
        static VisualElement FullPage(VisualElement body)
        {
            var root = UiKit.Div("profile-page");
            PageFit.Fill(body, root, 96f, 150f);
            body.Add(root);
            return root;
        }

        void BuildOverview(VisualElement body)
        {
            body = FullPage(body);
            PlayerProfile profile = Ctx.State.Profile;
            PlayerStats s = Ctx.State.Stats;

            var header = UiKit.Div("profile-who", "profile-panel");
            var badge = UiKit.Div("level-badge", "big");
            badge.Add(UiKit.Text(profile.Level.ToString(), "level-number"));
            header.Add(badge);

            var info = UiKit.Div("profile-info");
            var field = new TextField { value = profile.Name, maxLength = PlayerProfile.MaxNameLength };
            field.AddToClassList("name-field");
            KeyboardFit.Attach(field, body.parent?.Q(className: "profile-tabs"));
            var nameHead = UiKit.Div("profile-name-head");
            nameHead.Add(UiKit.Text("Name", "setting-name"));
            string code = Ctx.State.PlayerCode;
            if (code.Length > 0)
            {
                // a tap copies it, to send it to a friend
                Label codeLabel = UiKit.Text(code, "profile-code");
                codeLabel.pickingMode = PickingMode.Position;
                Audio.UiSounds.Taps(codeLabel);
                codeLabel.RegisterCallback<ClickEvent>(_ =>
                {
                    GUIUtility.systemCopyBuffer = code;
                    Ctx.Toast($"{code} copied");
                });
                nameHead.Add(codeLabel);
            }
            if (FriendsWindow.Available)
            {
                var friends = UiKit.Btn("Friends", () => Ctx.Host.Open(new FriendsWindow()), "btn-small");
                friends.name = "open-friends";
                if (FriendsWindow.Waiting())
                    UiKit.AddDot(friends, "tab-dot");
                nameHead.Add(friends);
                var clan = UiKit.Btn("Clan", () => Ctx.Host.Open(new ClanWindow()), "btn-small", "plain");
                clan.name = "open-clan";
                if (ClanWindow.Waiting())
                    UiKit.AddDot(clan, "tab-dot");
                nameHead.Add(clan);
            }
            info.Add(nameHead);
            var nameRow = UiKit.Div("profile-name-row");
            nameRow.Add(field);
            nameRow.Add(UiKit.Btn("Save name", () =>
            {
                profile.Rename(field.value);
                Ctx.State.MarkNameAsked();
                field.value = profile.Name;
                Ctx.Toast($"Name set to {profile.Name}");
            }, "btn-small", "btn-primary"));
            info.Add(nameRow);
            header.Add(info);
            body.Add(header);

            var xp = UiKit.Div("profile-xp", "profile-panel");
            var texts = UiKit.Div("profile-xp-texts");
            texts.Add(UiKit.Text("Experience", "profile-xp-title"));
            texts.Add(UiKit.Text(profile.IsMaxLevel ? "Max level reached" : $"{profile.Xp} / {profile.XpToNext} XP to level {profile.Level + 1}", "profile-xp-value"));
            xp.Add(texts);
            var track = UiKit.Div("bar-track", "tall");
            var fill = UiKit.Div("bar-fill", "xp");
            fill.style.width = Length.Percent(profile.Progress * 100f);
            track.Add(fill);
            xp.Add(track);
            body.Add(xp);

            Tiles(body, "large",
                ("Raids", s.raids.ToString()), ("Extracted", s.extractions.ToString()), ("Survived", Percent(s.SurvivalRate)),
                ("Kills", s.Kills.ToString()), ("Bosses", s.bossKills.ToString()));
        }

        void BuildSkills(VisualElement body)
        {
            PlayerSkills skills = Ctx.State.Skills;
            body = FullPage(body);
            body.Add(UiKit.Text("These grow by doing. Skill points go into the skill tree.", "practice-hint"));
            if (Ctx.State.OwnedPerks.Count > 0)
                body.Add(UiKit.Text("Active perks: " + GiftWindow.PerkNames(Ctx.State), "practice-hint"));
            var row = UiKit.Div("practice-row");
            body.Add(row);
            SkillRow(row, skills, Skill.Searching, "Searching", "Search crates and bodies, find items.",
                $"Search time -{Percent(1f - skills.SearchTimeMultiplier)}");
            SkillRow(row, skills, Skill.Marksmanship, "Marksmanship", "Hit and take down enemies.",
                $"Bullet spread -{Percent(1f - skills.SpreadMultiplier)}");
            SkillRow(row, skills, Skill.Reloading, "Reloading", "Reload your weapon.",
                $"Reload time -{Percent(1f - skills.ReloadTimeMultiplier)}");
            SkillRow(row, skills, Skill.Throwing, "Throwing", "Throw grenades and hit with them.",
                $"Throw range +{Percent(skills.ThrowRangeMultiplier - 1f)}");
        }

        // 99999, 123K, 4.5M: a big number must fit its tile.
        public static string Short(long n) =>
            n < 100_000 ? n.ToString() : n < 1_000_000 ? n / 1000 + "K" : (n / 100_000 / 10f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "M";

        static string Percent(float share) => $"{Mathf.RoundToInt(share * 100f)}%";

        void SkillRow(VisualElement body, PlayerSkills skills, Skill skill, string name, string how, string effect)
        {
            var card = UiKit.Div("practice-card");
            var level = UiKit.Div("practice-level");
            level.Add(UiKit.Text("Level", "practice-level-label"));
            level.Add(UiKit.Text(skills.Level(skill).ToString(), "practice-level-number"));
            card.Add(level);
            card.Add(UiKit.Text(name, "practice-name"));
            card.Add(UiKit.Text(how, "practice-how"));
            card.Add(UiKit.Text(effect, "practice-effect"));

            var foot = UiKit.Div("practice-foot");
            var track = UiKit.Div("bar-track");
            var fill = UiKit.Div("bar-fill", "xp");
            fill.style.width = Length.Percent(skills.Progress(skill) * 100f);
            track.Add(fill);
            foot.Add(track);
            foot.Add(UiKit.Text(skills.Maxed(skill) ? "Max level" : $"{skills.XpInCurrentLevel(skill)} / {skills.XpToNext(skill)} XP", "practice-xp"));
            card.Add(foot);
            body.Add(card);
        }

        // ----- Skill tree (T9) -----

        // Less width than this (a wide notch, 16:9, tablets): smaller pictures and letters. With enough height as well the
        // rank goes under the name.
        const float NarrowTree = 1660f, StackedTree = 570f, ShortTree = 560f;

        void BuildTree(VisualElement body)
        {
            Save.GameState state = Ctx.State;
            SkillTree tree = state.Tree;
            int free = state.FreeSkillPoints;
            body = FullPage(body);

            var bar = UiKit.Div("tree-bar");
            var points = UiKit.Text(free > 0 ? $"SKILL POINTS: {free}" : "Skill points: 0", "tree-points");
            points.EnableInClassList("ready", free > 0);
            bar.Add(points);
            bar.Add(UiKit.Text($"Spent {tree.Spent} / {SkillTree.FullTreeCost}   -   1 point per level, rank 5 costs 2", "tree-spent"));
            bar.Add(UiKit.Div("spacer"));

            int cost = tree.RespecCost;
            string respecText = tree.Spent <= 0 ? "Reset tree"
                : respecArmed ? $"Tap again: {cost} coins" : $"Reset tree: {cost} coins";
            var respec = UiKit.Btn(respecText, Respec, "btn-small", "tree-respec");
            respec.EnableInClassList("armed", respecArmed);
            respec.SetEnabled(tree.Spent > 0 && state.Wallet.CanAfford(Economy.Currency.Coins, cost));
            bar.Add(respec);
            body.Add(bar);

            var columns = UiKit.Div("tree-columns");
            columns.RegisterCallback<GeometryChangedEvent>(e =>
            {
                bool narrow = e.newRect.width < NarrowTree;
                columns.EnableInClassList("narrow", narrow);
                columns.EnableInClassList("stacked", narrow && e.newRect.height >= StackedTree);
                // the guide line above the tabs takes height: two lines per card instead of three
                columns.EnableInClassList("short", e.newRect.height < ShortTree);
            });
            foreach (TreeBranch branch in System.Enum.GetValues(typeof(TreeBranch)))
            {
                var column = UiKit.Div("tree-branch", "tree-" + branch.ToString().ToLowerInvariant());
                var head = UiKit.Div("tree-branch-head");
                head.Add(UiKit.Text(SkillTree.BranchName(branch), "tree-branch-name"));
                head.Add(UiKit.Text($"{tree.SpentIn(branch)} pts", "tree-branch-pts"));
                column.Add(head);
                foreach (SkillTree.Node node in SkillTree.Nodes)
                    if (node.Branch == branch)
                        column.Add(TreeNode(node, tree, free));
                columns.Add(column);
            }

            body.Add(columns);
        }

        VisualElement TreeNode(SkillTree.Node node, SkillTree tree, int free)
        {
            int rank = tree.Rank(node.Skill);
            bool unlocked = tree.Unlocked(node.Skill);
            bool maxed = tree.Maxed(node.Skill);

            var card = UiKit.Div("tree-node");
            card.EnableInClassList("locked", !unlocked);
            card.EnableInClassList("maxed", maxed);
            card.Add(UiKit.Icon(UiKit.UiIcon(unlocked ? node.Icon : "ui_lock"), "tree-node-icon"));

            var info = UiKit.Div("tree-node-info");
            var top = UiKit.Div("tree-node-top");
            top.Add(UiKit.Text(node.Name, "tree-node-name"));
            var pips = UiKit.Div("tree-pips");
            for (int r = 1; r <= SkillTree.MaxRank; r++)
            {
                var pip = UiKit.Div("tree-pip");
                pip.EnableInClassList("on", r <= rank);
                pip.EnableInClassList("double", r == SkillTree.MaxRank);
                pips.Add(pip);
            }
            top.Add(pips);
            info.Add(top);

            string now = rank > 0 ? SkillTree.EffectText(node.Skill, rank) : "Not learned";
            info.Add(UiKit.Text(now, "tree-node-now"));
            string next;
            if (!unlocked)
                next = $"Needs {tree.Requirement(node.Skill)} pts in {SkillTree.BranchName(node.Branch)}";
            else if (maxed)
                next = "Max rank";
            else
                next = $"Next: {SkillTree.EffectText(node.Skill, rank + 1)}" + (tree.NextCost(node.Skill) > 1 ? "  (2 pts)" : "");
            info.Add(UiKit.Text(next, "tree-node-next"));
            card.Add(info);

            // always there, only hidden: the cards never change their size
            TreeSkill skill = node.Skill;
            var plus = UiKit.Btn("+", () => Raise(skill, node.Name), "btn-primary", "skill-plus", "tree-plus");
            bool can = tree.CanRaise(skill, free);
            plus.style.visibility = can ? Visibility.Visible : Visibility.Hidden;
            if (can)
                plus.schedule.Execute(() => plus.ToggleInClassList("pulse")).Every(450);
            else
                plus.RemoveFromClassList("skill-plus");
            card.Add(plus);
            return card;
        }

        void Raise(TreeSkill skill, string name)
        {
            if (!Ctx.State.TrySpendSkillPoint(skill))
                return;

            respecArmed = false;
            Ctx.Toast($"{name}: rank {Ctx.State.Tree.Rank(skill)}!");
            Ctx.State.MarkSkillTipSeen();
            Ctx.Host.Rebuild();
        }

        void Respec()
        {
            if (!respecArmed)
            {
                respecArmed = true;
                Ctx.Host.Rebuild();
                return;
            }

            respecArmed = false;
            int cost = Ctx.State.Tree.RespecCost;
            if (Ctx.State.TryRespec())
                Ctx.Toast($"Skill tree reset for {cost} coins. All points are free again.");
            else
                Ctx.Toast("Not enough coins");
            Ctx.Host.Rebuild();
        }

        void BuildStatistics(VisualElement body)
        {
            PlayerStats s = Ctx.State.Stats;
            body = FullPage(body);

            StatRow(body, "Raids",
                ("Raids", s.raids.ToString()), ("Extracted", s.extractions.ToString()), ("Died", s.deaths.ToString()),
                ("Survival rate", Percent(s.SurvivalRate)), ("Loot value", Short(s.lootValue) + " c"),
                ("Best raid", Short(s.bestLootValue) + " c"), ("Most kills", s.bestKills.ToString()));
            StatRow(body, "Kills",
                ("Total", s.Kills.ToString()), ("Scavengers", s.scavengerKills.ToString()), ("Raiders", s.raiderKills.ToString()),
                ("Bosses", s.bossKills.ToString()));
            StatRow(body, "Looting",
                ("Crates searched", s.containersSearched.ToString()), ("Bodies searched", s.bodiesSearched.ToString()),
                ("Items found", s.itemsLooted.ToString()));
            StatRow(body, "Combat",
                ("Shots fired", s.shotsFired.ToString()), ("Hits", s.shotsHit.ToString()), ("Accuracy", Percent(s.Accuracy)),
                ("Grenades thrown", s.grenadesThrown.ToString()));
        }

        static void StatRow(VisualElement body, string name, params (string label, string value)[] tiles)
        {
            var row = UiKit.Div("stat-row");
            row.Add(UiKit.Text(name, "stat-row-name"));
            Tiles(row, null, tiles);
            body.Add(row);
        }

        // Tiles with a number that share the whole width.
        static void Tiles(VisualElement body, string size, params (string label, string value)[] tiles)
        {
            var row = UiKit.Div("profile-tiles", size);
            foreach (var (label, value) in tiles)
            {
                var tile = UiKit.Div("profile-tile");
                tile.Add(UiKit.Text(value, "profile-tile-value"));
                tile.Add(UiKit.Text(label, "profile-tile-label"));
                row.Add(tile);
            }
            body.Add(row);
        }
    }
}
