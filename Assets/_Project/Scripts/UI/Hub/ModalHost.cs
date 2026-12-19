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

        // Nearly the whole screen (inventory grids need the room on a phone).
        public virtual bool FullScreen => false;

        // False if Build keeps its own state (for example while typing in a text field).
        public virtual bool RebuildOnChange => true;

        // True: the raid stops while this window is open. A container window leaves the game running (searching is risky).
        public virtual bool PausesGame => true;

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
        readonly VisualElement header;
        readonly Label title;
        readonly VisualElement speech;
        readonly Label speaker;
        readonly Label speechText;
        readonly Label speechGhost;
        readonly VisualElement face;
        readonly VisualElement hint;
        readonly Label hintText;
        bool rebuildQueued;
        readonly ScrollView body;
        readonly VisualElement popupLayer;
        readonly VisualElement popupHolder;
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
            header = UiKit.Div("window-header");
            header.pickingMode = PickingMode.Ignore;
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
            // who is talking: the face with the name below it
            var who = UiKit.Div("speech-who");
            face = UiKit.Div("speech-face");
            who.Add(face);
            who.Add(speaker);
            speech.Add(who);
            speech.Add(speechBody);
            card.Add(speech);

            // guidance inside a window takes its own line, so it never lies on top of other texts
            hint = UiKit.Div("window-hint");
            var hintFace = UiKit.Div("window-hint-face");
            Portraits.Apply(hintFace, "Mara");
            hint.Add(hintFace);
            hintText = UiKit.Text("", "window-hint-text");
            hint.Add(hintText);
            hint.style.display = DisplayStyle.None;
            card.Add(hint);

            body = new ScrollView(ScrollViewMode.Vertical) { name = "window-body" };
            body.AddToClassList("window-body");
            body.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            body.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            DragScroll.Enable(body);
            card.Add(body);

            // small pop-up on top of the window (item details and the like)
            popupLayer = UiKit.Div("popup-layer");
            popupLayer.style.display = DisplayStyle.None;
            var popupDim = UiKit.Div("popup-dim");
            popupDim.RegisterCallback<PointerDownEvent>(e => { HidePopup(); e.StopPropagation(); });
            popupLayer.Add(popupDim);
            popupHolder = UiKit.Div("popup");
            popupLayer.Add(popupHolder);
            card.Add(popupLayer);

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
            popupHost = null;
            ShowPopup(null);
            SetHint(null);
            window.Attach(ctx);

            title.text = window.Title;
            card.EnableInClassList("wide", window.Wide);
            card.EnableInClassList("full", window.FullScreen);
            card.EnableInClassList("compact", window is StoryWindow);
            // full screen: the header is only the close button, floating in the corner above the content
            if (window.FullScreen)
                header.BringToFront();
            else
                header.SendToBack();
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
            popupHost = null;
            ShowPopup(null);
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
            face.style.display = Portraits.Apply(face, window.Speaker) ? DisplayStyle.Flex : DisplayStyle.None;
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

        // A line of guidance at the top of the open window, null hides it.
        public void SetHint(string message)
        {
            hint.style.display = string.IsNullOrEmpty(message) ? DisplayStyle.None : DisplayStyle.Flex;
            hintText.text = message ?? string.Empty;
        }

        // Shows content in a small pop-up over the window. Windows call this from Build, null hides it.
        public void ShowPopup(VisualElement content)
        {
            popupHolder.Clear();
            if (content == null)
            {
                popupLayer.style.display = DisplayStyle.None;
                return;
            }

            popupHolder.Add(content);
            popupLayer.style.display = DisplayStyle.Flex;
        }

        public void HidePopup()
        {
            popupHost?.Invoke();
            ShowPopup(null);
            Rebuild();
        }

        // set by a window so it can forget its selection when the pop-up is dismissed
        Action popupHost;
        public void OnPopupDismissed(Action callback) => popupHost = callback;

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
            var rows = new System.Collections.Generic.Dictionary<string, Vector2>();
            body.contentContainer.Query<ScrollView>(className: "carousel").ForEach(row => rows[row.name] = row.scrollOffset);
            body.Clear();
            current.Build(body.contentContainer);
            body.contentContainer.Query<ScrollView>(className: "carousel").ForEach(row =>
            {
                if (rows.TryGetValue(row.name, out Vector2 offset))
                    row.schedule.Execute(() => row.scrollOffset = offset).StartingIn(30);
            });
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
