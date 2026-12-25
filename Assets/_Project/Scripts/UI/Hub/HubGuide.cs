using Dustline.BaseBuilding;
using Dustline.BaseBuilding.View;
using Dustline.Fx;
using Dustline.Hub;
using Dustline.Loot;
using Dustline.Quests;
using Dustline.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The guided camp: Mara's story, how to spend a skill point, and then building the camp up one step at a time,
    // with arrows to where to go and what to tap. The rules are in CampScript. After the first real raid a short
    // introduction to the quests (rules in QuestIntro). Ticked by HubScreen.
    public class HubGuide
    {
        const string ArrivalText =
            "You made it. Sit down, breathe. That tent is yours, and it is all there is left: raiders took the rest. " +
            "We build this camp again, piece by piece. Start with a Storage, I still have the wood for it.";

        readonly GameState state;
        readonly ModalHost modal;
        readonly VisualElement root;
        readonly PlaceableCatalog catalog;
        readonly GuideBanner banner;
        readonly GuidePointer pointer, edge;
        GuideMarkers markers;

        // the window of the current step was open
        bool visited;
        int craftedBefore;
        CampStep? shown;

        // ----- the introduction to the quests -----
        string QuestsText =>
            $"The traders and I have work for you, {state.Profile.Name}. Take a quest before you head out, and the same raid pays you extra coins and experience.";
        // the camp has to be quiet this long before Mara starts to talk about quests
        const float CalmSeconds = 1.5f;
        const float GoodbyeSeconds = 8f;
        // the quests button and the goal line stand where the banner is during the camp steps, so this banner sits below
        // them; when the arrow points up at the button, below the arrow
        const float QuestBannerTop = 344f, BelowArrowTop = 472f;
        float busyAt = Time.unscaledTime;
        float nextQuestLook;
        bool questTaken;
        QuestDef firstQuest;
        // the last words, in the window the quest was taken in; in the camp if that was closed right away
        string goodbye;
        float goodbyeUntil;
        HubWindow goodbyeWindow;
        VisualElement scrolledTo, safeArea;

        // What a tap on the banner does: open the Shop, use the place in front of the player (set by HubScreen).
        public System.Action OpenShop { get; set; }
        public System.Action Interact { get; set; }

        public HubGuide(GameState state, ModalHost modal, VisualElement root)
        {
            this.state = state;
            this.modal = modal;
            this.root = root;
            catalog = Resources.Load<PlaceableCatalog>("PlaceableCatalog");

            banner = new GuideBanner { Solid = true };
            banner.AddToClassList("hub");
            // above the camp HUD (its stick zone reaches up to here, a tap on the banner must not walk the player), below
            // the windows and their dimmed background
            VisualElement hud = root.Q(className: "safe-area");
            if (hud != null && hud.parent == root)
                root.Insert(root.IndexOf(hud) + 1, banner);
            else
            {
                root.Add(banner);
                banner.SendToBack();
            }

            pointer = new GuidePointer();
            edge = new GuidePointer();
            root.Add(pointer);
            root.Add(edge);
        }

        bool Built(string id) => state.Layout.OwnedCount(id) > 0 || state.Layout.PlacedCount(id) > 0;

        string NameOf(string id) => catalog != null && catalog.TryGetDefinition(id, out PlaceableDefinition d) ? d.DisplayName : id;

        public void Tick(HubController hub, BasePlacementController placement, VisualElement shopButton, BuildHud build,
            VisualElement interactButton)
        {
            pointer.Hide();
            edge.Hide();
            markers?.Hide();
            banner.Hide();
            // it hangs above the HUD, not in it: clear of the notch like the HUD
            safeArea ??= root.Q(className: "safe-area");
            if (safeArea != null && safeArea.resolvedStyle.left > 0f)
                banner.style.left = safeArea.resolvedStyle.left;
            if (modal.IsOpen || hub.Mode != HubMode.Explore)
                busyAt = Time.unscaledTime;

            if (!state.ArrivalSeen)
            {
                if (!modal.IsOpen)
                    modal.Open(new StoryWindow("Your new home", "Mara (Camp Elder)", ArrivalText, "I'll stay",
                        state.MarkArrivalSeen));
                return;
            }

            bool walking = hub.Mode == HubMode.Explore && !modal.IsOpen;
            if (goodbye == null && Profile.NameIntro.Due(state.NameAsked, state.CampTold == 0 && !state.SkillTipSeen, walking,
                    Time.unscaledTime - busyAt >= CalmSeconds))
            {
                modal.Open(new NameWindow());
                return;
            }

            if (modal.Current is ProfileWindow)
            {
                VisualElement plus = root.Q(className: "skill-plus");
                bool spend = plus != null && state.FreeSkillPoints > 0;
                if (spend)
                {
                    modal.SetHint("Pick a skill and tap +");
                    pointer.PointAt(plus);
                }
                else if (!TickQuestIntro(hub))
                    modal.SetHint(null);
                return;
            }

            if (state.FreeSkillPoints > 0 && !state.SkillTipSeen && !modal.IsOpen && hub.Mode == HubMode.Explore)
            {
                state.MarkSkillTipSeen();
                modal.Open(new ProfileWindow(skillsFirst: true));
                return;
            }

            var step = (CampStep)Mathf.Clamp(state.CampStep, 0, (int)CampStep.Done);
            if (shown != step)
                Enter(step);

            CampStep next = CampScript.Advance(step, Built, Did(step));
            if (next != step)
            {
                step = next;
                state.SetCampStep((int)step);
                Enter(step);
            }

            // Mara explains every new step once, in the camp and not on top of another window
            if (state.CampTold <= (int)step && !modal.IsOpen && hub.Mode == HubMode.Explore)
            {
                state.SetCampTold((int)step + 1);
                Tell(step);
                return;
            }

            if (step != CampStep.Done)
                Show(step, hub, placement, shopButton, build, interactButton);
            else if (!TickQuestIntro(hub))
                TickRenown(hub);
        }

        // ----- Renown -----

        const float RenownSeconds = 15f;
        float renownUntil;

        // Once, when the page has opened: one line for a while, then only the red dot is left (CampWindow explains the rest).
        void TickRenown(HubController hub)
        {
            Profile.RenownIntroStep step = state.RenownIntro;
            if (step != Profile.RenownIntroStep.Hint || goodbye != null || QuestIntro.Read(state.QuestIntro) != QuestIntroStep.Over)
                return;
            bool calm = hub.Mode == HubMode.Explore && !modal.IsOpen && Time.unscaledTime - busyAt >= CalmSeconds;
            if (!calm || !Profile.RenownIntro.Mention(step, state.Profile.Level, state.Renown))
                return;

            void Told() => state.SetRenownIntro(Profile.RenownIntroStep.Read);
            if (renownUntil <= 0f)
                renownUntil = Time.unscaledTime + RenownSeconds;
            if (Time.unscaledTime >= renownUntil)
            {
                Told();
                return;
            }
            banner.style.top = QuestBannerTop;
            banner.Show("Coins to spare? The camp remembers who helps", "RENOWN", () =>
            {
                Told();
                modal.Open(new CampWindow(CampWindow.Page.Renown));
            }, Told);
        }

        void Enter(CampStep step)
        {
            shown = step;
            visited = false;
            craftedBefore = state.CraftedCount;
        }

        // Whether the player just did what the current step asks for (build steps are read from the layout).
        bool Did(CampStep step)
        {
            switch (step)
            {
                case CampStep.OpenStorage: return Visited(modal.Current is StorageWindow);
                case CampStep.OpenLocker: return Visited(modal.Current is EquipmentWindow);
                case CampStep.Trade: return Visited(modal.Current is TraderWindow);
                case CampStep.Craft: return state.CraftedCount > craftedBefore && !modal.IsOpen;
                case CampStep.Raid: return modal.Current is RaidWindow;
                default: return false;
            }
        }

        // Done once the window has been opened and closed again.
        bool Visited(bool open)
        {
            visited |= open;
            return visited && !modal.IsOpen;
        }

        // ----- Dialogs -----

        void Tell(CampStep step)
        {
            string speaker = "Mara (Camp Elder)";
            string title, text;
            switch (step)
            {
                case CampStep.OpenStorage:
                    title = "Four walls and a lock";
                    text = $"Look at that, {state.Profile.Name}. Walk over and open it: everything you bring back from a raid is kept in there.";
                    break;
                case CampStep.WeaponForge:
                    title = "Bullets are life";
                    text = "Next we need a Weapon Forge. Without it you will run dry out there. Build it from the Shop, " +
                           "I scraped some coins together for you.";
                    break;
                case CampStep.Craft:
                    title = "Fire up the forge";
                    text = "The forge is hot. Walk over and craft a box of pistol ammo. If you are short on metal or scrap, " +
                           "I put some in your storage.";
                    break;
                case CampStep.ArmorForge:
                    title = "Stay in one piece";
                    text = "Bullets fly both ways. Build an Armor Forge, so a vest can stop them instead of your ribs.";
                    break;
                case CampStep.Locker:
                    title = "Your own corner";
                    text = "Gear lying in the sand gets stolen. Build a Locker for it.";
                    break;
                case CampStep.OpenLocker:
                    title = "Dress for the dust";
                    text = "Open the Locker and check what you are wearing. What you wear goes with you on the raid, " +
                           "and if you die out there, a piece of it may not come back.";
                    break;
                case CampStep.TraderPost:
                    title = "Word travels";
                    text = "A trader I know is looking for a safe spot. Build a Trader Post and they will come.";
                    break;
                case CampStep.Trade:
                    speaker = "Quartermaster";
                    title = "A new neighbour";
                    text = $"Nice spot, {state.Profile.Name}. You need supplies, I have them. Help me grow this post and I will stock better things.";
                    break;
                case CampStep.Raid:
                    title = "Back into the dust";
                    text = $"You are set, {state.Profile.Name}. The signpost at the far end is your way out. Walk there, loot what you can, " +
                           "and leave through the green smoke to keep it.";
                    break;
                case CampStep.Done:
                    title = "A real camp";
                    text = $"That is a camp again, {state.Profile.Name}. Build more, craft better and do not die out there. " +
                           "And if you fancy a new outfit, there is a Tailor Tent in the Shop, under Build.";
                    break;
                default:
                    return;
            }

            Supply(step);
            modal.Open(new StoryWindow(title, speaker, text, "Got it"));
        }

        // Nobody gets stuck: Mara tops up what the step needs.
        void Supply(CampStep step)
        {
            string building = CampScript.BuildingFor(step);
            if (building != null && !Built(building) && catalog != null && catalog.TryGetDefinition(building, out PlaceableDefinition definition))
                TopUpCoins(definition.CoinCost);

            if (step != CampStep.Craft)
                return;

            var items = Resources.Load<ItemCatalog>("ItemCatalog");
            TopUp(items, "metal", 1);
            TopUp(items, "scrap", 2);
            TopUpCoins(10);
        }

        void TopUpCoins(int wanted)
        {
            if (state.Wallet.Coins < wanted)
                state.Wallet.Add(Economy.Currency.Coins, wanted - state.Wallet.Coins);
        }

        void TopUp(ItemCatalog items, string id, int wanted)
        {
            if (items != null && items.TryGet(id, out ItemDefinition item) && state.CountOwned(item) < wanted)
                state.StoreItem(item, wanted - state.CountOwned(item));
        }

        // ----- The introduction to the quests -----

        // True if it has put a line of guidance into the open window.
        bool TickQuestIntro(HubController hub)
        {
            if (goodbye != null)
                return SayGoodbye(hub);
            QuestIntroStep step = QuestIntro.Read(state.QuestIntro);
            if (step == QuestIntroStep.Over || state.CampStep < (int)CampStep.Done)
                return false;

            // looking through all quests every frame would be a waste
            if (Time.unscaledTime >= nextQuestLook)
            {
                nextQuestLook = Time.unscaledTime + 0.25f;
                QuestBook book = QuestRuntime.Current;
                questTaken = QuestIntro.AnyTaken(book);
                firstQuest = QuestIntro.Suggest(book);
            }

            QuestIntroStep next = QuestIntro.Advance(step, questTaken);
            if (next != step)
            {
                state.SetQuestIntro((int)next);
                // the last words only for those who were led here, not for a save that already has quests
                if (step != QuestIntroStep.Take)
                    return false;
                goodbye = QuestRuntime.Current?.TrackedOrRunning().Count > 0
                    ? "Taken! In the raid it shows under your health bar. Once done, turn it in here or at the trader"
                    : "Taken! Once you have what it asks for, turn it in here or at the trader";
                goodbyeUntil = Time.unscaledTime + GoodbyeSeconds;
                goodbyeWindow = modal.Current;
                return SayGoodbye(hub);
            }

            VisualElement card = firstQuest != null ? root.Q("quest-" + firstQuest.id) : null;
            bool camp = hub.Mode == HubMode.Explore && !modal.IsOpen;
            var view = new QuestIntroView
            {
                Camp = camp,
                Calm = camp && Time.unscaledTime - busyAt >= CalmSeconds,
                CharacterScreen = modal.Current is ProfileWindow,
                QuestsPage = Selected(root.Q("page-quests")),
                OpenQuests = Selected(root.Q("quests-open")),
                Picked = Selected(card)
            };
            switch (QuestIntro.Cue(step, state.FirstRaidDone, firstQuest != null, view))
            {
                case QuestIntroCue.Tell:
                    state.SetQuestIntro((int)QuestIntroStep.Take);
                    modal.Open(new StoryWindow("Work for you", "Mara (Camp Elder)", QuestsText, "Got it"));
                    return false;
                case QuestIntroCue.CharacterButton:
                    banner.style.top = BelowArrowTop;
                    banner.Show("Tap here to see your quests", "QUESTS",
                        () => modal.Open(ProfileWindow.Journal(firstQuest.id)),
                        () => state.SetQuestIntro((int)QuestIntroStep.Over));
                    pointer.PointAt(root.Q("quests"));
                    return false;
                case QuestIntroCue.QuestsPage:
                    modal.SetHint("Open the Quests page");
                    pointer.PointAt(root.Q("page-quests"));
                    return true;
                case QuestIntroCue.OpenQuests:
                    modal.SetHint("Tap Open quests");
                    pointer.PointAt(root.Q("quests-open"));
                    return true;
                case QuestIntroCue.QuestCard:
                    modal.SetHint($"Pick a quest. \"{firstQuest.name}\" is a good start");
                    if (scrolledTo != card)
                    {
                        // it may lie below the visible part of the list
                        scrolledTo = card;
                        card.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(card);
                    }
                    pointer.PointAt(card);
                    return true;
                case QuestIntroCue.Accept:
                    modal.SetHint("Tap Accept to take the quest");
                    pointer.PointAt(root.Q("quest-accept"));
                    return true;
                default:
                    return false;
            }
        }

        static bool Selected(VisualElement element) => element != null && element.ClassListContains("selected");

        // The last line stays while the window is open the quest was taken in, in the camp only for a moment.
        bool SayGoodbye(HubController hub)
        {
            if (goodbyeWindow != null && modal.Current == goodbyeWindow)
            {
                modal.SetHint(goodbye);
                return true;
            }

            if (Time.unscaledTime >= goodbyeUntil)
                goodbye = null;
            else if (!modal.IsOpen && hub.Mode == HubMode.Explore)
            {
                banner.style.top = QuestBannerTop;
                banner.Show(goodbye, "QUESTS", null, () => goodbye = null);
            }
            return false;
        }

        // ----- Arrows and instructions -----

        void Show(CampStep step, HubController hub, BasePlacementController placement, VisualElement shopButton, BuildHud build,
            VisualElement interactButton)
        {
            string building = CampScript.BuildingFor(step);
            HubPlace place = CampScript.PlaceFor(step);
            HubInteractable target = place == HubPlace.None ? null : Find(place);
            // a building that was put away again has to come back first
            if (building == null && target == null)
                building = BuildingOf(place);

            if (modal.IsOpen)
            {
                InWindow(step, building);
                return;
            }

            string message;
            System.Action tap = null;
            if (hub.Mode == HubMode.Build)
            {
                if (placement.Pending != null)
                {
                    message = placement.CanConfirm ? "Drag it where you like, then tap OK" : "It does not fit here, drag it to a free spot";
                    if (placement.CanConfirm)
                        pointer.PointAt(build.ConfirmButton);
                }
                else
                {
                    // back to the camp: Mara has something to say, or there is somewhere to walk to
                    message = "Tap Done to go back to your camp";
                    pointer.PointAt(build.DoneButton);
                    tap = () => hub.SetMode(HubMode.Explore);
                }
            }
            else if (building != null)
            {
                message = $"Open the Shop and build the {NameOf(building)}";
                pointer.PointAt(shopButton);
                tap = OpenShop;
            }
            else
            {
                if (target == null)
                    return;

                if (hub.Nearest == target)
                {
                    message = $"Tap \"{HubPlaceInfo.Action(place)}\"";
                    pointer.PointAt(interactButton);
                    tap = Interact;
                }
                else
                {
                    message = $"Walk to {HubPlaceInfo.Named(place)}";
                    Guide(hub, target.Point);
                }
            }

            // walking somewhere has no window to open: the banner then only keeps the tap away from the stick
            banner.Show(message, $"CAMP {(int)step + 1} / {(int)CampStep.Done}", tap);
        }

        static string BuildingOf(HubPlace place)
        {
            switch (place)
            {
                case HubPlace.Storage: return "storage";
                case HubPlace.WeaponForge: return "weapon_forge";
                case HubPlace.Container: return "container";
                case HubPlace.Quartermaster: return "trader_post";
                default: return null;
            }
        }

        void InWindow(CampStep step, string building)
        {
            if (modal.Current is ShopWindow)
            {
                if (building == null)
                    return;

                VisualElement button = root.Q("shop-" + building);
                bool trader = Trading.Dealers.IsDealer(building);
                string category = trader ? "Trading" : "Build";
                // not on the page yet: first the tile of its category, there the Buildings tab, in another category the way back
                modal.SetHint(button != null ? $"Tap Build on the {NameOf(building)}" : $"Open {category} and pick the {NameOf(building)}");
                pointer.PointAt(button ?? root.Q("cat-" + category) ?? (trader ? null : root.Q("shop-tab-Buildings")) ?? root.Q("shop-back"));
            }
            else if (step == CampStep.OpenStorage && modal.Current is StorageWindow)
                modal.SetHint("Your loot is safe in here. Close with X when you are done");
            else if (step == CampStep.OpenLocker && modal.Current is EquipmentWindow)
                modal.SetHint("Tap a slot to change your gear. Close with X when you are done");
            else if (step == CampStep.Trade && modal.Current is TraderWindow)
                modal.SetHint("New goods come when the post grows. Close with X when you are done");
            else if (step == CampStep.Craft && modal.Current is ForgeWindow)
            {
                bool crafted = state.CraftedCount > craftedBefore;
                VisualElement collect = root.Q("collect-ammo_pistol");
                bool working = false;
                foreach (Crafting.CraftJob job in state.CraftJobs)
                    working |= job.Item.Id == "ammo_pistol";

                if (crafted)
                {
                    modal.SetHint("Well done! Close the window with X");
                    pointer.PointAt(root.Q(className: "btn-close"));
                }
                else if (collect != null)
                {
                    modal.SetHint("Done! Tap Collect");
                    pointer.PointAt(collect);
                }
                else if (working)
                {
                    modal.SetHint("Good things take a moment. Wait for the bar to fill");
                    pointer.Hide();
                }
                else
                {
                    modal.SetHint("Tap Craft on the pistol ammo");
                    pointer.PointAt(root.Q("craft-ammo_pistol"));
                }
            }
        }

        static HubInteractable Find(HubPlace place)
        {
            foreach (HubInteractable interactable in HubInteractable.All)
                if (interactable.Place == place)
                    return interactable;
            return null;
        }

        // Arrow and ring on the spot, a trail from the player, and an arrow at the screen edge while it is out of view.
        void Guide(HubController hub, Vector3 target)
        {
            if (markers == null)
                markers = GuideMarkers.Create();
            markers.Show(target, 2.6f, 1f, hub.Player.transform.position);

            Camera camera = Camera.main;
            IPanel panel = root.panel;
            if (camera == null || panel == null)
                return;

            Vector3 point = camera.WorldToScreenPoint(target + Vector3.up);
            Vector2 local = root.WorldToLocal(RuntimePanelUtils.ScreenToPanel(panel, new Vector2(point.x, Screen.height - point.y)));
            edge.PointOffScreen(local, 130f, 260f);
        }
    }
}
