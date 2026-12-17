using System;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // What the windows need from the hub screen.
    public class HubContext
    {
        public GameState State;
        public ItemCatalog Items;
        public CosmeticCatalog Cosmetics;
        public Dustline.Hub.HubConfig Config;
        public Action<string> Toast;
        public ModalHost Host;
    }

    // One content page inside the modal window (storage, trader, settings ...).
    public abstract class HubWindow
    {
        protected HubContext Ctx { get; private set; }

        public void Attach(HubContext ctx) => Ctx = ctx;

        public abstract string Title { get; }

        // What the character behind the window says. Null for plain menus.
        public virtual string Speaker => null;
        public virtual string Speech => null;

        // Wider window for lists with many columns.
        public virtual bool Wide => false;

        // False if Build keeps its own state (for example while typing in a text field).
        public virtual bool RebuildOnChange => true;

        public abstract void Build(VisualElement body);

        public virtual void OnOpen() { }

        public virtual void OnClose() { }
    }

    // The window layer: dimmed background, a card with title, close button, optional speech bubble and a scrolling body.
    public class ModalHost
    {
        readonly VisualElement layer;
        readonly VisualElement dim;
        readonly VisualElement card;
        readonly Label title;
        readonly VisualElement speech;
        readonly Label speaker;
        readonly Label speechText;
        readonly Label speechGhost;
        bool rebuildQueued;
        readonly ScrollView body;
        readonly HubContext ctx;

        HubWindow current;
        IVisualElementScheduledItem typing;

        public bool IsOpen => current != null;
        public HubWindow Current => current;

        public event Action Opened;
        public event Action Closed;

        public ModalHost(VisualElement root, HubContext ctx)
        {
            this.ctx = ctx;
            ctx.Host = this;

            layer = UiKit.Div("modal-layer");
            dim = UiKit.Div("modal-dim");
            dim.RegisterCallback<PointerDownEvent>(e => { Close(); e.StopPropagation(); });
            layer.Add(dim);

            card = UiKit.Div("window");
            var header = UiKit.Div("window-header");
            title = UiKit.Text("", "window-title");
            header.Add(title);
            header.Add(UiKit.Div("spacer"));
            header.Add(UiKit.Btn("X", Close, "btn-close"));
            card.Add(header);

            speech = UiKit.Div("speech");
            speaker = UiKit.Text("", "speech-name");
            speechText = UiKit.Text("", "speech-text", "speech-typed");
            // invisible copy of the full text: it reserves the final height so the window never grows while typing
            speechGhost = UiKit.Text("", "speech-text", "speech-ghost");
            var speechBody = UiKit.Div("speech-body");
            speechBody.Add(speechGhost);
            speechBody.Add(speechText);
            speech.Add(speaker);
            speech.Add(speechBody);
            card.Add(speech);

            body = new ScrollView(ScrollViewMode.Vertical) { name = "window-body" };
            body.AddToClassList("window-body");
            body.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            body.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            DragScroll.Enable(body);
            card.Add(body);

            layer.Add(card);
            root.Add(layer);

            ctx.State.Changed += OnStateChanged;
        }

        public void Dispose()
        {
            ctx.State.Changed -= OnStateChanged;
            current?.OnClose();
            current = null;
        }

        public void Open(HubWindow window)
        {
            if (current != null)
                current.OnClose();

            current = window;
            window.Attach(ctx);

            title.text = window.Title;
            card.EnableInClassList("wide", window.Wide);
            ShowSpeech(window);

            window.OnOpen();
            Rebuild();

            layer.AddToClassList("shown");
            // two steps, so the transition starts from the closed state
            layer.schedule.Execute(() => layer.AddToClassList("open")).StartingIn(20);
            Opened?.Invoke();
        }

        public void Close()
        {
            if (current == null)
                return;

            current.OnClose();
            current = null;
            typing?.Pause();

            layer.RemoveFromClassList("open");
            layer.schedule.Execute(() =>
            {
                if (current == null)
                    layer.RemoveFromClassList("shown");
            }).StartingIn(220);
            Closed?.Invoke();
        }

        void ShowSpeech(HubWindow window)
        {
            bool talks = !string.IsNullOrEmpty(window.Speech);
            speech.style.display = talks ? DisplayStyle.Flex : DisplayStyle.None;
            typing?.Pause();
            if (!talks)
                return;

            speaker.text = window.Speaker ?? string.Empty;
            string full = window.Speech;
            speechText.text = string.Empty;
            speechGhost.text = full;
            int shown = 0;
            typing = speechText.schedule.Execute(() =>
            {
                shown = Mathf.Min(full.Length, shown + 2);
                speechText.text = full.Substring(0, shown);
                if (shown >= full.Length)
                    typing.Pause();
            }).Every(18);
        }

        // Rebuilds the page, keeping the scroll position.
        public void Rebuild()
        {
            if (current == null)
                return;

            RebuildNow();
        }

        void RebuildNow()
        {
            Vector2 scroll = body.scrollOffset;
            body.Clear();
            current.Build(body.contentContainer);
            body.schedule.Execute(() => body.scrollOffset = scroll).StartingIn(1);
        }

        // A click handler changes the state while its own button is still being pressed.
        // Rebuilding right there removes the button mid-click, so the rebuild waits for the next tick.
        void OnStateChanged()
        {
            if (current == null || !current.RebuildOnChange || rebuildQueued)
                return;

            rebuildQueued = true;
            body.schedule.Execute(() =>
            {
                rebuildQueued = false;
                if (current != null && current.RebuildOnChange)
                    RebuildNow();
            }).StartingIn(0);
        }
    }
}
