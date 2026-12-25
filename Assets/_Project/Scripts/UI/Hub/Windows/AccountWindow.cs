using System;
using System.Globalization;
using System.Threading.Tasks;
using Dustline.Online;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // Settings, "Delete account". The first tap only asks, the second one tells the server, which waits 14 days.
    // While the account is about to go the camp opens this window once per start.
    public class AccountWindow : HubWindow
    {
        public override string Title => "Delete account";

        bool sure, busy;

        static AccountDeletion Deletion => OnlineService.Current?.Deletion;

        public static string Day(long unix) =>
            Pass.LiveClock.FromUnix(unix).ToLocalTime().ToString("d MMMM yyyy", CultureInfo.InvariantCulture);

        public override void Build(VisualElement body)
        {
            AccountDeletion deletion = Deletion;
            if (deletion == null)
            {
                body.Add(WindowParts.Hint("This game runs without a server, there is no account."));
                return;
            }

            var buttons = UiKit.Div("report-buttons");
            if (deletion.At > 0)
            {
                body.Add(WindowParts.Section($"Your account will be deleted on {Day(deletion.At)}"));
                body.Add(WindowParts.Hint("You can play until then. After that day nobody can bring it back, not even we."));
                buttons.Add(Named("account-keep", UiKit.Btn("Keep my account", () => _ = Do(deletion.Keep, "Your account stays"), "btn-primary", "plain")));
                buttons.Add(Named("account-close", UiKit.Btn("Close", Ctx.Host.Close, "plain")));
            }
            else
            {
                body.Add(WindowParts.Section(sure ? "Are you sure?" : "What goes"));
                body.Add(WindowParts.Hint("Everything the server holds about you: name, level, camp, items, coins, crystals, also bought ones, friends, clan and letters."));
                body.Add(WindowParts.Hint($"It happens {AccountDeletion.Days} days after you ask for it. Until then you can play on and change your mind here."));
                if (sure)
                {
                    buttons.Add(Named("account-no", UiKit.Btn("Cancel", () => Ask(false), "btn-primary", "plain")));
                    buttons.Add(Named("account-yes", UiKit.Btn("Yes, delete it", () => _ = Do(deletion.Delete, null), "plain")));
                }
                else
                    buttons.Add(Named("account-delete", UiKit.Btn("Delete my account", () => Ask(true), "plain")));
            }
            buttons.SetEnabled(!busy);
            body.Add(buttons);
        }

        void Ask(bool now)
        {
            sure = now;
            Ctx.Host.Rebuild();
        }

        async Task Do(Func<Task<string>> action, string done)
        {
            if (busy)
                return;
            busy = true;
            Ctx.Host.Rebuild();
            string code = await action();
            busy = sure = false;
            // null: the page says it all
            if (code != null || done != null)
                Ctx.Toast(code == null ? done : OnlineText.OfClan(code));
            Ctx.Host.Rebuild();
        }

        static Button Named(string name, Button button)
        {
            button.name = name;
            return button;
        }
    }
}
