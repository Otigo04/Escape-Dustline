using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The end of the line for a game that is too old for the progress of the player: it says so and starts nothing.
    public static class UpdateScreen
    {
        public const string Title = "UPDATE NEEDED";
        public const string Words = "Your progress comes from a newer version of the game.\nUpdate Dustline to play on. Nothing is lost.";

        public static void Show()
        {
            var panel = Resources.Load<PanelSettings>("UI/LoadingPanel");
            if (panel == null || !Application.isPlaying)
                return;

            var go = new GameObject("Update Screen");
            go.SetActive(false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = panel;
            go.SetActive(true);

            var page = new VisualElement();
            page.style.position = Position.Absolute;
            page.style.left = page.style.top = page.style.right = page.style.bottom = 0f;
            page.style.backgroundColor = new Color(0.12f, 0.105f, 0.09f);
            page.style.alignItems = Align.Center;
            page.style.justifyContent = Justify.Center;
            page.Add(Line(Title, 110f, new Color(0.95f, 0.71f, 0.2f)));
            page.Add(Line(Words, 46f, new Color(0.96f, 0.94f, 0.86f)));
            document.rootVisualElement.Add(page);
        }

        static Label Line(string text, float size, Color color)
        {
            var label = new Label(text);
            label.style.fontSize = size;
            label.style.color = color;
            label.style.marginBottom = 24f;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/BebasNeue-Regular"));
            return label;
        }
    }
}
