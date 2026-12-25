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
            page.Add(title = Line(110f, Gold));
            page.Add(words = Line(46f, Paper));
            page.Add(cards = new VisualElement());
            cards.style.flexDirection = FlexDirection.Row;
            page.Add(again = Knob("TRY AGAIN", retry));
            page.style.display = DisplayStyle.None;
            document.rootVisualElement.Add(page);
        }

        public void Show(OnlineSession session)
        {
            if (Asking)
                return;
            title.text = OnlineText.Title(session.State);
            words.text = OnlineText.Words(session.State, session.Hello.maintenance);
            bool waits = session.State == OnlineState.Offline || session.State == OnlineState.Maintenance;
            again.style.display = waits ? DisplayStyle.Flex : DisplayStyle.None;
            int seconds = Mathf.CeilToInt(session.RetryIn);
            again.text = seconds > 0 ? $"TRY AGAIN ({seconds})" : "TRY AGAIN";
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
            words.text = "This device and your account hold different progress. Which one do you want to play on?";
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
            card.style.width = 620f;
            card.style.marginLeft = card.style.marginRight = 24f;
            card.style.paddingLeft = card.style.paddingRight = card.style.paddingTop = card.style.paddingBottom = 28f;
            card.style.backgroundColor = new Color(0.2f, 0.175f, 0.15f);
            card.style.alignItems = Align.Center;
            card.Add(Line(60f, Gold, head));
            card.Add(Line(44f, Paper, $"Level {LevelOf(save)}, {save.coins} coins, {save.crystals} crystals"));
            card.Add(Line(40f, Paper, $"{save.stats?.raids ?? 0} raids{(when.Length > 0 ? ", " + when : "")}"));
            card.Add(Knob("PLAY THIS", pick));
            return card;
        }

        static int LevelOf(SaveData save) => new PlayerProfile(save.playerName, save.totalXp).Level;

        static Button Knob(string text, Action click)
        {
            var button = new Button(click) { text = text };
            button.style.fontSize = 52f;
            button.style.color = Ground;
            button.style.backgroundColor = Gold;
            button.style.paddingLeft = button.style.paddingRight = 44f;
            button.style.paddingTop = button.style.paddingBottom = 16f;
            button.style.marginTop = 20f;
            button.style.borderTopWidth = button.style.borderBottomWidth = button.style.borderLeftWidth = button.style.borderRightWidth = 0f;
            button.style.unityFontDefinition = Bebas;
            return button;
        }

        static StyleFontDefinition Bebas => new StyleFontDefinition(FontDefinition.FromFont(Resources.Load<Font>("UI/BebasNeue-Regular")));

        static Label Line(float size, Color color, string text = "")
        {
            var label = new Label(text);
            label.style.fontSize = size;
            label.style.color = color;
            label.style.marginBottom = 24f;
            label.style.maxWidth = 1500f;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.unityFontDefinition = Bebas;
            return label;
        }
    }
}
