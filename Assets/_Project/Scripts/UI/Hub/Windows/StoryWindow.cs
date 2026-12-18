using System;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // Somebody talks to the player: a speech bubble and one button.
    public class StoryWindow : HubWindow
    {
        readonly string title;
        readonly string who;
        readonly string text;
        readonly string button;
        readonly Action closed;

        public StoryWindow(string title, string who, string text, string button, Action closed = null)
        {
            this.title = title;
            this.who = who;
            this.text = text;
            this.button = button;
            this.closed = closed;
        }

        public override string Title => title;
        public override string Speaker => who;
        public override string Speech => text;
        public override bool Wide => true;
        public override bool RebuildOnChange => false;

        public override void Build(VisualElement body)
        {
            var row = UiKit.Div("story-row");
            row.Add(UiKit.Btn(button, () => Ctx.Host.Close(), "btn-primary", "btn-big"));
            body.Add(row);
        }

        public override void OnClose() => closed?.Invoke();
    }
}
