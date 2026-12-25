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
        // a message with the face of a quest giver (QuestKinds) in front; null where there is no camp
        public Action<string, string> ToastFrom;
        // coins fly and the screen flashes, for money coming in
        public Action<int> CoinBurst;
        public ModalHost Host;
        // takes a picture of the game and opens the bug report; null where there is none
        public Action ReportBug;
        // opens a trader's Quests page by his stock id (deliveries are handed over there); null where there is no camp
        public Action<string> OpenTraderQuests;
        // opens the crystal page of the shop; null where there is no camp
        public Action OpenCrystals;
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

        // False: a tap on the dimmed background does not close it (something typed would be lost).
        public virtual bool ClosesOutside => true;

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
        // the page: never scrolls down. Too tall content is scaled to fit, rows of cards are swiped sideways.
        readonly VisualElement body;
        readonly VisualElement content;
        float fit = 1f;
        readonly VisualElement popupLayer;
        readonly VisualElement popupHolder;
        readonly HubContext ctx;

        HubWindow current;
        IVisualElementScheduledItem typing;

        public bool IsOpen => current != null;
        public HubWindow Current => current;

        // Out of sight for the picture of a bug report, still open.
        public bool Veiled { set => layer.style.opacity = value ? new StyleFloat(0f) : new StyleFloat(StyleKeyword.Null); }

        public event Action Opened;
        public event Action Closed;

        public ModalHost(VisualElement root, HubContext ctx)
        {
            this.ctx = ctx;
            ctx.Host = this;

            layer = UiKit.Div("modal-layer");
            dim = UiKit.Div("modal-dim");
            dim.RegisterCallback<PointerDownEvent>(e =>
            {
                if (current == null || current.ClosesOutside)
                    Close();
                e.StopPropagation();
            });
            layer.Add(dim);

            card = UiKit.Div("window");
            header = UiKit.Div("window-header");
            header.pickingMode = PickingMode.Ignore;
            title = UiKit.Text("", "window-title");
            header.Add(title);
            header.Add(UiKit.Div("spacer"));
            header.Add(UiKit.Btn("X", Close, "btn-close"));
            // the painted line under the title, in parts so it never stretches (styled in HubScreen.uss)
            var rule = UiKit.Div("window-rule");
            rule.pickingMode = PickingMode.Ignore;
            var gem = UiKit.Div("window-rule-gem");
            gem.pickingMode = PickingMode.Ignore;
            rule.Add(gem);
            header.Add(rule);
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

            body = new VisualElement { name = "window-body" };
            body.AddToClassList("window-body");
            content = UiKit.Div("window-content");
            content.style.transformOrigin = new TransformOrigin(0f, 0f);
            body.Add(content);
            body.RegisterCallback<GeometryChangedEvent>(e =>
            {
                // more room than before (the insets changed): the page may grow back
                if (fit < 1f && !card.ClassListContains("compact") && e.newRect.height > e.oldRect.height + 2f)
                    SetFit(1f);
                Fit();
            });
            content.RegisterCallback<GeometryChangedEvent>(e => Fit());
            // the width of the card never depends on what is in it, so this cannot swing
            card.RegisterCallback<GeometryChangedEvent>(e => card.EnableInClassList("slim", e.newRect.width < SlimBelow));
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
            // turning the phone around moves the notch to the other side without changing the size of the screen
            layer.schedule.Execute(ApplyInsets).Every(500);

            ctx.State.Changed += OnStateChanged;
        }

        const float EdgeX = 12f, EdgeY = 10f;
        // narrower windows (16:9, tablets, a wide notch) get the tighter rows of ".window.slim"
        const float SlimBelow = 1700f;

        // The window fills the screen except for the notch and the round corners; the dimmed background covers those too.
        void ApplyInsets()
        {
            float width = layer.parent != null ? layer.parent.resolvedStyle.width : 0f;
            if (!(width > 0f) || Screen.width <= 0)
                return;

            float k = width / Screen.width;
            ScreenInsets i = ScreenInsets.Current();
            layer.style.paddingLeft = Mathf.Max(EdgeX, i.Left * k);
            layer.style.paddingRight = Mathf.Max(EdgeX, i.Right * k);
            layer.style.paddingTop = Mathf.Max(EdgeY, i.Top * k);
            layer.style.paddingBottom = Mathf.Max(EdgeY, i.Bottom * k);
        }

        public void Dispose()
        {
            ctx.State.Changed -= OnStateChanged;
            open.Remove(this);
            current?.OnClose();
            current = null;
        }

        // Some window of some screen is open.
        public static bool AnyOpen => open.Count > 0;
        static readonly System.Collections.Generic.HashSet<ModalHost> open = new System.Collections.Generic.HashSet<ModalHost>();

        // Fast enter play mode keeps statics.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() => open.Clear();

        public void Open(HubWindow window)
        {
            if (current != null)
                current.OnClose();

            current = window;
            open.Add(this);
            popupHost = null;
            ShowPopup(null);
            SetHint(null);
            window.Attach(ctx);

            title.text = window.Title;
            card.EnableInClassList("wide", window.Wide);
            card.EnableInClassList("full", window.FullScreen);
            card.EnableInClassList("compact", window is StoryWindow);
            // the grids take the whole width of the phone, so the cells can be as big as possible
            card.EnableInClassList("inventory", window is InventoryWindow);
            // full screen: the header is only the close button, floating in the corner above the content
            if (window.FullScreen)
                header.BringToFront();
            else
                header.SendToBack();
            ShowSpeech(window);

            ApplyInsets();
            window.OnOpen();
            SetFit(1f);
            // a window that opens starts at the top of its lists: only its own rebuilds keep their places
            content.Clear();
            // cards pop in when a window opens, not every time it is rebuilt
            UiKit.Animate = true;
            RebuildNow();
            UiKit.Animate = false;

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
            open.Remove(this);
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

        // Rebuilds the page, keeping the places of the swiped rows and the kept lists (DragScroll.Keep).
        public void Rebuild()
        {
            if (current == null)
                return;

            UiKit.Animate = false;
            RebuildNow();
        }

        void RebuildNow()
        {
            var rows = new System.Collections.Generic.Dictionary<string, Vector2>();
            content.Query<ScrollView>().Where(Kept).ForEach(row => rows[row.name] = row.scrollOffset);
            content.Clear();
            current.Build(content);
            // rows find their height a frame later
            content.schedule.Execute(Fit).StartingIn(60);
            content.Query<ScrollView>().Where(Kept).ForEach(row =>
            {
                if (!rows.TryGetValue(row.name, out Vector2 offset))
                    return;

                // as soon as the row has its size, and before it is drawn
                void Restore(GeometryChangedEvent e)
                {
                    row.scrollOffset = offset;
                    row.contentContainer.UnregisterCallback<GeometryChangedEvent>(Restore);
                }

                row.contentContainer.RegisterCallback<GeometryChangedEvent>(Restore);
            });
        }

        // a swiped row or a list that keeps its place across rebuilds, found again by its name
        static bool Kept(ScrollView view) =>
            !string.IsNullOrEmpty(view.name) && (view.ClassListContains("carousel") || view.ClassListContains(DragScroll.KeepClass));

        // Shrinks a page that is taller than the window, so nothing ever hides below the edge.
        void Fit()
        {
            float room = body.layout.height;
            float needed = content.layout.height;
            // a row of cards can stick out of the page it sits in: the lowest edge counts
            foreach (VisualElement child in content.Children())
                if (child.resolvedStyle.position == Position.Relative)
                    needed = Mathf.Max(needed, child.layout.yMax);
            if (room <= 0f || needed <= 0f || float.IsNaN(room) || float.IsNaN(needed))
                return;

            // a page that takes the height it gets (PageFit) needs no shrinking, also when a line of guidance comes or goes
            VisualElement fitting = content.Q(className: PageFit.Class);
            if (fitting != null)
            {
                float least = fitting.layout.y + PageFit.Least;
                float full = float.IsNaN(least) ? 1f : Mathf.Min(1f, room / least);
                if (Mathf.Abs(full - fit) > 0.005f)
                    SetFit(full);
                return;
            }

            // only ever smaller while a window is open, so it cannot swing back and forth
            float wanted = Mathf.Min(1f, room / needed);
            if (wanted < fit - 0.005f)
                SetFit(wanted);
        }

        void SetFit(float value)
        {
            fit = value;
            content.style.scale = new Scale(new Vector3(value, value, 1f));
            content.style.width = Length.Percent(100f / value);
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
