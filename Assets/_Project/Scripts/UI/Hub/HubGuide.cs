using Dustline.BaseBuilding;
using Dustline.BaseBuilding.View;
using Dustline.Hub;
using Dustline.Save;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The first steps in the base: the story of the arrival, how to spend a skill point, and building the Storage.
    // Ticked by HubScreen.
    public class HubGuide
    {
        const string FirstBuilding = "storage";

        readonly GameState state;
        readonly ModalHost modal;
        readonly VisualElement root;
        readonly VisualElement banner;
        readonly Label text;
        readonly GuidePointer pointer;

        public HubGuide(GameState state, ModalHost modal, VisualElement root)
        {
            this.state = state;
            this.modal = modal;
            this.root = root;

            banner = UiKit.Div("guide-banner", "hub");
            banner.pickingMode = PickingMode.Ignore;
            text = UiKit.Text("", "guide-text");
            banner.Add(text);
            banner.style.display = DisplayStyle.None;
            root.Add(banner);
            pointer = new GuidePointer();
            root.Add(pointer);
        }

        bool StorageBuilt => state.Layout.OwnedCount(FirstBuilding) > 0 || state.Layout.PlacedCount(FirstBuilding) > 0;

        // an older save arrives with buildings already standing, so Mara says something else then
        string ArrivalText => CampHasBuildings
            ? "You made it. Sit down, breathe. The camp kept your buildings safe while you were gone. " +
              "Every building brings new faces, and the Shop has new things for you."
            : "You made it. Sit down, breathe. Not much to see, I know: raiders took everything but the gate and the fire. " +
              "Stay and help me build this camp again. Every building brings new faces.";

        bool CampHasBuildings => StorageBuilt || state.Layout.OwnedCount("container") > 0 ||
            state.Layout.OwnedCount("weapon_forge") > 0 || state.Layout.OwnedCount("armor_forge") > 0;

        public void Tick(HubMode mode, BasePlacementController placement, VisualElement shopButton, VisualElement confirmButton)
        {
            pointer.Hide();
            banner.style.display = DisplayStyle.None;

            if (!state.ArrivalSeen)
            {
                if (!modal.IsOpen)
                    modal.Open(new StoryWindow("Your new home", "Mara (Camp Elder)", ArrivalText, "I'll stay",
                        state.MarkArrivalSeen));
                return;
            }

            if (modal.Current is ProfileWindow)
            {
                VisualElement plus = root.Q(className: "skill-plus");
                if (plus != null)
                    Say("Pick a skill and tap +", plus);
                return;
            }

            if (state.FreeSkillPoints > 0 && !state.SkillTipSeen && !modal.IsOpen && mode == HubMode.Explore)
            {
                state.MarkSkillTipSeen();
                modal.Open(new ProfileWindow(skillsFirst: true));
                return;
            }

            if (StorageBuilt)
                return;

            if (modal.Current is ShopWindow)
                Say("Build the Storage", root.Q("shop-" + FirstBuilding));
            else if (modal.IsOpen)
                return;
            else if (mode == HubMode.Build)
            {
                if (placement.Pending != null)
                    Say("Drag it where you like, then tap OK", confirmButton);
                else
                    Say("Open the Shop", null);
            }
            else
                Say("Open the Shop and build your first building: the Storage", shopButton);
        }

        void Say(string message, VisualElement target)
        {
            text.text = message;
            banner.style.display = DisplayStyle.Flex;
            banner.BringToFront();
            pointer.PointAt(target);
        }
    }
}
