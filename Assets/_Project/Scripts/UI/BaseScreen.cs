using System.Collections.Generic;
using Dustline.BaseBuilding.View;
using Dustline.Core;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Save;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // Base screen built with UI Toolkit (layout in UI/Base/BaseScreen.uxml, style in BaseScreen.uss).
    // An overlay on the 3D base: shows the wallet, the storage (opens with a button), sells loot and starts the next raid.
    // Texts are English (in-game labels).
    [RequireComponent(typeof(UIDocument))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class BaseScreen : MonoBehaviour
    {
        // The screen that is on right now, so other code can ask whether a pointer is over UI.
        static BaseScreen active;

        [SerializeField] BaseCameraController cameraController;

        UIDocument document;
        GameState state;
        VisualElement storagePanel;
        Button storageToggle;

        Label coinsValue;
        Label crystalsValue;
        Label storageHeader;
        Label storageEmpty;
        Label message;
        ScrollView storageList;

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
            message = root.Q<Label>("message");
            storageList = root.Q<ScrollView>("storage-list");
            storagePanel = root.Q<VisualElement>("storage-panel");
            storageToggle = root.Q<Button>("storage-toggle");

            storageToggle.clicked += ToggleStorage;
            root.Q<Button>("start-raid").clicked += StartRaid;

            active = this;
            if (cameraController != null)
                cameraController.IsOverUi = IsPointerOverUi;

            state = GameSession.Current;
            state.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            if (state != null)
                state.Changed -= Refresh;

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

        void ToggleStorage()
        {
            bool open = !storagePanel.ClassListContains("open");
            storagePanel.EnableInClassList("open", open);
            storageToggle.text = open ? "Close Storage" : "Storage";
        }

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
            message.text = paid > 0 ? $"Sold {item.DisplayName} for {paid} coins" : string.Empty;
        }

        static void StartRaid() => SceneManager.LoadScene(SceneNames.Raid);

        struct ItemRow
        {
            public ItemDefinition Item;
            public int Count;
        }
    }
}
