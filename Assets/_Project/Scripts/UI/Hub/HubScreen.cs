using Dustline.Combat;
using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.BaseBuilding.View;
using Dustline.Crafting;
using Dustline.Hub;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Save;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The whole UI of the hub (UI Toolkit, style in HubScreen.uss, built in code).
    // Walking: profile and currencies on top, stick bottom left, interact button and menu bar bottom right.
    // Building: edit and placing bars. Windows (storage, trader, forge ...) open on top of both.
    // Texts are English (in-game labels).
    [RequireComponent(typeof(UIDocument))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class HubScreen : MonoBehaviour
    {
        const float ToastSeconds = 2.6f;

        // The screen that is on right now, so other code can ask whether a pointer is over UI.
        static HubScreen active;

        [SerializeField] BaseCameraController cameraController;
        [SerializeField] BasePlacementController placement;
        [SerializeField] HubController hub;

        UIDocument document;
        GameState state;
        HubContext ctx;
        ModalHost modal;
        // the bug report lies in a layer of its own, above everything
        ModalHost report;
        BuildHud buildHud;
        HubGuide guide;
        CrateShow crateShow;
        Button shopButton;
        ItemCatalog items;
        RecipeCatalog recipes;
        PlaceableCatalog placeables;

        VisualElement hud;
        VisualElement safeArea;
        VirtualJoystick joystick;
        HudButton rollButton;
        Button friendsButton, clanButton, chatButton, coopButton;
        VisualElement friendsDot, clanDot, chatDot, coopDot;
        AskCard askCard;
        float nextSocial;
        Button interactButton;
        Label interactTitle;
        Label interactAction;
        VisualElement interactIcon;
        HubPlace interactIconPlace = (HubPlace)(-1);
        VisualElement toasts;
        readonly Queue<(string giver, string text, bool plain)> unread = new Queue<(string, string, bool)>();
        VisualElement banner;
        Label bannerText;
        VisualElement dailyDot;
        Label dailyCount;
        VisualElement mailDot;
        Label mailCount;
        VisualElement campDot;
        VisualElement profileCard;
        // always the way to the quests, whatever the goal line beside it is about
        Button questsButton;
        VisualElement questsDot;
        Label questsCount;
        // something waits in the quest journal (Character screen): a new quest or one to turn in
        VisualElement profileDot;
        VisualElement characterDot;
        Button upgradeHere;
        Label upgradeHereText;
        float nextBuildingTick;

        Label levelNumber;
        Label playerName;
        Label playerCode;
        Label coinsValue;
        Label crystalsValue;
        readonly Dictionary<string, Label> materialLabels = new Dictionary<string, Label>();
        int shownCoins = -1;
        int shownCrystals = -1;
        int shownLevel = -1;

        static readonly string[] Materials = { "scrap", "cloth", "metal", "electronics" };

        void Awake()
        {
            document = GetComponent<UIDocument>();
            UiFactory.EnsureEventSystem();
        }

        void OnEnable()
        {
            // the camp of a friend has a screen of its own, without anything to buy, build or start
            if (Online.VisitSession.Active)
            {
                enabled = false;
                gameObject.AddComponent<VisitScreen>().Begin(document, hub, cameraController);
                return;
            }

            state = GameSession.Current;
            items = Resources.Load<ItemCatalog>("ItemCatalog");
            recipes = Resources.Load<RecipeCatalog>("RecipeCatalog");
            placeables = Resources.Load<PlaceableCatalog>("PlaceableCatalog");

            VisualElement root = document.rootVisualElement;
            root.Clear();
            root.AddToClassList("screen");
            var campStyle = Resources.Load<StyleSheet>("UI/Camp");
            if (campStyle != null && !root.styleSheets.Contains(campStyle))
                root.styleSheets.Add(campStyle);
            var passStyle = Resources.Load<StyleSheet>("UI/Pass");
            if (passStyle != null && !root.styleSheets.Contains(passStyle))
                root.styleSheets.Add(passStyle);
            root.pickingMode = PickingMode.Ignore;
            safeArea = UiKit.Div("safe-area");
            safeArea.pickingMode = PickingMode.Ignore;
            root.Add(safeArea);

            ctx = new HubContext
            {
                State = state,
                Items = items,
                Cosmetics = Resources.Load<CosmeticCatalog>("CosmeticCatalog"),
                Config = Resources.Load<HubConfig>("HubConfig"),
                Toast = ShowToast,
                ToastFrom = ShowToastFrom,
                CoinBurst = BurstCoins,
                OpenTraderQuests = OpenTraderQuests,
                OpenCrystals = () => OpenShop(ShopTab.Crystals)
            };

            BuildHud(safeArea);
            buildHud = new BuildHud(state, placement, () => OpenShop(ShopTab.Buildings), () => hub.SetMode(HubMode.Explore));
            buildHud.Message += ShowToast;
            buildHud.Root.style.display = DisplayStyle.None;
            safeArea.Add(buildHud.Root);

            toasts = UiKit.Div("toasts");
            toasts.pickingMode = PickingMode.Ignore;
            safeArea.Add(toasts);

            banner = UiKit.Div("big-banner");
            banner.pickingMode = PickingMode.Ignore;
            bannerText = UiKit.Text("", "big-banner-text");
            banner.Add(bannerText);
            safeArea.Add(banner);

            modal = new ModalHost(root, ctx);
            modal.Opened += OnModalChanged;
            modal.Closed += OnModalChanged;
            // messages and effects lie above the windows
            toasts.RemoveFromHierarchy();
            root.Add(toasts);
            effects = UiKit.Div("effects");
            effects.pickingMode = PickingMode.Ignore;
            root.Add(effects);
            guide = new HubGuide(state, modal, root) { OpenShop = () => OpenShop(null), Interact = Interact };
            report = new ModalHost(root, new HubContext { State = state, Items = items, Cosmetics = ctx.Cosmetics, Config = ctx.Config, Toast = ShowToast });
            report.Opened += OnModalChanged;
            report.Closed += OnModalChanged;
            ctx.ReportBug = () => ReportBug(modal);

            askCard = new AskCard(root, ShowToast) { OpenGroup = () => OpenWindow(new CoopWindow()) };
            // messages stay above the pop-up
            toasts.BringToFront();
            RefreshSocial();

            HudFit.Keep(safeArea, root);

            active = this;
            cameraController.IsOverUi = IsPointerOverUi;
            cameraController.Pinch.Blocked = at => VirtualJoystick.BlocksPinch(root.panel,
                RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(at.x, Screen.height - at.y)));

            state.Changed += Refresh;
            state.Profile.LevelUp += OnLevelUp;
            state.Buildings.Finished += OnBuildingFinished;
            placement.Message += ShowToast;
            placement.Placed += OnPlaced;
            hub.Arrived += OnArrived;
            hub.ModeChanged += OnModeChanged;
            hub.NearestChanged += OnNearestChanged;
            hub.Tapped += OnTapped;
            hub.IsOverUi = IsPointerOverUi;

            Refresh();
            OnModeChanged();
            OnNearestChanged();

            bool bad = state.AbandonedRaidNotice;
            if (bad)
            {
                state.AbandonedRaidNotice = false;
                ShowToast("Your last raid never ended. It counts as lost: the backpack is gone");
                if (state.AbandonedLoss != null && state.AbandonedLoss.Lost.Count > 0)
                    ShowToast($"Worn gear you lost with it: {state.AbandonedLoss.LostNames()}");
                if (state.AbandonedLoss?.Lent != null)
                    ShowToast($"The camp lends you a {state.AbandonedLoss.Lent.DisplayName}");
            }
            if (BugReporter.TakeCrashNotice())
                ShowToast("The game crashed last time. A report was saved, see Settings, Report a bug");
            foreach (string id in state.TakeNewTrophies())
                if (items != null && items.TryGet(id, out ItemDefinition trophy))
                    ShowToast($"{trophy.DisplayName} hangs on the trophy wall by the fire");
            if (OpenOnArrival.HasValue)
            {
                Progression.Goal goal = OpenOnArrival.Value;
                OpenOnArrival = null;
                OpenGoal(goal);
            }
            else if (state.NameAsked && state.CampStep >= (int)CampStep.Done && !bad)
                ShowToastFrom(Quests.QuestKinds.Mara, Profile.NameIntro.Greeting(state.Profile.Name, state.Stats.raids));
        }

        void OnDisable()
        {
            GoalOpenUntil = 0f;
            askCard?.Hide();
            if (state != null)
            {
                state.Changed -= Refresh;
                state.Profile.LevelUp -= OnLevelUp;
                state.Buildings.Finished -= OnBuildingFinished;
            }

            if (placement != null)
            {
                placement.Message -= ShowToast;
                placement.Placed -= OnPlaced;
            }

            if (hub != null)
            {
                hub.Arrived -= OnArrived;
                hub.ModeChanged -= OnModeChanged;
                hub.NearestChanged -= OnNearestChanged;
                hub.Tapped -= OnTapped;
                hub.IsOverUi = null;
            }

            buildHud?.Dispose();
            modal?.Dispose();
            report?.Dispose();
            if (active == this)
                active = null;
            if (cameraController != null)
                cameraController.IsOverUi = null;
        }

        VisualElement effects;
        VisualElement carry;
        string carryShown;

        void BurstCoins(int amount)
        {
            VisualElement root = document.rootVisualElement;
            Vector2 from = new Vector2(root.layout.width * 0.5f, root.layout.height * 0.5f);
            Pointer pointer = Pointer.current;
            if (pointer != null && root.panel != null)
            {
                Vector2 screen = pointer.position.ReadValue();
                from = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));
            }

            CoinFx.Play(effects, from, amount);
        }

        // What the character has on them right now: weapon, rounds, grenades and things to heal with.
        void RefreshCarried()
        {
            if (carry == null)
                return;

            WeaponDefinition weapon = state.Equipment.Weapon;
            int rounds = weapon != null ? state.Backpack.CountAmmo(weapon.AmmoType) : 0;
            int grenades = 0, meds = 0;
            foreach (Loot.GridInventory.Entry e in state.Backpack.Entries)
            {
                if (e.Item.Grenade != null)
                    grenades += e.Count;
                if (e.Item.HealAmount > 0)
                    meds += e.Count;
            }

            ItemDefinition worn = state.Equipment.WeaponItem;
            string key = $"{(worn != null ? worn.Id : "-")} {rounds} {grenades} {meds}";
            if (key == carryShown)
                return;

            carryShown = key;
            carry.Clear();
            carry.Add(UiKit.ItemIcon(worn, "carry-weapon"));
            AddCarried("ammo_pistol", weapon != null && weapon.AmmoType != AmmoType.None ? AmmoIcon(weapon.AmmoType) : null, rounds);
            AddCarried("frag_grenade", null, grenades);
            AddCarried("bandage", null, meds);
        }

        static string AmmoIcon(AmmoType type) => type == AmmoType.Rifle ? "ammo_rifle" : type == AmmoType.Energy ? "energy_cell" : "ammo_pistol";

        void AddCarried(string fallback, string id, int count)
        {
            var entry = UiKit.Div("carry-item");
            entry.pickingMode = PickingMode.Ignore;
            entry.Add(items != null && items.TryGet(id ?? fallback, out ItemDefinition item) ? UiKit.ItemIcon(item, "carry-icon") : UiKit.Div("carry-icon"));
            var value = UiKit.Text(count.ToString(), "carry-value");
            value.EnableInClassList("none", count == 0);
            entry.Add(value);
            carry.Add(entry);
        }

        // ----- Layout -----

        void BuildHud(VisualElement parent)
        {
            hud = UiKit.Div("hud");
            hud.pickingMode = PickingMode.Ignore;
            parent.Add(hud);

            // bottom left: stick. Its zone (900 x 700) reaches up to the goal pill, so it goes in first: everything added
            // later lies on top and takes its own touches (phone test: a tap on the pill made the player run upward).
            joystick = new VirtualJoystick { TapsWorld = true };
            // a short tap on the stick side is a tap into the world (Mara, a stall), a drag walks
            joystick.Tapped += OnStickTapped;
            hud.Add(joystick);

            // top left: profile card
            var profile = UiKit.Div("profile-card");
            var badge = UiKit.Div("level-badge");
            Sprite badgeArt = UiKit.UiIcon("ui_level");
            if (badgeArt != null)
            {
                badge.style.backgroundImage = new StyleBackground(badgeArt);
                badge.AddToClassList("has-art");
            }
            levelNumber = UiKit.Text("1", "level-number");
            badge.Add(levelNumber);
            profile.Add(badge);
            var info = UiKit.Div("profile-text");
            playerName = UiKit.Text("Survivor", "profile-name");
            var nameLine = UiKit.Div("profile-name-line");
            nameLine.Add(playerName);
            playerCode = UiKit.Text("", "profile-code");
            nameLine.Add(playerCode);
            info.Add(nameLine);
            // name and level only, as in Clash of Clans: the experience bar is on the Character screen
            profile.Add(info);
            Audio.UiSounds.Taps(profile);
            profile.RegisterCallback<ClickEvent>(e => OpenWindow(ProfileWindow.Open(ctx.State)));
            profileDot = UiKit.Div("dot-badge", "profile-dot");
            profileDot.pickingMode = PickingMode.Ignore;
            profile.Add(profileDot);
            // top left row: the profile card, and right of it what the character carries (small, no box)
            var topLeft = UiKit.Div("top-left");
            topLeft.pickingMode = PickingMode.Ignore;
            topLeft.Add(profile);
            hud.Add(topLeft);
            profileCard = profile;

            // under the profile: the quests, always in the same place
            questsButton = RoundButton("quest_visit", () => OpenWindow(ProfileWindow.Journal()));
            questsButton.name = "quests";
            questsButton.AddToClassList("quests-button");
            questsButton.Add(UiKit.Text("Quests", "menu-label", "quests-label"));
            questsDot = UiKit.Div("dot-badge");
            questsDot.pickingMode = PickingMode.Ignore;
            questsCount = UiKit.Text("", "dot-count");
            questsDot.Add(questsCount);
            questsButton.Add(questsDot);

            // beside them everything with other players, each one tap away
            var social = Resources.Load<StyleSheet>("UI/Social");
            if (social != null)
                hud.styleSheets.Add(social);
            var people = UiKit.Div("social-row");
            people.pickingMode = PickingMode.Ignore;
            people.Add(questsButton);
            (friendsButton, friendsDot) = SocialButton(people, "ui_friends", "Friends", () => OpenWindow(new FriendsWindow()));
            (clanButton, clanDot) = SocialButton(people, "ui_clan", "Clan", () => OpenWindow(new ClanWindow()));
            (chatButton, chatDot) = SocialButton(people, "ui_chat", "Chat", OpenChat);
            (coopButton, coopDot) = SocialButton(people, "ui_flag", "Co-op", () => OpenWindow(new CoopWindow()));
            hud.Add(people);

            // below them the one next goal, tap to open the window that leads there (MVP check P1-2)
            goalLine = NextGoalLine(() => OpenGoal(shownGoal), GoalHitPadding);
            hud.Add(goalLine);

            // top right: currencies, round buttons
            var top = UiKit.Div("top-right");
            top.pickingMode = PickingMode.Ignore;
            var currencies = UiKit.Div("chip-row");
            currencies.pickingMode = PickingMode.Ignore;
            coinsValue = AddChip(currencies, "ui_coin", "coins");
            crystalsValue = AddChip(currencies, "ui_crystal", "crystals");
            top.Add(currencies);

            // no material counts in the HUD (owner: not needed there, the Storage shows them);
            // materialLabels stays empty, the refresh below skips missing labels

            var round = UiKit.Div("round-row");
            round.pickingMode = PickingMode.Ignore;
            // the mailbox: letters from the camp, news and gifts to claim (a number when more than one waits)
            var mail = RoundButton("ui_mail", () => OpenWindow(new MailWindow()));
            mail.name = "mail";
            mailDot = UiKit.Div("dot-badge");
            mailDot.pickingMode = PickingMode.Ignore;
            mail.Add(mailDot);
            mailCount = UiKit.Text("", "dot-count");
            mailCount.pickingMode = PickingMode.Ignore;
            mailDot.Add(mailCount);
            round.Add(mail);
            var daily = RoundButton("ui_gift", () => OpenWindow(new GiftWindow()));
            dailyDot = UiKit.Div("dot-badge");
            dailyDot.pickingMode = PickingMode.Ignore;
            daily.Add(dailyDot);
            dailyCount = UiKit.Text("", "dot-count");
            dailyCount.pickingMode = PickingMode.Ignore;
            dailyDot.Add(dailyCount);
            round.Add(daily);
            // the camp: building upgrades and renown (the gift button stays for the daily reward and a later pass)
            var camp = RoundButton("ui_upgrade", () => OpenWindow(new CampWindow()));
            camp.name = "camp";
            campDot = UiKit.Div("dot-badge");
            campDot.pickingMode = PickingMode.Ignore;
            camp.Add(campDot);
            round.Add(camp);
            round.Add(RoundButton("ui_settings", () => OpenWindow(new SettingsWindow())));
            top.Add(round);
            hud.Add(top);

            // next to the profile card: weapon, rounds, grenades and meds, tap to pack (the button's padding is the
            // touch area, it draws nothing itself)
            carry = new Button(() => OpenWindow(InventoryWindow.Loadout(ctx))) { name = "carry" };
            carry.AddToClassList("carry");
            topLeft.Add(carry);

            // bottom right: interact + menu bar
            interactButton = new Button(Interact) { name = "interact" };
            interactButton.AddToClassList("interact");
            interactTitle = UiKit.Text("", "interact-title");
            interactAction = UiKit.Text("", "interact-action");
            interactIcon = UiKit.Div("interact-icon");
            interactIcon.pickingMode = PickingMode.Ignore;
            var interactText = UiKit.Div("interact-text");
            interactText.pickingMode = PickingMode.Ignore;
            interactText.Add(interactTitle);
            interactText.Add(interactAction);
            interactButton.Add(interactIcon);
            interactButton.Add(interactText);
            hud.Add(interactButton);

            // above the interact button at a building that can grow: opens its upgrade card
            upgradeHere = new Button(OpenUpgradeHere) { name = "upgrade-here" };
            upgradeHere.AddToClassList("upgrade-here");
            upgradeHere.Add(UiKit.Icon(UiKit.UiIcon("ui_upgrade"), "upgrade-here-icon"));
            upgradeHereText = UiKit.Text("Upgrade", "upgrade-here-text");
            upgradeHere.Add(upgradeHereText);
            hud.Add(upgradeHere);

            // left of the interact button, the only place that is free on every screen
            rollButton = new HudButton(HudIcon.Dodge, 132f, new Color(0.36f, 0.78f, 1f), () => hub.Roll.RequestDodge()) { name = "roll" };
            rollButton.style.position = Position.Absolute;
            rollButton.style.right = 460f;
            rollButton.style.bottom = 236f;
            hud.Add(rollButton);

            var bar = UiKit.Div("menu-bar");
            bar.Add(MenuButton("ui_storage", "Inventory", () => OpenWindow(new StorageWindow(ctx))));
            bar.Add(MenuButton("ui_gear", "Gear", () => OpenWindow(new EquipmentWindow())));
            bar.Add(MenuButton("ui_look", "Look", () => OpenWindow(new CharacterWindow())));
            var character = MenuButton("raid_kills", "Character", () => OpenWindow(ProfileWindow.Open(ctx.State)));
            character.name = "character";
            characterDot = UiKit.Div("dot-badge");
            characterDot.pickingMode = PickingMode.Ignore;
            character.Add(characterDot);
            bar.Add(character);
            shopButton = MenuButton("ui_build", "Shop", () => OpenShop(null));
            bar.Add(shopButton);
            hud.Add(bar);
            // the space key rolls: it must not press the button that was clicked last
            hud.Query<Button>().ForEach(b => b.focusable = false);
        }

        Label AddChip(VisualElement parent, string icon, string cls)
        {
            var chip = UiKit.Div("chip", cls);
            chip.Add(UiKit.Icon(UiKit.UiIcon(icon), "chip-icon"));
            var value = UiKit.Text("0", "chip-value", cls);
            chip.Add(value);
            parent.Add(chip);
            return value;
        }

        static Button RoundButton(string icon, System.Action onClick)
        {
            var b = new Button(onClick);
            b.AddToClassList("round");
            b.Add(UiKit.Icon(UiKit.UiIcon(icon), "round-icon"));
            return b;
        }

        static (Button, VisualElement) SocialButton(VisualElement row, string icon, string label, System.Action onClick)
        {
            Button b = RoundButton(icon, onClick);
            b.name = label.ToLowerInvariant();
            b.AddToClassList("quests-button");
            b.Add(UiKit.Text(label, "menu-label", "quests-label"));
            var dot = UiKit.Div("dot-badge");
            dot.pickingMode = PickingMode.Ignore;
            Label count = UiKit.Text("", "dot-count");
            dot.Add(count);
            b.Add(dot);
            row.Add(b);
            return (b, dot);
        }

        static void SetDot(VisualElement dot, int count)
        {
            dot.style.display = count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            dot.Q<Label>().text = count > 9 ? "9+" : count > 1 ? count.ToString() : "";
        }

        void OpenChat()
        {
            if (!ClanWindow.InClan)
                ShowToast("The chat belongs to your clan. Join one or found your own");
            OpenWindow(ClanWindow.ForChat());
        }

        // The lists of the server come and go on their own, the save knows nothing about them: looked at twice a second.
        void RefreshSocial()
        {
            bool there = FriendsWindow.Available && state.TutorialDone;
            friendsButton.style.display = clanButton.style.display = there ? DisplayStyle.Flex : DisplayStyle.None;
            chatButton.style.display = there && Online.OnlineService.ChatOn ? DisplayStyle.Flex : DisplayStyle.None;
            coopButton.style.display = there && CoopWindow.Available ? DisplayStyle.Flex : DisplayStyle.None;
            // how many are in the group, or want the player in theirs
            SetDot(coopDot, !Online.CoopLobby.Free ? Coop.CoopSession.Roster?.players.Count ?? 0 : Online.OnlineService.Current?.Coop.Invites.Count ?? 0);
            SetDot(friendsDot, FriendsWindow.Asking);
            SetDot(clanDot, ClanWindow.Asking);
            SetDot(chatDot, ClanWindow.Unread);
        }

        Button MenuButton(string icon, string label, System.Action onClick, bool itemIcon = false)
        {
            var b = new Button(onClick);
            b.AddToClassList("menu-button");
            Sprite sprite = itemIcon && items != null && items.TryGet(icon, out ItemDefinition item) ? item.Icon : UiKit.UiIcon(icon);
            b.Add(UiKit.Icon(sprite, "menu-icon"));
            b.Add(UiKit.Text(label, "menu-label"));
            return b;
        }

        // ----- Pointer -----

        // True if the screen position (origin bottom left, like the Input System) is over a visible UI element.
        public static bool IsPointerOverUi(Vector2 screenPosition)
        {
            if (active == null || active.document == null)
                return false;

            VisualElement root = active.document.rootVisualElement;
            if (root == null || root.panel == null)
                return false;

            Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screenPosition.x, Screen.height - screenPosition.y));
            return root.panel.Pick(panelPosition) != null;
        }

        // ----- Update -----

        readonly System.Collections.Generic.HashSet<Crafting.CraftJob> announced = new System.Collections.Generic.HashSet<Crafting.CraftJob>();

        // A word when a forge is done, so nobody has to sit and watch the bar.
        void AnnounceFinishedCrafts()
        {
            if (modal.IsOpen || crateShow != null)
                return;

            long now = Crafting.CraftingService.Now;
            foreach (Crafting.CraftJob job in state.CraftJobs)
                if (job.IsReady(now) && announced.Add(job))
                    ShowToast($"{job.Item.DisplayName} is ready at the {(job.Workshop == Crafting.Workshop.WeaponForge ? "Weapon" : "Armor")} Forge");
        }

        void Update()
        {
            if (hub == null || hub.Player == null)
                return;

            PointerGuard.Tick(document.rootVisualElement.panel);
            AnnounceFinishedCrafts();
            // also purchases that were finished later: approved by a parent, or cut off by a crash
            for (string notice = Store.GameStore.Current.TakeNotice(); notice != null; notice = Store.GameStore.Current.TakeNotice())
                ShowToast(notice);
            while (unread.Count > 0 && !LoadingScreen.Showing)
            {
                (string giver, string text, bool plain) = unread.Dequeue();
                ShowToastFrom(giver, text, plain);
            }
            if (Coop.CoopHud.TakeFarewell() is string farewell)
                ShowToast(farewell);
            if (Online.OnlineService.Current != null && Online.OnlineService.Current.TakeNotice() is string words)
                ShowToast(words);
            if (hub.Mode == HubMode.Explore && !modal.IsOpen && !report.IsOpen && crateShow == null && Online.OnlineService.Current != null && Online.OnlineService.Current.Deletion.TakeReminder())
                modal.Open(new AccountWindow());
            if (Time.unscaledTime >= nextBuildingTick)
            {
                // upgrades run on real time, so they also finish while the game was closed
                nextBuildingTick = Time.unscaledTime + 1f;
                state.Buildings.Complete(BaseBuilding.BuildingService.Now);
                Achievements.AchievementTracker.Announce(state, !modal.IsOpen && crateShow == null, ShowToast);
            }
            bool free = hub.Mode == HubMode.Explore && !modal.IsOpen && !report.IsOpen && crateShow == null;
            if (Time.unscaledTime >= nextSocial)
            {
                nextSocial = Time.unscaledTime + 0.5f;
                RefreshSocial();
                if (free && Online.OnlineService.Current != null && Online.OnlineService.Current.News.TakeWords() is string heard)
                    ShowToastFrom(null, heard, plain: true);
            }
            // it waits until the player stands still, so it never comes under a moving thumb
            bool still = !walkTo.Active && joystick.Value == Vector2.zero;
            askCard.Tick(Online.OnlineService.Current, free && still && state.TutorialDone && !UI.LoadingScreen.Showing);
            bool walking = free && !askCard.IsOpen;
            Vector2 auto = WalkInput(walking);
            // letters typed into a window are no rolls
            hub.Roll.enabled = walking;
            rollButton.style.display = walking ? DisplayStyle.Flex : DisplayStyle.None;
            rollButton.SetCooldown(hub.Roll.CooldownRemaining / Mathf.Max(0.1f, hub.Roll.Cooldown));
            // two fingers zoom, the stick lets go meanwhile
            if (cameraController.Pinch.Active)
                joystick.Cancel();
            hub.Player.ExternalInput = walking ? (walkTo.Active ? auto : joystick.Value) : Vector2.zero;
            if (!walking)
                joystick.Cancel();

            if (state.TutorialDone && crateShow == null)
                guide.Tick(hub, placement, shopButton, buildHud, interactButton);

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || crateShow != null)
                return;

            if (keyboard.f8Key.wasPressedThisFrame)
                ReportBug(null);

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (report.IsOpen)
                    report.Close();
                else if (modal.IsOpen)
                    modal.Close();
                else if (placement.Pending != null)
                    placement.CancelPending();
                else if (hub.Mode == HubMode.Build)
                    hub.SetMode(HubMode.Explore);
            }

            if (walking && keyboard.eKey.wasPressedThisFrame && hub.Nearest != null)
                Interact();
        }

        // ----- Shop -----

        void OpenShop(ShopTab? tab) => OpenWindow(new ShopWindow(placeables, StartPlacing, EditCamp, OpenCrate, OpenTrader, tab));

        // The trader of a built stall, from the Trading page of the shop or when walking up to him.
        void OpenTrader(string buildingId) => OpenTrader(buildingId, TraderWindow.Mode.Buy);

        void OpenTrader(string buildingId, TraderWindow.Mode mode)
        {
            Trading.Dealer dealer = Trading.Dealers.For(buildingId);
            if (dealer == null)
                return;

            Trading.TraderStock stock = ctx.Config != null ? ctx.Config.StockFor(dealer.StockId) : null;
            modal.Close();
            OpenWindow(new TraderWindow(stock, dealer, mode));
        }

        // From the journal: the Quests page of a trader by his stock id (a delivery is handed over there).
        void OpenTraderQuests(string stockId)
        {
            foreach (Trading.Dealer dealer in Trading.Dealers.All)
                if (dealer.StockId == stockId)
                {
                    OpenTrader(dealer.BuildingId, TraderWindow.Mode.Quests);
                    return;
                }
        }

        void StartPlacing(BaseBuilding.PlaceableDefinition definition)
        {
            modal.Close();
            hub.SetMode(HubMode.Build);
            placement.BeginPlacing(definition);
        }

        void EditCamp()
        {
            modal.Close();
            hub.SetMode(HubMode.Build);
            ShowToast("Tap something to move, turn or store it");
        }

        void OpenCrate(Economy.CrateType crate)
        {
            var rewards = Economy.Crates.Open(crate, state, items, ctx.Cosmetics, new System.Random());
            if (rewards == null)
            {
                ShowToast("Not enough crystals");
                return;
            }

            // paid and booked: write it down before the show starts
            GameSession.Flush();
            modal.Close();
            crateShow = new CrateShow(crate, rewards, items, ctx.Cosmetics, placeables, Economy.Crates.CanOpen(crate, state), again =>
            {
                crateShow.RemoveFromHierarchy();
                crateShow = null;
                hud.style.visibility = Visibility.Visible;
                if (again)
                    OpenCrate(crate);
                else
                    OpenShop(ShopTab.Crates);
            });
            hud.style.visibility = Visibility.Hidden;
            document.rootVisualElement.Add(crateShow);
        }

        void OnPlaced(BaseBuilding.PlaceableDefinition definition)
        {
            ShowToast(definition.Kind == BaseBuilding.PlaceableKind.Building ? $"{definition.DisplayName} built!" : $"{definition.DisplayName} placed");
            Fx.CombatFx.PlaySound(Fx.FxSynth.Sound.Streak, cameraController.transform.position, 0.6f);
        }

        void OnArrived(HubPlace place) => ShowToast($"The {HubPlaceInfo.Title(place)} has moved into your camp!");

        // ----- Interaction -----

        // Walking to a place that was tapped in the world.
        readonly HubWalkTo walkTo = new HubWalkTo();

        // Tapping a building or character: open it if the player stands there, otherwise walk over and open it on arrival.
        void OnTapped(HubInteractable target)
        {
            if (hub.Mode != HubMode.Explore || modal.IsOpen || crateShow != null || target == null)
                return;

            if (hub.Nearest == target || target.DistanceTo(hub.Player.transform.position) <= HubWalkTo.ArriveDistance)
            {
                walkTo.Cancel();
                Interact(target);
                return;
            }

            walkTo.Begin(target, target.Point, hub.Player.transform.position);
        }

        // A tap (no drag) on the stick side of the screen: the same as a tap anywhere else in the world.
        void OnStickTapped(Vector2 panelPosition)
        {
            VisualElement root = document.rootVisualElement;
            if (root.panel == null || Screen.width <= 0)
                return;

            // panel to screen (the panel is the screen, scaled; screen y points up)
            Vector2 full = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(Screen.width, Screen.height));
            if (full.x <= 0f || full.y <= 0f)
                return;
            var screen = new Vector2(panelPosition.x * Screen.width / full.x, Screen.height - panelPosition.y * Screen.height / full.y);
            hub.TapAt(screen);
        }

        // The stick input of a walk to a tapped place, and what happens when it ends. Any steering of its own stops it.
        Vector2 WalkInput(bool walking)
        {
            if (!walkTo.Active)
                return Vector2.zero;

            Keyboard keyboard = Keyboard.current;
            bool keys = keyboard != null && (keyboard.wKey.isPressed || keyboard.aKey.isPressed || keyboard.sKey.isPressed || keyboard.dKey.isPressed
                || keyboard.upArrowKey.isPressed || keyboard.downArrowKey.isPressed || keyboard.leftArrowKey.isPressed || keyboard.rightArrowKey.isPressed);
            if (!walking || joystick.IsSteering || keys || walkTo.Target == null)
            {
                walkTo.Cancel();
                return Vector2.zero;
            }

            // the same camera the player's movement is turned by
            Vector3 forward = Camera.main != null ? Camera.main.transform.forward : Vector3.forward;
            HubWalkTo.Step step = walkTo.Tick(hub.Player.transform.position, forward, Time.deltaTime, out Vector2 input);
            if (step == HubWalkTo.Step.Walking)
                return input;

            HubInteractable target = walkTo.Target;
            walkTo.Cancel();
            // stopped by a wall but within reach: use it all the same
            if (step == HubWalkTo.Step.Arrived || hub.Nearest == target)
                Interact(target);
            else
                ShowToast($"Walk closer to {HubPlaceInfo.Named(target.Place)}");
            return Vector2.zero;
        }

        void Interact() => Interact(hub.Nearest);

        void Interact(HubInteractable target)
        {
            if (target == null || modal.IsOpen || askCard.IsOpen)
                return;

            switch (target.Place)
            {
                case HubPlace.Storage: OpenWindow(new StorageWindow(ctx)); break;
                case HubPlace.WeaponForge: OpenWindow(new ForgeWindow(Workshop.WeaponForge, recipes)); break;
                case HubPlace.ArmorForge: OpenWindow(new ForgeWindow(Workshop.ArmorForge, recipes)); break;
                case HubPlace.Container: OpenWindow(new EquipmentWindow()); break;
                case HubPlace.RaidGate: OpenWindow(new RaidWindow()); break;
                case HubPlace.Quartermaster: OpenTrader("trader_post"); break;
                case HubPlace.Tailor: OpenWindow(new CharacterWindow("Tailor", "Look sharp, look alive. Pick something that suits you.")); break;
                case HubPlace.WeaponDealer:
                case HubPlace.ArmorDealer:
                case HubPlace.ScrapDealer: OpenTrader(HubPlaceInfo.DealerAt(target.Place).BuildingId); break;
                case HubPlace.Elder: TalkToMara(); break;
                case HubPlace.Trophies: OpenWindow(new TrophyWindow()); break;
                case HubPlace.ClanPost: OpenWindow(new ClanWindow()); break;
            }
        }

        // Mara is the camp elder and tells the main story: a story quest to turn in comes first, then today's gift, and
        // otherwise her story in the journal (what is open, what comes next); the gifts only without a quest book.
        void TalkToMara()
        {
            Quests.QuestBook book = Quests.QuestRuntime.Current;
            bool ready = book != null && book.ReadyCount(Quests.QuestKinds.Mara) > 0;
            bool gift = state.Daily.CanClaim(DailyBonus.DayNumber(System.DateTime.UtcNow));
            if (ready || (book != null && !gift))
                OpenWindow(ProfileWindow.Journal(story: true));
            else
                OpenWindow(new GiftWindow(GiftWindow.Tab.Daily, true));
        }

        void OpenWindow(HubWindow window)
        {
            if (modal.IsOpen && modal.Current != null && modal.Current.GetType() == window.GetType())
                return;

            modal.Open(window);
        }

        void ReportBug(ModalHost veil)
        {
            if (!report.IsOpen)
                StartCoroutine(BugReporter.Open(report, veil));
        }

        void OnModalChanged()
        {
            // joystick and interact button rest while a window is open
            bool open = modal.IsOpen || report.IsOpen;
            // letters typed into a window are no steps
            if (hub.Player != null)
                hub.Player.InputEnabled = !open && hub.Mode == HubMode.Explore;
            hud.EnableInClassList("dimmed", open);
            foreach (VisualElement hit in toasts.Children())
                if (!hit.ClassListContains("leaving"))
                    hit.pickingMode = open ? PickingMode.Ignore : PickingMode.Position;
            // back from a window: the goal line says once more what is next, then tucks itself away again
            if (!open)
                ExpandGoal();
            if (hub.Player != null && !open)
                hub.Player.ExternalInput = Vector2.zero;
            RefreshInteract();
        }

        void OnNearestChanged() => RefreshInteract();

        void OpenUpgradeHere()
        {
            HubInteractable target = hub.Nearest;
            string building = target != null ? CampWindow.BuildingAt(target.Place) : null;
            if (building != null && !modal.IsOpen)
                OpenWindow(new CampWindow(CampWindow.Page.Buildings, building));
        }

        void OnBuildingFinished(string id, int level)
        {
            ShowToast($"The {CampWindow.NameOf(id)} reached level {level}!");
            // a blueprint that has waited in the storage for this level
            ItemDefinition blueprint = Crafting.Blueprints.Learnable(state, id);
            if (blueprint != null)
                ShowToast($"You can learn this now: {blueprint.DisplayName}");
            RefreshInteract();
        }

        static string InteractIconName(HubPlace place)
        {
            switch (place)
            {
                case HubPlace.Storage: return "ui_storage";
                case HubPlace.WeaponForge:
                case HubPlace.ArmorForge: return "act_craft";
                case HubPlace.Container: return "ui_gear";
                case HubPlace.RaidGate: return "act_deploy";
                case HubPlace.Quartermaster: return "act_trade";
                case HubPlace.WeaponDealer:
                case HubPlace.ArmorDealer:
                case HubPlace.ScrapDealer: return "act_sell";
                case HubPlace.Tailor: return "ui_look";
                case HubPlace.Elder: return "act_talk";
                case HubPlace.ClanPost: return "ui_clan";
                default: return "act_open";
            }
        }

        void RefreshInteract()
        {
            HubInteractable target = hub != null ? hub.Nearest : null;
            bool show = target != null && hub.Mode == HubMode.Explore && !modal.IsOpen;
            bool wasShown = interactButton.ClassListContains("visible");

            if (target != null)
            {
                interactTitle.text = HubPlaceInfo.Title(target.Place);
                interactAction.text = HubPlaceInfo.Action(target.Place);
                if (interactIconPlace != target.Place)
                {
                    interactIconPlace = target.Place;
                    interactIcon.style.backgroundImage = new StyleBackground(UiKit.UiIcon(InteractIconName(target.Place)));
                }
            }

            interactButton.EnableInClassList("visible", show);
            string building = target != null ? CampWindow.BuildingAt(target.Place) : null;
            bool upgradable = show && building != null;
            upgradeHere.EnableInClassList("visible", upgradable);
            if (upgradable)
            {
                BaseBuilding.BuildingUpgrades b = state.Buildings;
                upgradeHereText.text = b.IsUpgrading(building) ? "Upgrading" : b.Level(building) >= BaseBuilding.BuildingLevels.MaxLevel ? $"Level {b.Level(building)}" : $"Upgrade  Lv {b.Level(building)}";
            }
            if (show && !wasShown)
                UiKit.Bump(interactButton);
        }

        void OnModeChanged()
        {
            bool explore = hub.Mode == HubMode.Explore;
            hud.style.display = explore ? DisplayStyle.Flex : DisplayStyle.None;
            buildHud.Root.style.display = explore ? DisplayStyle.None : DisplayStyle.Flex;
            if (!explore)
                buildHud.OnShow();

            ApplyControlSettings();
            RefreshInteract();
        }

        void ApplyControlSettings()
        {
            GameSettings s = state.Settings;
            joystick.Configure(s.floatingSticks, s.stickSize, s.stickOpacity);
        }

        // ----- Content -----

        void Refresh()
        {
            ApplyControlSettings();

            // wallet with counting animation
            int coins = state.Wallet.Coins;
            int crystals = state.Wallet.Crystals;
            if (shownCoins < 0)
            {
                coinsValue.text = coins.ToString();
                crystalsValue.text = crystals.ToString();
            }
            else
            {
                UiKit.CountTo(coinsValue, shownCoins, coins);
                UiKit.CountTo(crystalsValue, shownCrystals, crystals);
            }
            shownCoins = coins;
            shownCrystals = crystals;

            foreach (string id in Materials)
            {
                if (items != null && items.TryGet(id, out ItemDefinition item) && materialLabels.TryGetValue(id, out Label label))
                {
                    string text = state.CountOwned(item).ToString();
                    if (label.text != text)
                    {
                        label.text = text;
                        UiKit.Bump(label);
                    }
                }
            }

            PlayerProfile profile = state.Profile;
            playerName.text = profile.Name;
            playerCode.text = state.PlayerCode;
            playerCode.style.display = state.PlayerCode.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            levelNumber.text = profile.Level.ToString();
            shownLevel = profile.Level;

            RefreshCarried();
            campDot.style.display = CampWindow.AnyUpgradeReady(state) || CampWindow.RenownWaiting(state) ? DisplayStyle.Flex : DisplayStyle.None;
            bool waiting = state.TutorialDone && state.CampStep >= (int)CampStep.Done &&
                (ProfileWindow.JournalWaiting() || ProfileWindow.CodexWaiting(state) || ProfileWindow.AchievementsWaiting(state));
            profileDot.style.display = waiting ? DisplayStyle.Flex : DisplayStyle.None;
            characterDot.style.display = waiting ? DisplayStyle.Flex : DisplayStyle.None;
            int quests = Quests.QuestRuntime.Current?.Waiting() ?? 0;
            questsDot.style.display = quests > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            questsCount.text = quests > 1 ? quests.ToString() : "";
            foreach (string frame in new[] { "renown-none", "renown-rope", "renown-bronze", "renown-silver", "renown-gold", "renown-legend" })
                profileCard.RemoveFromClassList(frame);
            profileCard.AddToClassList(CampWindow.FrameClass(state.Renown.Level));
            // the gift button: daily reward, season pass tiers and challenges (a number when more than one thing waits)
            int gifts = GiftWindow.Pending(state);
            dailyDot.style.display = gifts > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            dailyCount.text = gifts > 1 ? gifts.ToString() : "";
            int letters = MailWindow.Pending();
            mailDot.style.display = letters > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            mailCount.text = letters > 1 ? letters.ToString() : "";
            RefreshGoal();
        }

        // ----- Next goal -----

        // Set by the raid result: the goal line there was tapped, open its window when the camp is back.
        public static Progression.Goal? OpenOnArrival;

        Button goalLine;
        Progression.Goal shownGoal;
        string shownGoalKey;
        IVisualElementScheduledItem goalCollapse;
        IVisualElementScheduledItem goalPulse;

        // How long the goal line stays open before it shrinks to its icon.
        const long GoalOpenMs = 6000;

        // The goal line: a small pill with icon, one short line of text and a chevron, a thin bar under it. Its width
        // follows the text up to a fixed maximum, a longer text is cut. "NEW" in front when something new waits.
        // Extra touch area around the camp's goal pill: 58 high (and only icon and chevron when tucked away), a thumb
        // next to it used to land on the stick (phone test 21.12.). 32 on each side makes it 122 high.
        public const float GoalHitPadding = 32f;

        public static Button NextGoalLine(System.Action onClick, float hitPadding = 0f)
        {
            Button line = hitPadding > 0f ? new PaddedButton(onClick, hitPadding) : new Button(onClick);
            line.name = "next-goal";
            line.AddToClassList("next-goal");
            var icon = UiKit.Icon(UiKit.UiIcon("quest_extract"), "next-goal-icon");
            icon.pickingMode = PickingMode.Ignore;
            line.Add(icon);
            var fresh = UiKit.Text("NEW", "next-goal-new");
            fresh.pickingMode = PickingMode.Ignore;
            line.Add(fresh);
            var text = UiKit.Text("", "next-goal-text");
            text.pickingMode = PickingMode.Ignore;
            line.Add(text);
            var chevron = UiKit.Div("next-goal-chevron");
            chevron.pickingMode = PickingMode.Ignore;
            line.Add(chevron);
            var track = UiKit.Div("next-goal-track");
            track.pickingMode = PickingMode.Ignore;
            track.Add(UiKit.Div("next-goal-fill"));
            line.Add(track);
            return line;
        }

        public static void ShowGoal(Button line, Progression.Goal goal)
        {
            line.Q<Label>(className: "next-goal-text").text = goal.Text;
            line.Q(className: "next-goal-icon").style.backgroundImage = new StyleBackground(UiKit.UiIcon(GoalIcon(goal.Target)));
            // a quest shows whom it is for
            VisualElement giver = line.Q("goal-giver");
            Quests.QuestDef quest = goal.Target == Progression.GoalTarget.Quests ? Quests.QuestRuntime.Current?.Def(goal.Id) : null;
            if (giver == null && quest != null)
            {
                giver = Portraits.Round(quest.giver, 44f);
                giver.name = "goal-giver";
                giver.style.marginRight = 8f;
                line.Insert(0, giver);
            }
            if (giver != null)
                Portraits.ShowGiver(giver, quest?.giver);
            line.Q(className: "next-goal-icon").style.display = quest != null ? DisplayStyle.None : DisplayStyle.Flex;
            line.EnableInClassList("fresh", goal.Fresh);
            line.Q<Label>(className: "next-goal-new").text = goal.Target == Progression.GoalTarget.Quests && goal.Progress >= 1f ? "DONE" : "NEW";
            VisualElement track = line.Q(className: "next-goal-track");
            track.style.visibility = goal.Progress >= 0f && !goal.Fresh ? Visibility.Visible : Visibility.Hidden;
            line.Q(className: "next-goal-fill").style.width = Length.Percent(Mathf.Clamp01(goal.Progress) * 100f);
        }

        static string GoalIcon(Progression.GoalTarget target)
        {
            switch (target)
            {
                case Progression.GoalTarget.Orders: return "quest_handin";
                case Progression.GoalTarget.Pass: return "ui_gift";
                case Progression.GoalTarget.Trader: return "act_trade";
                case Progression.GoalTarget.Building: return "ui_upgrade";
                case Progression.GoalTarget.SkillTree: return "ui_level";
                case Progression.GoalTarget.Quests: return "quest_handin";
                default: return "act_deploy";
            }
        }

        public static Progression.Goal CurrentGoal(GameState state, HubConfig config) =>
            Progression.NextGoal.Pick(state, id => config != null ? config.StockFor(id) : null, Dustline.Orders.DailyOrders.Current, Dustline.Pass.SeasonPass.Current,
                quests: Dustline.Quests.QuestRuntime.Current);

        void RefreshGoal()
        {
            if (goalLine == null)
                return;
            // not before the camp tutorial is through: Mara's steps lead the way there
            bool show = state.TutorialDone && state.CampStep >= (int)CampStep.Done;
            goalLine.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            questsButton.style.display = goalLine.style.display;
            if (!show)
                return;
            shownGoal = CurrentGoal(state, ctx.Config);
            ShowGoal(goalLine, shownGoal);
            // a new goal opens the line again (a counter going up does not)
            string key = $"{shownGoal.Target} {shownGoal.Id} {shownGoal.Fresh}";
            if (shownGoalKey != key)
            {
                bool first = shownGoalKey == null;
                shownGoalKey = key;
                ExpandGoal(pulse: !first || shownGoal.Fresh);
            }
        }

        // The open goal line takes the place of the banner (Online.BannerLine), which waits for this moment.
        public static float GoalOpenUntil { get; private set; }

        // Opens the goal line for a few seconds, then it shrinks to its icon and chevron (still a button).
        void ExpandGoal(bool pulse = false)
        {
            if (goalLine == null)
                return;
            goalLine.RemoveFromClassList("collapsed");
            GoalOpenUntil = Time.unscaledTime + GoalOpenMs / 1000f + 0.4f;
            goalCollapse?.Pause();
            goalCollapse = goalLine.schedule.Execute(() => goalLine.AddToClassList("collapsed")).StartingIn(GoalOpenMs);
            if (!pulse || !shownGoal.Fresh)
                return;
            // NEW: a few soft beats, then calm
            goalPulse?.Pause();
            int beats = 0;
            goalPulse = goalLine.schedule.Execute(() =>
            {
                beats++;
                goalLine.EnableInClassList("pulse", beats % 2 == 1 && beats < 7);
            }).Every(420).Until(() => beats >= 7);
        }

        void OpenGoal(Progression.Goal goal)
        {
            switch (goal.Target)
            {
                case Progression.GoalTarget.Orders: OpenWindow(new GiftWindow(GiftWindow.Tab.Orders)); break;
                case Progression.GoalTarget.Pass: OpenWindow(new GiftWindow(GiftWindow.Tab.Pass)); break;
                case Progression.GoalTarget.Trader: OpenTrader(goal.Id); break;
                case Progression.GoalTarget.Quests: OpenWindow(ProfileWindow.Journal(goal.Id)); break;
                case Progression.GoalTarget.Building: OpenWindow(new CampWindow(CampWindow.Page.Buildings, goal.Id)); break;
                case Progression.GoalTarget.SkillTree: OpenWindow(new ProfileWindow(skillsFirst: true)); break;
                default: OpenWindow(new RaidWindow()); break;
            }
        }

        // ----- Messages -----

        public void ShowToast(string text) => ShowToastFrom(null, text);

        // giver: whose quest it is about, his face stands in front of the message
        void ShowToastFrom(string giver, string text) => ShowToastFrom(giver, text, false);

        // plain: others wrote it, so its tags are only letters
        void ShowToastFrom(string giver, string text, bool plain)
        {
            if (string.IsNullOrEmpty(text))
                return;
            // nobody reads it behind the loading screen, and its time would run out there
            if (LoadingScreen.Showing)
            {
                unread.Enqueue((giver, text, plain));
                return;
            }

            var toast = UiKit.Text(text, "toast");
            toast.enableRichText = !plain;
            toast.pickingMode = PickingMode.Ignore;
            // A tap on a message in the camp takes it away and does not reach the stick under it; above an open window it
            // stays see-through for touches, so it never hides a button there. The message is one line high: a clear
            // frame around it is the touch area (a child inside the label would stop it from measuring its text).
            var hit = UiKit.Div("toast-hit");
            if (giver != null)
            {
                var row = UiKit.Div("toast-from");
                row.style.flexDirection = FlexDirection.Row;
                row.style.alignItems = Align.Center;
                row.Add(Portraits.Round(giver, 84f));
                row.Add(toast);
                hit.Add(row);
            }
            else
                hit.Add(toast);
            hit.pickingMode = modal != null && modal.IsOpen ? PickingMode.Ignore : PickingMode.Position;
            hit.RegisterCallback<PointerDownEvent>(e =>
            {
                e.StopPropagation();
                Leave(hit);
                hit.schedule.Execute(() => hit.RemoveFromHierarchy()).StartingIn(250);
            });
            toasts.Add(hit);
            UiKit.PopIn(toast);
            while (toasts.childCount > 3)
                toasts.RemoveAt(0);

            hit.schedule.Execute(() => Leave(hit)).StartingIn((long)(ToastSeconds * 1000f));
            hit.schedule.Execute(() => hit.RemoveFromHierarchy()).StartingIn((long)(ToastSeconds * 1000f) + 300);
        }

        static void Leave(VisualElement hit)
        {
            hit.AddToClassList("leaving");
            hit.pickingMode = PickingMode.Ignore;
            hit.Query(className: "toast").ForEach(toast => toast.AddToClassList("leaving"));
            hit.Query(className: "npc-face").ForEach(face => face.style.opacity = 0f);
        }

        void OnLevelUp(int level)
        {
            bannerText.text = $"LEVEL UP!  {level}";
            banner.AddToClassList("show");
            banner.schedule.Execute(() => banner.RemoveFromClassList("show")).StartingIn(2200);
        }
    }
}
