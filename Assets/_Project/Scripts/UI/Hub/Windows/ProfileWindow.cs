using Dustline.Profile;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The character screen: name and level, the skills and their levels, and everything the survivor has done so far.
    public class ProfileWindow : HubWindow
    {
        enum Page { Overview, Skills, Statistics }

        Page page;

        public ProfileWindow(bool skillsFirst = false) => page = skillsFirst ? Page.Skills : Page.Overview;

        public override string Title => "Character";
        public override bool Wide => true;
        public override bool RebuildOnChange => false;

        public override void Build(VisualElement body)
        {
            var tabs = UiKit.Div("tabs");
            foreach (Page p in System.Enum.GetValues(typeof(Page)))
            {
                Page value = p;
                var tab = UiKit.Btn(value.ToString(), () => { page = value; Ctx.Host.Rebuild(); }, "tab");
                tab.EnableInClassList("selected", value == page);
                tabs.Add(tab);
            }

            body.Add(tabs);

            switch (page)
            {
                case Page.Skills: BuildSkills(body); break;
                case Page.Statistics: BuildStatistics(body); break;
                default: BuildOverview(body); break;
            }
        }

        void BuildOverview(VisualElement body)
        {
            PlayerProfile profile = Ctx.State.Profile;
            PlayerStats s = Ctx.State.Stats;

            var header = UiKit.Div("profile-header");
            var badge = UiKit.Div("level-badge", "big");
            badge.Add(UiKit.Text(profile.Level.ToString(), "level-number"));
            header.Add(badge);

            var info = UiKit.Div("profile-info");
            var field = new TextField { value = profile.Name, maxLength = PlayerProfile.MaxNameLength };
            field.AddToClassList("name-field");
            info.Add(UiKit.Text("Name", "setting-name"));
            info.Add(field);
            info.Add(UiKit.Btn("Save name", () =>
            {
                profile.Rename(field.value);
                field.value = profile.Name;
                Ctx.Toast($"Name set to {profile.Name}");
            }, "btn-small", "btn-primary"));
            header.Add(info);
            body.Add(header);

            body.Add(WindowParts.Section("Experience"));
            var track = UiKit.Div("bar-track", "tall");
            var fill = UiKit.Div("bar-fill", "xp");
            fill.style.width = Length.Percent(profile.Progress * 100f);
            track.Add(fill);
            body.Add(track);
            body.Add(UiKit.Text(profile.IsMaxLevel ? "Max level reached" : $"{profile.Xp} / {profile.XpToNext} XP to level {profile.Level + 1}", "row-sub"));

            var stats = UiKit.Div("stats");
            stats.Add(Stat("Level", profile.Level.ToString()));
            stats.Add(Stat("Raids", s.raids.ToString()));
            stats.Add(Stat("Survived", $"{Mathf.RoundToInt(s.SurvivalRate * 100f)}%"));
            stats.Add(Stat("Kills", s.Kills.ToString()));
            body.Add(stats);
        }

        void BuildSkills(VisualElement body)
        {
            PlayerSkills skills = Ctx.State.Skills;
            int free = Ctx.State.FreeSkillPoints;
            var points = UiKit.Text(free > 0 ? $"SKILL POINTS: {free}   -   tap + to make a skill better" : "Skill points: 0   -   you get one with every level", "skill-points");
            points.EnableInClassList("ready", free > 0);
            body.Add(points);
            var row = DragScroll.Carousel("skill-row");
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

        static string Percent(float share) => $"{Mathf.RoundToInt(share * 100f)}%";

        void SkillRow(VisualElement body, PlayerSkills skills, Skill skill, string name, string how, string effect)
        {
            var card = UiKit.Div("item-card", "skill-card");
            var level = UiKit.Div("skill-level");
            level.Add(UiKit.Text(skills.Level(skill).ToString(), "skill-level-number"));
            level.Add(UiKit.Text("LVL", "skill-level-label"));
            card.Add(level);
            card.Add(UiKit.Text(name, "item-card-name"));
            card.Add(UiKit.Text(how, "item-card-sub"));

            var foot = UiKit.Div("item-card-foot");
            foot.Add(UiKit.Text(effect, "skill-effect"));
            var track = UiKit.Div("bar-track", "skill-track");
            var fill = UiKit.Div("bar-fill", "xp");
            fill.style.width = Length.Percent(skills.Progress(skill) * 100f);
            track.Add(fill);
            foot.Add(track);
            foot.Add(UiKit.Text(skills.Maxed(skill) ? "Max level" : $"{skills.XpInCurrentLevel(skill)} / {skills.XpToNext(skill)} XP", "item-card-sub"));
            if (Ctx.State.FreeSkillPoints > 0 && !skills.Maxed(skill))
            {
                var plus = UiKit.Btn("+", () => Spend(skill, name), "btn-primary", "skill-plus");
                foot.Add(plus);
                plus.schedule.Execute(() => plus.ToggleInClassList("pulse")).Every(450);
            }

            card.Add(foot);
            body.Add(card);
        }

        void Spend(Skill skill, string name)
        {
            if (!Ctx.State.TrySpendSkillPoint(skill))
                return;

            Ctx.Toast($"{name} is now level {Ctx.State.Skills.Level(skill)}!");
            Ctx.State.MarkSkillTipSeen();
            Ctx.Host.Rebuild();
        }

        void BuildStatistics(VisualElement body)
        {
            PlayerStats s = Ctx.State.Stats;

            body.Add(WindowParts.Section("Raids"));
            Tiles(body,
                ("Raids", s.raids.ToString()), ("Extracted", s.extractions.ToString()), ("Died", s.deaths.ToString()),
                ("Survival rate", Percent(s.SurvivalRate)), ("Loot value", s.lootValue + " c"));

            body.Add(WindowParts.Section("Kills"));
            Tiles(body,
                ("Total", s.Kills.ToString()), ("Scavengers", s.scavengerKills.ToString()), ("Raiders", s.raiderKills.ToString()),
                ("Bosses", s.bossKills.ToString()));

            body.Add(WindowParts.Section("Looting"));
            Tiles(body,
                ("Crates searched", s.containersSearched.ToString()), ("Bodies searched", s.bodiesSearched.ToString()),
                ("Items found", s.itemsLooted.ToString()));

            body.Add(WindowParts.Section("Combat"));
            Tiles(body,
                ("Shots fired", s.shotsFired.ToString()), ("Hits", s.shotsHit.ToString()), ("Accuracy", Percent(s.Accuracy)),
                ("Grenades thrown", s.grenadesThrown.ToString()));
        }

        static void Tiles(VisualElement body, params (string label, string value)[] tiles)
        {
            var row = UiKit.Div("stats");
            foreach (var (label, value) in tiles)
                row.Add(Stat(label, value));
            body.Add(row);
        }

        static VisualElement Stat(string label, string value)
        {
            var e = UiKit.Div("stat");
            e.Add(UiKit.Text(value, "stat-value"));
            e.Add(UiKit.Text(label, "stat-label"));
            return e;
        }
    }
}
