using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.Online
{
    // The line of the studio on the screen, in the camp and in the raid. It sits left of the middle under the top row,
    // between the quest hint and the letters: measured, the only place that is free in both from 4:3 to 20:9. Its own document, so no screen has to know about it.
    public sealed class BannerLine
    {
        readonly VisualElement holder;
        readonly Label words;

        public BannerLine(Transform parent, Action close)
        {
            var go = new GameObject("Banner Line");
            go.transform.SetParent(parent, false);
            go.SetActive(false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = Resources.Load<PanelSettings>("UI/LoadingPanel");
            // below the loading screen and the connection screen
            document.sortingOrder = -1f;
            go.SetActive(true);

            holder = new VisualElement { name = "banner-line", pickingMode = PickingMode.Ignore };
            holder.style.position = Position.Absolute;
            holder.style.left = Length.Percent(21.5f);
            holder.style.right = Length.Percent(44f);
            holder.style.top = Length.Percent(16f);
            holder.style.alignItems = Align.Center;
            holder.style.display = DisplayStyle.None;

            var box = new VisualElement { name = "banner-box", pickingMode = PickingMode.Ignore };
            ConnectScreen.Art(box, "UI/panel_tooltip", 30);
            box.style.flexDirection = FlexDirection.Row;
            box.style.alignItems = Align.Center;
            box.style.paddingLeft = 30f;
            box.style.paddingRight = 14f;
            box.style.paddingTop = box.style.paddingBottom = 8f;
            box.style.maxWidth = Length.Percent(100f);
            holder.Add(box);

            words = ConnectScreen.Line(28f, new Color(1f, 0.93f, 0.8f));
            words.name = "banner-text";
            words.enableRichText = false;
            words.pickingMode = PickingMode.Ignore;
            words.style.flexShrink = 1f;
            words.style.marginBottom = 0f;
            box.Add(words);

            var x = new Button(close) { name = "banner-close", text = "X" };
            ConnectScreen.Art(x, "UI/btn_danger", 0);
            x.style.fontSize = 34f;
            x.style.color = Color.white;
            x.style.unityTextAlign = TextAnchor.MiddleCenter;
            x.style.unityFontDefinition = words.style.unityFontDefinition;
            x.style.paddingLeft = x.style.paddingRight = x.style.paddingTop = 0f;
            x.style.paddingBottom = 6f;
            x.style.width = x.style.height = 64f;
            x.style.flexShrink = 0f;
            x.style.marginLeft = 14f;
            x.style.borderTopWidth = x.style.borderBottomWidth = x.style.borderLeftWidth = x.style.borderRightWidth = 0f;
            box.Add(x);
            document.rootVisualElement.Add(holder);
        }

        // null hides it
        public void Show(string text)
        {
            holder.style.display = text != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (text != null && words.text != text)
                words.text = text;
        }
    }
}
