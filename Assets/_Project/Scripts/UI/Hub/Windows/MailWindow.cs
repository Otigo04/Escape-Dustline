using System;
using Dustline.Loot;
using Dustline.Mail;
using Dustline.Pass;
using Dustline.Profile;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The camp mailbox: letters on the left (newest first), the open letter on the right with its gift and a Claim button.
    // Opening a letter marks it read. Style in Resources/UI/Mail.uss, rows have a fixed height so claiming never moves
    // the list.
    public class MailWindow : HubWindow
    {
        string selected;

        public override string Title => "Mailbox";
        public override bool Wide => true;

        public MailWindow(string letterId = null) => selected = letterId;

        // The number on the mailbox button.
        public static int Pending()
        {
            Mailbox box = GameMail.Current;
            return box != null ? box.Pending : 0;
        }

        public override void Build(VisualElement body)
        {
            var style = Resources.Load<StyleSheet>("UI/Mail");
            if (style != null && !body.styleSheets.Contains(style))
                body.styleSheets.Add(style);

            Mailbox box = GameMail.Current;
            if (box == null)
            {
                body.Add(WindowParts.Hint("The mailbox is empty."));
                return;
            }

            var letters = box.Letters;
            MailMessage pick = selected != null ? box.Find(selected) : null;
            if (pick == null && letters.Count > 0)
                pick = letters.Find(m => m.GiftWaiting) ?? letters.Find(m => !m.read) ?? letters[0];
            selected = pick?.id;
            if (pick != null && !pick.read)
                box.MarkRead(pick.id);

            var root = UiKit.Div("trade", "mail");
            var left = UiKit.Div("mail-left");

            var list = new ScrollView(ScrollViewMode.Vertical);
            // opening a letter rebuilds the window: the list stays where it was scrolled to
            DragScroll.Keep(list, "mail-list");
            list.AddToClassList("trade-list");
            list.AddToClassList("mail-list");
            list.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            list.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            list.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            DragScroll.Enable(list);
            foreach (MailMessage m in letters)
                list.Add(Row(box, m));
            if (letters.Count == 0)
                list.Add(WindowParts.Hint("No letters. News from the camp and gifts arrive here."));
            left.Add(list);

            var foot = UiKit.Div("mail-foot");
            var claimAll = UiKit.Btn("Claim all", () => ClaimAll(box), "btn-small", "btn-primary", "plain");
            claimAll.name = "mail-claim-all";
            claimAll.SetEnabled(box.GiftsWaiting > 0);
            foot.Add(claimAll);
            var clear = UiKit.Btn("Delete read", () =>
            {
                int n = box.DeleteRead();
                selected = null;
                Ctx.Toast(n > 0 ? $"{n} {UiKit.Plural(n, "letter", "letters")} deleted" : "Nothing to delete");
                Ctx.Host.Rebuild();
            }, "btn-small", "plain");
            clear.name = "mail-delete-read";
            foot.Add(clear);
            left.Add(foot);
            root.Add(left);

            var side = UiKit.Div("trade-side", "mail-side");
            if (pick == null)
                side.Add(UiKit.Text("No letter open.", "gv-hint"));
            else
                Letter(side, box, pick);
            root.Add(side);
            body.Add(root);
        }

        VisualElement Row(Mailbox box, MailMessage m)
        {
            var row = UiKit.Div("mail-row");
            row.name = "mail-" + m.id;
            row.EnableInClassList("selected", m.id == selected);
            row.EnableInClassList("unread", !m.read);
            row.EnableInClassList("announcement", m.announcement);

            var mark = UiKit.Div("mail-mark");
            mark.Add(UiKit.Icon(UiKit.UiIcon(m.GiftWaiting ? "ui_gift" : "ui_mail"), "mail-mark-icon"));
            row.Add(mark);

            var text = UiKit.Div("mail-row-text");
            text.Add(UiKit.Text(m.subject, "mail-row-subject"));
            text.Add(UiKit.Text($"{m.from}  ·  {Age(box, m)}", "mail-row-sub"));
            row.Add(text);

            if (m.GiftWaiting)
                row.Add(UiKit.Text("GIFT", "mail-badge", "badge-gift"));
            else if (!m.read)
                row.Add(UiKit.Text("NEW", "mail-badge", "badge-new"));

            row.RegisterCallback<ClickEvent>(e =>
            {
                selected = m.id;
                Ctx.Host.Rebuild();
            });
            return row;
        }

        void Letter(VisualElement side, Mailbox box, MailMessage m)
        {
            if (m.announcement)
                side.Add(UiKit.Text("ANNOUNCEMENT", "mail-tag"));
            side.Add(UiKit.Text(m.subject, "trade-title", "mail-subject"));
            string meta = $"From {m.from}  ·  {Age(box, m)}";
            if (m.expiresUtc > 0)
                meta += "  ·  " + Expiry(box, m);
            side.Add(UiKit.Text(meta, "trade-label", "mail-meta"));

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            DragScroll.Keep(scroll, "mail-letter-" + m.id);
            scroll.AddToClassList("mail-body");
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            DragScroll.Enable(scroll);
            scroll.Add(UiKit.Text(m.body ?? "", "mail-text"));
            side.Add(scroll);

            if (m.HasGift)
            {
                var gifts = UiKit.Div("mail-gifts");
                gifts.EnableInClassList("claimed", m.claimed);
                foreach (PassReward r in m.attachments)
                    gifts.Add(Reward(r));
                side.Add(gifts);
            }

            var buttons = UiKit.Div("mail-buttons");
            if (m.GiftWaiting)
            {
                var claim = UiKit.Btn("Claim", () => Claim(box, m), "btn-primary");
                claim.name = "mail-claim";
                buttons.Add(claim);
            }
            else
            {
                if (m.claimed)
                    buttons.Add(WindowParts.Tag("Claimed", "tag-ok"));
                var delete = UiKit.Btn("Delete", () =>
                {
                    MailResult result = box.Delete(m.id);
                    if (result != MailResult.Ok)
                        Ctx.Toast(Mailbox.Describe(result));
                    selected = null;
                    Ctx.Host.Rebuild();
                }, "btn-small", "plain");
                delete.name = "mail-delete";
                buttons.Add(delete);
            }
            side.Add(buttons);
        }

        VisualElement Reward(PassReward r)
        {
            var view = UiKit.Div("pass-reward", "mail-reward");
            Sprite icon = null;
            string text = r.count.ToString();
            Rarity rarity = Rarity.Common;
            switch (r.kind)
            {
                case "COINS": icon = UiKit.UiIcon("ui_coin"); break;
                case "CRYSTALS": icon = UiKit.UiIcon("ui_crystal"); rarity = Rarity.Rare; break;
                case "ITEM":
                    if (Ctx.Items != null && Ctx.Items.TryGet(r.id, out ItemDefinition item))
                    {
                        icon = item.Icon;
                        rarity = item.Rarity;
                    }
                    text = "x" + r.count;
                    break;
                case "COSMETIC":
                    icon = UiKit.UiIcon(r.id);
                    text = Ctx.Cosmetics != null && Ctx.Cosmetics.TryGet(r.id, out CosmeticDefinition c) ? c.DisplayName : r.id;
                    rarity = Rarity.Epic;
                    break;
            }
            view.AddToClassList("rarity-" + rarity.ToString().ToLowerInvariant());
            view.Add(UiKit.Icon(icon, "pass-reward-icon"));
            view.Add(UiKit.Text(text, "pass-reward-text"));
            return view;
        }

        void Claim(Mailbox box, MailMessage m)
        {
            int coins = Ctx.State.Wallet.Coins;
            MailResult result = box.Claim(m.id);
            if (result != MailResult.Ok)
            {
                Ctx.Toast(Mailbox.Describe(result));
                return;
            }
            Ctx.Toast("Gift claimed");
            if (Ctx.State.Wallet.Coins > coins)
                Ctx.CoinBurst?.Invoke(Ctx.State.Wallet.Coins - coins);
            Ctx.Host.Rebuild();
        }

        void ClaimAll(Mailbox box)
        {
            int coins = Ctx.State.Wallet.Coins;
            int n = box.ClaimAll();
            Ctx.Toast(n > 0 ? $"{n} {UiKit.Plural(n, "gift", "gifts")} claimed" : Mailbox.Describe(MailResult.StorageFull));
            if (Ctx.State.Wallet.Coins > coins)
                Ctx.CoinBurst?.Invoke(Ctx.State.Wallet.Coins - coins);
            Ctx.Host.Rebuild();
        }

        static string Age(Mailbox box, MailMessage m)
        {
            long seconds = Math.Max(0, GameMail.UnixSeconds(DateTime.UtcNow) - m.sentUtc);
            if (seconds < 60)
                return "just now";
            if (seconds < 3600)
                return $"{seconds / 60}m ago";
            if (seconds < 86400)
                return $"{seconds / 3600}h ago";
            return $"{seconds / 86400}d ago";
        }

        static string Expiry(Mailbox box, MailMessage m)
        {
            long left = m.expiresUtc - GameMail.UnixSeconds(DateTime.UtcNow);
            if (left <= 0)
                return "expired";
            if (left < 3600)
                return $"{Math.Max(1, left / 60)}m left";
            if (left < 86400)
                return $"{left / 3600}h left";
            return $"{left / 86400}d left";
        }
    }
}
