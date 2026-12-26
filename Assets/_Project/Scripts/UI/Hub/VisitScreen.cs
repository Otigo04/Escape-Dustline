using Dustline.BaseBuilding.View;
using Dustline.Hub;
using Dustline.Online;
using Dustline.Profile;
using Dustline.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // What the player sees in the camp of a friend (VisitSession): whose camp it is, the stick and the way back. HubScreen
    // puts it in its own place, so there is no shop, no trader, no building and no raid here.
    public sealed class VisitScreen : MonoBehaviour
    {
        HubController hub;
        BaseCameraController view;
        VirtualJoystick joystick;
        VisualElement root;

        public void Begin(UIDocument document, HubController hub, BaseCameraController view)
        {
            this.hub = hub;
            this.view = view;
            root = document.rootVisualElement;
            root.Clear();
            root.AddToClassList("screen");
            root.pickingMode = PickingMode.Ignore;
            var style = Resources.Load<StyleSheet>("UI/Camp");
            if (style != null && !root.styleSheets.Contains(style))
                root.styleSheets.Add(style);

            VisualElement safe = UiKit.Div("safe-area"), hud = UiKit.Div("hud");
            safe.pickingMode = hud.pickingMode = PickingMode.Ignore;
            root.Add(safe);
            safe.Add(hud);
            joystick = new VirtualJoystick();
            hud.Add(joystick);

            BaseOut host = VisitSession.Host;
            var left = UiKit.Div("top-left");
            left.pickingMode = PickingMode.Ignore;
            var card = UiKit.Div("profile-card");
            card.name = "visit-card";
            var badge = UiKit.Div("level-badge");
            Sprite art = UiKit.UiIcon("ui_level");
            if (art != null)
            {
                badge.style.backgroundImage = new StyleBackground(art);
                badge.AddToClassList("has-art");
            }
            badge.Add(UiKit.Text(host.level.ToString(), "level-number"));
            card.Add(badge);
            var text = UiKit.Div("profile-text");
            var line = UiKit.Div("profile-name-line");
            line.Add(UiKit.Text("Camp of " + (host.name.Length > 0 ? host.name : host.code), "profile-name"));
            line.Add(UiKit.Text(OnlineText.Ago(host.updatedAt, OnlineService.Current != null ? OnlineService.Current.Now : host.updatedAt), "profile-code"));
            text.Add(line);
            card.Add(text);
            left.Add(card);
            hud.Add(left);

            back = UiKit.Btn(Home, Leave, "btn-primary", "visit-back");
            back.name = "visit-back";
            // names are written by others
            back.enableRichText = false;
            back.schedule.Execute(TellInvitation).Every(1000);
            hud.Add(back);

            HudFit.Keep(safe, root);
            view.IsOverUi = OverUi;
            view.Pinch.Blocked = at => VirtualJoystick.BlocksPinch(root.panel,
                RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(at.x, Screen.height - at.y)));
        }

        Button back;
        const string Home = "Back to my camp";

        // The pop-up with the invitation waits at home.
        void TellInvitation()
        {
            CoopLobby coop = OnlineService.Current?.Coop;
            string words = coop != null && coop.Invites.Count > 0 ? "Home: " + OnlineText.Name(coop.Invites[0].host) + " wants to raid" : Home;
            if (back.text != words)
                back.text = words;
        }

        void Leave()
        {
            back.SetEnabled(false);
            VisitSession.Leave();
        }

        bool OverUi(Vector2 at) =>
            root.panel != null && root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(at.x, Screen.height - at.y))) != null;

        void Update()
        {
            if (hub == null || hub.Player == null || joystick == null)
                return;
            GameSettings s = GameSession.Current.Settings;
            joystick.Configure(s.floatingSticks, s.stickSize, s.stickOpacity);
            // two fingers zoom, the stick lets go meanwhile
            if (view.Pinch.Active)
                joystick.Cancel();
            hub.Player.ExternalInput = joystick.Value;
        }

        // the scene is going: back to the own save
        void OnDestroy()
        {
            if (view != null)
                view.IsOverUi = null;
            VisitSession.Exit();
        }
    }
}
