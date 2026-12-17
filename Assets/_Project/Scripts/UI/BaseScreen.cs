using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.BaseBuilding.View;
using Dustline.Core;
using Dustline.Loot;
using Dustline.Save;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // Base screen built with UI Toolkit (layout in UI/Base/BaseScreen.uxml, style in BaseScreen.uss).
    // An overlay on the 3D base: wallet, storage (sell loot), decoration shop, the bar for the selected object
    // and the Start Raid button. Texts are English (in-game labels).
    [RequireComponent(typeof(UIDocument))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class BaseScreen : MonoBehaviour
    {
        const float ToastSeconds = 3f;

        // The screen that is on right now, so other code can ask whether a pointer is over UI.
        static BaseScreen active;

        [SerializeField] BaseCameraController cameraController;
        [SerializeField] BasePlacementController placement;

        UIDocument document;
        GameState state;
        BuildPanel buildPanel;

        VisualElement storagePanel;
        VisualElement buildPanelElement;
        VisualElement selectionBar;
        Button storageToggle;
        Button buildToggle;
        Button storeButton;

        Label coinsValue;
        Label crystalsValue;
        Label storageHeader;
        Label storageEmpty;
        Label selectionName;
        Label toast;
        ScrollView storageList;
        IVisualElementScheduledItem toastTimer;

        void Awake()
        {
            document = GetComponent<UIDocument>();

            // UI Toolkit needs an EventSystem with the Input System module to receive touch and mouse.
            UiFactory.EnsureEventSystem();
        }

        void OnEnable()
        {
            VisualElement root = document.rootVisualElement;
            coinsValue = root.Q<Label>("coins-value");
            crystalsValue = root.Q<Label>("crystals-value");
            storageHeader = root.Q<Label>("storage-header");
            storageEmpty = root.Q<Label>("storage-empty");
            selectionName = root.Q<Label>("selection-name");
            toast = root.Q<Label>("toast");
            storageList = root.Q<ScrollView>("storage-list");
            storagePanel = root.Q<VisualElement>("storage-panel");
            buildPanelElement = root.Q<VisualElement>("build-panel");
            selectionBar = root.Q<VisualElement>("selection-bar");
            storageToggle = root.Q<Button>("storage-toggle");
            buildToggle = root.Q<Button>("build-toggle");
            storeButton = root.Q<Button>("store-button");

            storageToggle.clicked += ToggleStorage;
            buildToggle.clicked += ToggleBuild;
            root.Q<Button>("start-raid").clicked += StartRaid;
            root.Q<Button>("rotate-button").clicked += placement.RotateSelected;
            storeButton.clicked += placement.StoreSelected;
            root.Q<Button>("done-button").clicked += placement.Deselect;

            active = this;
            cameraController.IsOverUi = IsPointerOverUi;

            state = GameSession.Current;
            state.Changed += Refresh;
            placement.SelectionChanged += RefreshSelection;
            placement.Message += ShowToast;

            var catalog = Resources.Load<PlaceableCatalog>("PlaceableCatalog");
            if (catalog != null)
                buildPanel = new BuildPanel(root.Q<ScrollView>("build-list"), state, catalog, placement, ShowToast, CloseBuild);

            Refresh();
            RefreshSelection();
        }

        void OnDisable()
        {
            if (state != null)
                state.Changed -= Refresh;

            if (placement != null)
            {
                placement.SelectionChanged -= RefreshSelection;
                placement.Message -= ShowToast;
            }

            buildPanel?.Dispose();
            buildPanel = null;
            state = null;

            if (active == this)
                active = null;

            if (cameraController != null)
                cameraController.IsOverUi = null;
        }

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

        // ----- Panels -----

        void ToggleStorage()
        {
            bool open = !storagePanel.ClassListContains("open");
            SetStorageOpen(open);
            if (open)
                SetBuildOpen(false);
        }

        void ToggleBuild()
        {
            bool open = !buildPanelElement.ClassListContains("open");
            SetBuildOpen(open);
            if (open)
                SetStorageOpen(false);
        }

        void CloseBuild() => SetBuildOpen(false);

        void SetStorageOpen(bool open)
        {
            storagePanel.EnableInClassList("open", open);
            storageToggle.text = open ? "Close" : "Storage";
        }

        void SetBuildOpen(bool open)
        {
            buildPanelElement.EnableInClassList("open", open);
            buildToggle.text = open ? "Close" : "Build";
        }

        // ----- Content -----

        void Refresh()
        {
            coinsValue.text = state.Wallet.Coins.ToString();
            crystalsValue.text = state.Wallet.Crystals.ToString();

            Inventory storage = state.Storage;
            storageHeader.text = $"Storage  ({storage.UsedSlots} / {storage.Capacity} slots)";

            Vector2 scroll = storageList.scrollOffset;
            storageList.Clear();

            List<ItemRow> rows = Group(storage.Snapshot());
            storageEmpty.style.display = rows.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;

            foreach (ItemRow row in rows)
                storageList.Add(CreateRow(row));

            storageList.scrollOffset = scroll;
        }

        void RefreshSelection()
        {
            PlaceableDefinition definition = placement.SelectedDefinition;
            bool selected = placement.SelectedUid != 0 && definition != null;

            selectionBar.EnableInClassList("open", selected);
            if (!selected)
                return;

            selectionName.text = definition.DisplayName;
            storeButton.style.display = definition.Kind == PlaceableKind.Decoration ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // Shows a short message above the bottom bar. A new message replaces the old one and restarts the timer.
        void ShowToast(string text)
        {
            if (string.IsNullOrEmpty(text))
                return;

            toast.text = text;
            toastTimer?.Pause();
            toastTimer = toast.schedule.Execute(() => toast.text = string.Empty);
            toastTimer.ExecuteLater((long)(ToastSeconds * 1000f));
        }

        // Several stacks of one item become one row, so selling works on the item and not on a slot.
        static List<ItemRow> Group(List<ItemStack> stacks)
        {
            var rows = new List<ItemRow>();
            var indexOf = new Dictionary<ItemDefinition, int>();

            foreach (ItemStack stack in stacks)
            {
                if (indexOf.TryGetValue(stack.Item, out int index))
                {
                    ItemRow existing = rows[index];
                    existing.Count += stack.Count;
                    rows[index] = existing;
                }
                else
                {
                    indexOf[stack.Item] = rows.Count;
                    rows.Add(new ItemRow { Item = stack.Item, Count = stack.Count });
                }
            }

            return rows;
        }

        VisualElement CreateRow(ItemRow row)
        {
            ItemDefinition item = row.Item;

            var element = new VisualElement();
            element.AddToClassList("item-row");

            var rarity = new VisualElement();
            rarity.AddToClassList("item-rarity");
            rarity.style.backgroundColor = RarityColors.Get(item.Rarity);
            element.Add(rarity);

            var name = new Label(item.DisplayName);
            name.AddToClassList("item-name");
            name.style.flexGrow = 1;
            name.style.color = RarityColors.Get(item.Rarity);
            element.Add(name);

            var count = new Label($"x{row.Count}");
            count.AddToClassList("item-count");
            element.Add(count);

            var value = new Label($"{item.SellValue} c");
            value.AddToClassList("item-value");
            element.Add(value);

            var sellOne = new Button(() => Sell(item, 1)) { text = "Sell 1" };
            sellOne.AddToClassList("button");
            element.Add(sellOne);

            var sellAll = new Button(() => Sell(item, row.Count)) { text = "Sell all" };
            sellAll.AddToClassList("button");
            element.Add(sellAll);

            return element;
        }

        void Sell(ItemDefinition item, int count)
        {
            int paid = state.SellFromStorage(item, count);
            if (paid > 0)
                ShowToast($"Sold {item.DisplayName} for {paid} coins");
        }

        static void StartRaid() => SceneManager.LoadScene(SceneNames.Raid);

        struct ItemRow
        {
            public ItemDefinition Item;
            public int Count;
        }
    }
}
