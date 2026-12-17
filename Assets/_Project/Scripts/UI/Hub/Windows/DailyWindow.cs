using System;
using Dustline.Economy;
using Dustline.Profile;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The camp elder's daily reward: seven days, bigger every day, a few crystals on the last one.
    public class DailyWindow : HubWindow
    {
        readonly bool withElder;

        public DailyWindow(bool withElder) => this.withElder = withElder;

        public override string Title => "Daily Reward";
        public override string Speaker => withElder ? "Camp Elder" : null;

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

        public override void Build(VisualElement body)
        {
            DailyBonus daily = Ctx.State.Daily;
            bool canClaim = daily.CanClaim(Today);
            int next = daily.NextDay(Today);

            body.Add(UiKit.Text($"Streak: {daily.Streak} {UiKit.Plural(daily.Streak, "day", "days")}", "section-title"));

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
                card.Add(UiKit.Text(DailyBonus.CoinsFor(day).ToString(), "day-value"));
                if (DailyBonus.CrystalsFor(day) > 0)
                    card.Add(UiKit.Text($"+{DailyBonus.CrystalsFor(day)} crystals", "day-bonus"));
                if (done)
                    card.Add(WindowParts.Tag("Claimed", "tag-ok"));
                days.Add(card);
            }
            body.Add(days);
            UiKit.PopChildren(days, 45);

            var claim = UiKit.Btn(canClaim ? "Claim reward" : "Come back tomorrow", Claim, "btn-primary", "btn-big");
            claim.SetEnabled(canClaim);
            claim.style.marginTop = 24;
            body.Add(claim);
        }

        void Claim()
        {
            int day = Ctx.State.Daily.Claim(Today, Ctx.State.Wallet);
            if (day <= 0)
                return;

            int crystals = DailyBonus.CrystalsFor(day);
            Ctx.Toast(crystals > 0 ? $"Day {day}: +{DailyBonus.CoinsFor(day)} coins and +{crystals} crystals" : $"Day {day}: +{DailyBonus.CoinsFor(day)} coins");
            Ctx.State.NotifySettingsChanged();
        }
    }
}
