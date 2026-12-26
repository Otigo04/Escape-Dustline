using Dustline.Combat;
using Dustline.Loot;
using Dustline.Raid;
using Dustline.Save;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The screen layer of the raid (UI Toolkit, same look as the hub): the HUD, the backpack button and the windows.
    // The game pauses while the backpack is open, not while searching a container or a body.
    [RequireComponent(typeof(UIDocument))]
    public class RaidInventoryScreen : MonoBehaviour
    {
        UIDocument document;
        ModalHost modal;
        // the bug report lies in a layer of its own, so the window below it stays as it is
        ModalHost report;
        Button bag;
        Label badge;
        PlayerInventory inventory;
        Health health;
        RaidManager manager;
        float pausedScale = 1f;
        bool paused;
        float nextBadge;
        RaidHud hud;

        // Start, not OnEnable: the RaidManager registers itself in its own Awake/OnEnable.
        void Start()
        {
            document = GetComponent<UIDocument>();
            manager = RaidManager.Instance;
            if (manager == null || manager.PlayerInventory == null)
                return;

            inventory = manager.PlayerInventory;
            health = manager.Player;

            VisualElement root = document.rootVisualElement;
            root.Clear();
            root.AddToClassList("screen");
            root.pickingMode = PickingMode.Ignore;
            var safe = UiKit.Div("safe-area");
            safe.pickingMode = PickingMode.Ignore;
            root.Add(safe);
            // the HUD lies below the buttons and windows added after it
            hud = new RaidHud(safe, manager, ShowToast, () => ReportBug(null));

            var ctx = new HubContext
            {
                State = GameSession.Current,
                Items = Resources.Load<ItemCatalog>("ItemCatalog"),
                Cosmetics = Resources.Load<Dustline.Profile.CosmeticCatalog>("CosmeticCatalog"),
                Config = Resources.Load<Dustline.Hub.HubConfig>("HubConfig"),
                Toast = ShowToast
            };

            bag = new Button(Toggle) { name = "bag" };
            bag.AddToClassList("bag-button");
            bag.Add(UiKit.Icon(UiKit.UiIcon("tab_backpack"), "bag-icon"));
            badge = UiKit.Text("", "bag-badge");
            bag.Add(badge);
            safe.Add(bag);

            toastLabel = UiKit.Text("", "raid-toast");
            toastLabel.pickingMode = PickingMode.Ignore;
            safe.Add(toastLabel);

            // on the whole screen, not in the safe area of the HUD: windows need the room (ModalHost keeps clear of the notch)
            modal = new ModalHost(root, ctx);
            modal.Opened += () =>
            {
                if (modal.Current == null || modal.Current.PausesGame)
                    Pause();
            };
            modal.Closed += Unpause;
            report = new ModalHost(root, new HubContext { State = ctx.State, Items = ctx.Items, Cosmetics = ctx.Cosmetics, Config = ctx.Config, Toast = ShowToast });
            report.Opened += Pause;
            report.Closed += Unpause;
            ctx.ReportBug = () => ReportBug(modal);
            Safe = safe;
            Context = ctx;

            if (GetComponent<ContainerInteraction>() == null)
            {
                var search = gameObject.AddComponent<ContainerInteraction>();
                search.Init(this, manager);
                var doors = gameObject.AddComponent<DoorInteraction>();
                doors.Init(this, manager, search);
                gameObject.AddComponent<QuestInteraction>().Init(this, manager, search, doors);
            }
        }

        Label toastLabel;
        float toastUntil;

        // For the container interaction, which lives next to this screen and uses its UI layer.
        public VisualElement Safe { get; private set; }
        public ModalHost Modal => modal;
        public bool WindowOpen => (modal != null && modal.IsOpen) || (report != null && report.IsOpen);
        public HubContext Context { get; private set; }
        public void Toast(string text) => ShowToast(text);
        public RaidHud Hud => hud;
        public VisualElement BagButton => bag;
        // The tutorial keeps the backpack button away until it is needed.
        public bool BagHidden { get; set; }

        void ShowToast(string text)
        {
            toastLabel.text = text;
            toastLabel.AddToClassList("shown");
            toastUntil = Time.unscaledTime + 1.6f;
        }

        void OnDisable()
        {
            Resume();
            hud?.Dispose();
            hud = null;
            modal?.Dispose();
            modal = null;
            report?.Dispose();
            report = null;
        }

        void Toggle()
        {
            if (modal.IsOpen)
                modal.Close();
            else if (manager.Result == null)
                OpenBackpack();
        }

        // Backpack on the left, what lies on the ground around you on the right.
        void OpenBackpack()
        {
            Transform player = inventory.transform;
            GridInventory ground = GroundLoot.Gather(player.position);
            InventoryWindow.FitRows(ground, 3, InventoryWindow.OtherRowsMost);
            modal.Open(new InventoryWindow("Backpack", inventory.Inventory, ground, "On the ground")
            {
                Health = health,
                Gear = manager.Gear,
                Safe = manager.Safe,
                OtherGrows = true,
                MoveToOtherLabel = "Drop",
                MoveToMineLabel = "Pick up",
                Equip = entry => manager.EquipGear(entry, ground),
                TakeOff = slot => manager.TakeOffGear(slot, ground),
                Closed = () => GroundLoot.Scatter(ground, player),
            });
        }

        void Pause()
        {
            // no pause in co-op: who looks into the backpack stands there unprotected
            if (paused || Coop.CoopSession.InRaid)
                return;

            paused = true;
            // opening the backpack during a hit stop must not keep the game in slow motion afterwards
            pausedScale = Dustline.Fx.HitStopModel.AfterPause(Time.timeScale);
            Time.timeScale = 0f;
        }

        void ReportBug(ModalHost veil)
        {
            if (!report.IsOpen)
                StartCoroutine(BugReporter.Open(report, veil));
        }

        // A window closed: the raid goes on unless another one still holds it.
        void Unpause()
        {
            if (report.IsOpen || (modal.IsOpen && modal.Current.PausesGame))
                return;

            Resume();
        }

        void Resume()
        {
            if (!paused)
                return;

            paused = false;
            Time.timeScale = pausedScale;
        }

        void Update()
        {
            if (bag == null || modal == null)
                return;

            PointerGuard.Tick(document.rootVisualElement.panel);
            bool over = manager.Result != null;
            hud?.Tick(WindowOpen);
            bag.style.display = over || BagHidden ? DisplayStyle.None : DisplayStyle.Flex;
            if (over && modal.IsOpen)
                modal.Close();

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f8Key.wasPressedThisFrame)
                ReportBug(null);
            if (report.IsOpen)
            {
                if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                    report.Close();
            }
            else if (!over && !BagHidden && keyboard != null && (keyboard.tabKey.wasPressedThisFrame || keyboard.bKey.wasPressedThisFrame))
                Toggle();

            if (toastLabel.ClassListContains("shown") && Time.unscaledTime > toastUntil)
                toastLabel.RemoveFromClassList("shown");

            if (Time.unscaledTime >= nextBadge)
            {
                nextBadge = Time.unscaledTime + 0.25f;
                int near = GroundLoot.NearbyCount(inventory.transform.position);
                badge.text = near > 0 ? near.ToString() : string.Empty;
                badge.style.display = near > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                bag.EnableInClassList("alert", near > 0);
            }
        }
    }
}
