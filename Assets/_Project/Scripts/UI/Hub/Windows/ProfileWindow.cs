using Dustline.Profile;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // Name, level and progress of the player.
    public class ProfileWindow : HubWindow
    {
        public override string Title => "Profile";
        public override bool RebuildOnChange => false;

        public override void Build(VisualElement body)
        {
            PlayerProfile profile = Ctx.State.Profile;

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
            stats.Add(Stat("Total XP", profile.TotalXp.ToString()));
            stats.Add(Stat("Skill points", profile.SkillPoints.ToString()));
            body.Add(stats);
            body.Add(WindowParts.Hint("Earn XP by clearing enemies and extracting loot. Skill points will unlock upgrades in a later update."));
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
