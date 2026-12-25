using System;
using Dustline.Profile;
using Dustline.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.Online
{
    // The page over everything: connecting, no connection, maintenance, update, and the choice between two saves.
    public sealed class ConnectScreen
    {
        static readonly Color Ground = new Color(0.12f, 0.105f, 0.09f), Gold = new Color(0.95f, 0.71f, 0.2f), Paper = new Color(0.96f, 0.94f, 0.86f);

        readonly GameObject holder;
        readonly VisualElement page, cards;
        readonly Label title, words;
        readonly Button again;

        public bool Asking { get; private set; }

        public static ConnectScreen Make(Transform parent, Action retry) => new ConnectScreen(parent, retry);

        ConnectScreen(Transform parent, Action retry)
        {
            holder = new GameObject("Connect Screen");
            holder.transform.SetParent(parent, false);
            holder.SetActive(false);
            var document = holder.AddComponent<UIDocument>();
            document.panelSettings = Resources.Load<PanelSettings>("UI/LoadingPanel");
            holder.SetActive(true);

            page = new VisualElement { name = "connect-screen" };
            page.style.position = Position.Absolute;
            page.style.left = page.style.top = page.style.right = page.style.bottom = 0f;
            page.style.backgroundColor = Ground;
            page.style.alignItems = Align.Center;
            page.style.justifyContent = Justify.Center;
            var frame = new VisualElement();
            Art(frame, "UI/panel_window", 72);
            frame.style.alignItems = Align.Center;
            frame.style.minWidth = 900f;
            frame.style.maxWidth = Length.Percent(96f);
            frame.style.paddingLeft = frame.style.paddingRight = 60f;
            frame.style.paddingTop = 44f;
            frame.style.paddingBottom = 52f;
            page.Add(frame);
            frame.Add(title = Line(88f, Gold));
            frame.Add(words = Line(42f, Paper));
            frame.Add(cards = new VisualElement());
            cards.style.flexDirection = FlexDirection.Row;
            frame.Add(again = Knob("TRY AGAIN", retry));
            page.style.display = DisplayStyle.None;
            document.rootVisualElement.Add(page);
        }

        public void Show(OnlineSession session)
        {
            if (Asking)
                return;
            title.text = OnlineText.Title(session.State);
            words.text = OnlineText.Words(session.State, session.Hello.maintenance);
            bool elsewhere = session.State == OnlineState.OtherDevice;
            bool waits = elsewhere || session.State == OnlineState.Banned || session.State == OnlineState.Offline || session.State == OnlineState.Maintenance;
            again.style.display = waits ? DisplayStyle.Flex : DisplayStyle.None;
            int seconds = Mathf.CeilToInt(session.RetryIn);
            again.text = elsewhere ? "PLAY HERE" : seconds > 0 ? $"TRY AGAIN ({seconds})" : "TRY AGAIN";
            page.style.display = DisplayStyle.Flex;
        }

        public void UpdateNeeded()
        {
            // stays: there is nothing to choose
            Asking = true;
            title.text = UI.UpdateScreen.Title;
            words.text = UI.UpdateScreen.Words;
            again.style.display = DisplayStyle.None;
            page.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            if (!Asking)
                page.style.display = DisplayStyle.None;
        }

        // Two saves went on without each other. done(true): the one on this device.
        public void Ask(SaveData here, SaveData there, long thereAt, Action<bool> done)
        {
            Asking = true;
            title.text = "TWO CAMPS";
            words.text = "This device and your account hold different progress. Which one counts?";
            again.style.display = DisplayStyle.None;
            cards.Clear();
            void Pick(bool mine)
            {
                Asking = false;
                cards.Clear();
                done(mine);
            }
            cards.Add(Card("THIS DEVICE", here, "", () => Pick(true)));
            cards.Add(Card("YOUR ACCOUNT", there, thereAt > 0 ? Pass.LiveClock.FromUnix(thereAt).ToLocalTime().ToString("dd MMM, HH:mm", System.Globalization.CultureInfo.InvariantCulture) : "", () => Pick(false)));
            page.style.display = DisplayStyle.Flex;
        }

        static VisualElement Card(string head, SaveData save, string when, Action pick)
        {
            var card = new VisualElement();
            Art(card, "UI/panel_card", 36);
            card.style.width = 560f;
            card.style.marginLeft = card.style.marginRight = 14f;
            card.style.paddingLeft = card.style.paddingRight = 26f;
            card.style.paddingTop = card.style.paddingBottom = 24f;
            card.style.alignItems = Align.Center;
            card.Add(Line(52f, Gold, head));
            card.Add(Line(44f, Paper, $"Level {LevelOf(save)}"));
            card.Add(Line(36f, Paper, $"{UI.ProfileWindow.Short(save.coins)} coins, {UI.ProfileWindow.Short(save.crystals)} crystals"));
            card.Add(Line(36f, Paper, $"{save.stats?.raids ?? 0} raids{(when.Length > 0 ? ", " + when : "")}"));
            card.Add(Knob("PLAY THIS", pick));
            return card;
        }

        static int LevelOf(SaveData save) =>
            new PlayerProfile(save.playerName, save.xpCurve < PlayerProfile.Curve ? PlayerProfile.FromOldCurve(save.totalXp) : save.totalXp).Level;

        // The painted frames of the other windows. This page has its own document without their style sheet.
        internal static void Art(VisualElement e, string picture, int slice)
        {
            e.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>(picture));
            e.style.backgroundColor = Color.clear;
            e.style.unitySliceLeft = e.style.unitySliceRight = e.style.unitySliceTop = e.style.unitySliceBottom = slice;
        }

        static Button Knob(string text, Action click)
        {
            var button = new Button(click) { text = text };
            Art(button, "UI/btn_primary", 30);
            button.style.fontSize = 46f;
            button.style.color = Color.white;
            button.style.textShadow = new TextShadow { offset = new Vector2(0f, 2f), color = new Color(0f, 0f, 0f, 0.45f) };
            button.style.height = 96f;
            button.style.minWidth = 300f;
            button.style.paddingLeft = button.style.paddingRight = 48f;
            button.style.paddingTop = 4f;
            button.style.paddingBottom = 12f;
            button.style.marginTop = 14f;
            button.style.borderTopWidth = button.style.borderBottomWidth = button.style.borderLeftWidth = button.style.borderRightWidth = 0f;
            button.style.unityTextAlign = TextAnchor.MiddleCenter;
            button.style.unityFontDefinition = Bebas;
            return button;
        }

        static StyleFontDefinition Bebas => new StyleFontDefinition(FontDefinition.FromFont(Resources.Load<Font>("UI/BebasNeue-Regular")));

        internal static Label Line(float size, Color color, string text = "")
        {
            var label = new Label(text);
            label.style.fontSize = size;
            label.style.color = color;
            label.style.marginBottom = 14f;
            label.style.maxWidth = 1500f;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.unityFontDefinition = Bebas;
            return label;
        }
    }
}
