using Dustline.Combat;
using Dustline.Loot;
using Dustline.Raid;
using Dustline.Save;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The backpack button and window of the raid (UI Toolkit, same look as the hub). The game pauses while it is open.
    [RequireComponent(typeof(UIDocument))]
    public class RaidInventoryScreen : MonoBehaviour
    {
        UIDocument document;
        ModalHost modal;
        Button bag;
        Label badge;
        PlayerInventory inventory;
        Health health;
        RaidManager manager;
        float pausedScale = 1f;
        bool paused;
        float nextBadge;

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

            modal = new ModalHost(safe, ctx);
            modal.Opened += () =>
            {
                if (modal.Current == null || modal.Current.PausesGame)
                    Pause();
            };
            modal.Closed += Resume;
            Safe = safe;
            Context = ctx;

            if (GetComponent<ContainerInteraction>() == null)
                gameObject.AddComponent<ContainerInteraction>().Init(this, manager);
        }

        Label toastLabel;
        float toastUntil;

        // For the container interaction, which lives next to this screen and uses its UI layer.
        public VisualElement Safe { get; private set; }
        public ModalHost Modal => modal;
        public HubContext Context { get; private set; }
        public void Toast(string text) => ShowToast(text);

        void ShowToast(string text)
        {
            toastLabel.text = text;
            toastLabel.AddToClassList("shown");
            toastUntil = Time.unscaledTime + 1.6f;
        }

        void OnDisable()
        {
            Resume();
            modal?.Dispose();
            modal = null;
        }

        void Toggle()
        {
            if (modal.IsOpen)
                modal.Close();
            else if (manager.Result == null)
                modal.Open(new BackpackWindow(inventory, health));
        }

        void Pause()
        {
            if (paused)
                return;

            paused = true;
            pausedScale = Time.timeScale;
            Time.timeScale = 0f;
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

            bool over = manager.Result != null;
            bag.style.display = over ? DisplayStyle.None : DisplayStyle.Flex;
            if (over && modal.IsOpen)
                modal.Close();

            Keyboard keyboard = Keyboard.current;
            if (!over && keyboard != null && (keyboard.tabKey.wasPressedThisFrame || keyboard.bKey.wasPressedThisFrame))
                Toggle();

            if (toastLabel.ClassListContains("shown") && Time.unscaledTime > toastUntil)
                toastLabel.RemoveFromClassList("shown");

            if (Time.unscaledTime >= nextBadge)
            {
                nextBadge = Time.unscaledTime + 0.25f;
                int near = BackpackWindow.NearbyCount(inventory);
                badge.text = near > 0 ? near.ToString() : string.Empty;
                badge.style.display = near > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                bag.EnableInClassList("alert", near > 0);
            }
        }
    }
}
