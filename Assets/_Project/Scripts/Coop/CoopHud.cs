using System.Collections.Generic;
using System.Text;
using Dustline.Raid;
using Dustline.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.Coop
{
    // What a co-op raid shows on top of the raid HUD: who is still loading, where the friends are, who lies on the ground.
    public sealed class CoopHud : MonoBehaviour
    {
        // for the camp, after a raid that broke off
        public static string Farewell { get; set; }

        public static string TakeFarewell()
        {
            string words = Farewell;
            Farewell = null;
            return words;
        }

        // names keep off the edge of the screen
        const float Edge = 70f, HeadHeight = 2.3f, SaidSeconds = 5f;

        sealed class Tag
        {
            public VisualElement Box, Life;
            public Label Name;
        }

        CoopRaid raid;
        RaidInventoryScreen screen;
        VisualElement layer, wait, down, help, helpFill;
        Label waitNames, downTitle, downSub, helpName, said;
        readonly Dictionary<int, Tag> tags = new Dictionary<int, Tag>();
        float saidUntil;
        string pending;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Farewell = null;

        public static void Show(CoopRaid raid)
        {
            var hud = raid.gameObject.AddComponent<CoopHud>();
            hud.raid = raid;
            raid.Said += hud.Say;
        }

        void OnDestroy()
        {
            if (raid != null)
                raid.Said -= Say;
        }

        void Say(string words)
        {
            pending = words;
            saidUntil = Time.unscaledTime + SaidSeconds;
        }

        static VisualElement Box(VisualElement parent, string look)
        {
            VisualElement box = UiKit.Div(look);
            box.pickingMode = PickingMode.Ignore;
            parent.Add(box);
            return box;
        }

        static Label Words(VisualElement parent, string look)
        {
            Label label = UiKit.Text("", look);
            label.pickingMode = PickingMode.Ignore;
            // names are written by others
            label.enableRichText = false;
            parent.Add(label);
            return label;
        }

        void Build()
        {
            VisualElement root = screen.Safe.parent;
            layer = UiKit.Div("coop-layer");
            layer.name = "coop-layer";
            layer.pickingMode = PickingMode.Ignore;
            var style = Resources.Load<StyleSheet>("UI/Coop");
            if (style != null)
                layer.styleSheets.Add(style);
            root.Add(layer);

            wait = Box(layer, "coop-wait");
            Words(wait, "coop-title").text = "Waiting for your friends";
            waitNames = Words(wait, "coop-names");

            down = Box(layer, "coop-down");
            downTitle = Words(down, "coop-title");
            downSub = Words(down, "coop-sub");
            Button give = UiKit.Btn("Give up", () => raid.GiveUp(), "btn-small", "plain");
            give.name = "coop-give-up";
            down.Add(give);

            help = Box(layer, "coop-help");
            helpName = Words(help, "coop-help-name");
            VisualElement track = Box(help, "coop-track");
            helpFill = Box(track, "coop-fill");

            said = Words(layer, "coop-said");
        }

        static void Shown(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        void LateUpdate()
        {
            if (layer == null)
            {
                screen = FindAnyObjectByType<RaidInventoryScreen>();
                if (screen == null || screen.Safe == null)
                    return;
                Build();
            }

            bool running = RaidManager.Instance != null && RaidManager.Instance.State == RaidState.Running;
            Shown(wait, CoopRaid.Waiting && running);
            if (CoopRaid.Waiting)
                waitNames.text = Seats();
            Shown(down, raid.IsDown && running);
            if (raid.IsDown)
            {
                downTitle.text = $"You are down   {Mathf.CeilToInt(raid.DownLeft)}";
                string helper = raid.Helper()?.Name;
                downSub.text = helper == null ? "A friend can help you up. They stand still next to you" : $"{helper} is with you. Hold on";
            }
            Shown(help, raid.Helping != null && running);
            if (raid.Helping != null)
            {
                helpName.text = "Helping " + raid.Helping.Name;
                helpFill.style.width = Length.Percent(Mathf.Clamp01(raid.HelpProgress) * 100f);
            }
            bool speaks = !string.IsNullOrEmpty(pending) && Time.unscaledTime < saidUntil;
            Shown(said, speaks);
            if (speaks && said.text != pending)
            {
                said.text = pending;
                layer.BringToFront();
            }
            Tags(running && !screen.WindowOpen);
        }

        static string Seats()
        {
            CoopRoster seats = CoopSession.Roster;
            if (seats == null)
                return "";
            var words = new StringBuilder();
            foreach (CoopSeat seat in seats.players)
                words.Append(words.Length > 0 ? "\n" : "").Append(seat.Shown);
            return words.ToString();
        }

        void Tags(bool show)
        {
            foreach (int gone in new List<int>(tags.Keys))
                if (!raid.Friends.ContainsKey(gone))
                {
                    tags[gone].Box.RemoveFromHierarchy();
                    tags.Remove(gone);
                }
            Camera cam = Camera.main;
            foreach (CoopFriend friend in raid.Friends.Values)
            {
                if (friend == null)
                    continue;
                if (!tags.TryGetValue(friend.Slot, out Tag tag))
                {
                    tag = new Tag { Box = Box(layer, "coop-tag") };
                    tag.Name = Words(tag.Box, "coop-tag-name");
                    tag.Life = Box(Box(tag.Box, "coop-tag-track"), "coop-tag-life");
                    tags[friend.Slot] = tag;
                }
                bool on = show && cam != null && friend.Path.Known && layer.panel != null;
                Shown(tag.Box, on);
                if (!on)
                    continue;

                Vector3 head = friend.transform.position + Vector3.up * HeadHeight * 0.55f;
                Vector2 at = RuntimePanelUtils.CameraTransformWorldToPanel(layer.panel, head, cam);
                float wide = layer.resolvedStyle.width, high = layer.resolvedStyle.height;
                var kept = new Vector2(Mathf.Clamp(at.x, Edge * 2f, wide - Edge * 2f), Mathf.Clamp(at.y, Edge, high - Edge));
                bool away = (kept - at).sqrMagnitude > 1f;
                tag.Box.style.left = kept.x;
                tag.Box.style.top = kept.y;
                tag.Box.EnableInClassList("down", friend.Down);
                string words = friend.Down ? friend.Name + "  DOWN" : friend.Name;
                if (away)
                    words += $"  {Mathf.RoundToInt(Vector3.Distance(friend.transform.position, RaidManager.Instance.Player.transform.position))} m";
                if (tag.Name.text != words)
                    tag.Name.text = words;
                tag.Life.style.width = Length.Percent(friend.Body.Fraction * 100f);
            }
        }
    }
}
