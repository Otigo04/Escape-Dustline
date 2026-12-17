using System.Text;
using Dustline.Combat;
using Dustline.Loot;
using Dustline.Raid;
using UnityEngine;
using UnityEngine.UI;

namespace Dustline.UI
{
    // The raid HUD: health, inventory slots, extraction progress, pickup messages and the result screen.
    // Built in code at start, so the scene only needs this component (plus a RaidManager). Texts are English (in-game labels).
    public class RaidHud : MonoBehaviour
    {
        const float SlotSize = 100f;
        const float SlotSpacing = 8f;
        const float ToastSeconds = 2f;

        static readonly Color EmptySlotColor = new Color(0.25f, 0.27f, 0.3f, 1f);
        static readonly Color GoodColor = new Color(0.4f, 0.9f, 0.5f);
        static readonly Color BadColor = new Color(0.95f, 0.3f, 0.3f);

        struct SlotView
        {
            public Image Border;
            public Text Name;
            public Text Count;
        }

        RaidManager manager;
        Health playerHealth;
        PlayerInventory inventory;
        ExtractionZone[] zones;

        RectTransform healthFill;
        Text healthLabel;
        SlotView[] slots;
        Text toast;
        float toastUntil;
        GameObject extractionRoot;
        RectTransform extractionFill;
        Text extractionLabel;
        Image damageFlash;
        GameObject resultPanel;
        Text resultTitle;
        Text resultSubtitle;
        Text resultItems;

        void Start()
        {
            manager = RaidManager.Instance;
            if (manager == null || manager.Player == null || manager.PlayerInventory == null)
            {
                Debug.LogError("RaidHud needs a RaidManager with a player and an inventory in the scene.", this);
                enabled = false;
                return;
            }

            playerHealth = manager.Player;
            inventory = manager.PlayerInventory;
            zones = FindObjectsByType<ExtractionZone>();

            UiFactory.EnsureEventSystem();
            Build();

            playerHealth.Changed += RefreshHealth;
            playerHealth.Damaged += OnPlayerDamaged;
            inventory.Inventory.Changed += RefreshInventory;
            inventory.Collected += OnCollected;
            inventory.NoRoom += OnNoRoom;
            manager.Ended += ShowResult;

            RefreshHealth(playerHealth);
            RefreshInventory();
            if (manager.Result != null)
                ShowResult(manager.Result);
        }

        void OnDestroy()
        {
            if (playerHealth != null)
            {
                playerHealth.Changed -= RefreshHealth;
                playerHealth.Damaged -= OnPlayerDamaged;
            }

            if (inventory != null)
            {
                inventory.Inventory.Changed -= RefreshInventory;
                inventory.Collected -= OnCollected;
                inventory.NoRoom -= OnNoRoom;
            }

            if (manager != null)
                manager.Ended -= ShowResult;
        }

        void Update()
        {
            if (toast != null && toast.text.Length > 0 && Time.time >= toastUntil)
                toast.text = string.Empty;

            if (damageFlash.color.a > 0f)
            {
                Color color = damageFlash.color;
                color.a = Mathf.Max(0f, color.a - Time.deltaTime * 0.8f);
                damageFlash.color = color;
            }

            UpdateExtraction();
        }

        void Build()
        {
            Canvas canvas = UiFactory.CreateCanvas("Raid HUD", 10);
            canvas.transform.SetParent(transform, false);
            Transform root = canvas.transform;

            // Red tint that fades after a hit. Behind everything else, never blocks touches.
            damageFlash = UiFactory.CreatePanel(root, "Damage Flash", new Color(0.8f, 0.05f, 0.05f, 0f)).GetComponent<Image>();
            UiFactory.Stretch(damageFlash.rectTransform, 0f);

            RectTransform healthBar = UiFactory.CreateBar(root, "Health Bar", new Vector2(440f, 44f),
                new Color(0f, 0f, 0f, 0.6f), new Color(0.8f, 0.2f, 0.2f), out healthFill);
            UiFactory.Place(healthBar, new Vector2(0f, 1f), new Vector2(40f, -40f));
            healthLabel = UiFactory.CreateLabel(healthBar, "Label", string.Empty, 30, TextAnchor.MiddleCenter, Color.white);
            UiFactory.Stretch(healthLabel.rectTransform, 0f);

            Text hint = UiFactory.CreateLabel(root, "Hint", "Reach the green zone to extract.", 28, TextAnchor.UpperLeft, UiFactory.TextColor);
            hint.rectTransform.sizeDelta = new Vector2(700f, 40f);
            UiFactory.Place(hint.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -94f));

            BuildInventory(root);

            toast = UiFactory.CreateLabel(root, "Toast", string.Empty, 40, TextAnchor.UpperCenter, UiFactory.TextColor);
            toast.rectTransform.sizeDelta = new Vector2(900f, 60f);
            UiFactory.Place(toast.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -160f));

            BuildExtraction(root);
            BuildResultPanel(root);
        }

        void BuildInventory(Transform root)
        {
            int count = inventory.Inventory.Capacity;
            float width = count * SlotSize + (count - 1) * SlotSpacing;

            var container = new GameObject("Inventory", typeof(RectTransform)).GetComponent<RectTransform>();
            container.SetParent(root, false);
            container.sizeDelta = new Vector2(width, SlotSize);
            UiFactory.Place(container, new Vector2(1f, 1f), new Vector2(-40f, -40f));

            slots = new SlotView[count];
            for (int i = 0; i < count; i++)
            {
                RectTransform border = UiFactory.CreatePanel(container, $"Slot {i + 1}", EmptySlotColor);
                border.sizeDelta = new Vector2(SlotSize, SlotSize);
                UiFactory.Place(border, new Vector2(0f, 1f), new Vector2(i * (SlotSize + SlotSpacing), 0f));

                RectTransform inner = UiFactory.CreatePanel(border, "Inner", UiFactory.PanelColor);
                UiFactory.Stretch(inner, 4f);

                Text itemName = UiFactory.CreateLabel(inner, "Name", string.Empty, 24, TextAnchor.MiddleCenter, UiFactory.TextColor);
                UiFactory.Stretch(itemName.rectTransform, 4f);
                itemName.resizeTextForBestFit = true;
                itemName.resizeTextMinSize = 12;
                itemName.resizeTextMaxSize = 26;

                Text itemCount = UiFactory.CreateLabel(inner, "Count", string.Empty, 28, TextAnchor.LowerRight, Color.white);
                UiFactory.Stretch(itemCount.rectTransform, 6f);

                slots[i] = new SlotView { Border = border.GetComponent<Image>(), Name = itemName, Count = itemCount };
            }
        }

        void BuildExtraction(Transform root)
        {
            var container = new GameObject("Extraction", typeof(RectTransform)).GetComponent<RectTransform>();
            container.SetParent(root, false);
            container.sizeDelta = new Vector2(760f, 110f);
            UiFactory.Place(container, new Vector2(0.5f, 0f), new Vector2(0f, 300f));
            extractionRoot = container.gameObject;

            extractionLabel = UiFactory.CreateLabel(container, "Label", "EXTRACTING", 40, TextAnchor.UpperCenter, Color.white);
            extractionLabel.rectTransform.sizeDelta = new Vector2(760f, 50f);
            UiFactory.Place(extractionLabel.rectTransform, new Vector2(0.5f, 1f), Vector2.zero);

            RectTransform bar = UiFactory.CreateBar(container, "Bar", new Vector2(700f, 36f),
                new Color(0f, 0f, 0f, 0.6f), new Color(0.3f, 0.85f, 0.4f), out extractionFill);
            UiFactory.Place(bar, new Vector2(0.5f, 0f), Vector2.zero);

            extractionRoot.SetActive(false);
        }

        void BuildResultPanel(Transform root)
        {
            RectTransform panel = UiFactory.CreatePanel(root, "Result", new Color(0f, 0f, 0f, 0.78f), true);
            UiFactory.Stretch(panel, 0f);
            resultPanel = panel.gameObject;

            resultTitle = UiFactory.CreateLabel(panel, "Title", string.Empty, 110, TextAnchor.MiddleCenter, Color.white);
            resultTitle.rectTransform.sizeDelta = new Vector2(1400f, 130f);
            UiFactory.Place(resultTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 300f));

            resultSubtitle = UiFactory.CreateLabel(panel, "Subtitle", string.Empty, 44, TextAnchor.MiddleCenter, UiFactory.TextColor);
            resultSubtitle.rectTransform.sizeDelta = new Vector2(1400f, 60f);
            UiFactory.Place(resultSubtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 200f));

            resultItems = UiFactory.CreateLabel(panel, "Items", string.Empty, 38, TextAnchor.UpperCenter, UiFactory.TextColor);
            resultItems.rectTransform.sizeDelta = new Vector2(1000f, 400f);
            UiFactory.Place(resultItems.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f));
            resultItems.rectTransform.pivot = new Vector2(0.5f, 1f);

            Button button = UiFactory.CreateButton(panel, "Continue", "Continue", new Vector2(520f, 120f), manager.ReturnToBase);
            UiFactory.Place((RectTransform)button.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -330f));

            resultPanel.SetActive(false);
        }

        void RefreshHealth(Health source)
        {
            healthFill.anchorMax = new Vector2(source.Fraction, 1f);
            healthLabel.text = $"HP {Mathf.CeilToInt(source.Current)} / {Mathf.CeilToInt(source.Max)}";
        }

        void RefreshInventory()
        {
            Inventory data = inventory.Inventory;
            for (int i = 0; i < slots.Length; i++)
            {
                ItemStack stack = data.GetSlot(i);
                if (stack.IsEmpty)
                {
                    slots[i].Border.color = EmptySlotColor;
                    slots[i].Name.text = string.Empty;
                    slots[i].Count.text = string.Empty;
                    continue;
                }

                slots[i].Border.color = RarityColors.Get(stack.Item.Rarity);
                slots[i].Name.text = stack.Item.DisplayName;
                slots[i].Count.text = stack.Count > 1 ? $"x{stack.Count}" : string.Empty;
            }
        }

        void OnPlayerDamaged(Health source, DamageInfo info)
        {
            Color color = damageFlash.color;
            color.a = 0.3f;
            damageFlash.color = color;
        }

        void OnCollected(ItemDefinition item, int count) =>
            ShowToast($"+{count} {item.DisplayName}", RarityColors.Get(item.Rarity));

        void OnNoRoom(ItemDefinition item) => ShowToast("Inventory full", BadColor);

        void ShowToast(string message, Color color)
        {
            toast.text = message;
            toast.color = color;
            toastUntil = Time.time + ToastSeconds;
        }

        void UpdateExtraction()
        {
            ExtractionZone active = null;
            foreach (ExtractionZone zone in zones)
            {
                if (zone != null && zone.PlayerInside && (active == null || zone.Progress01 > active.Progress01))
                    active = zone;
            }

            bool show = active != null && manager.State == RaidState.Running;
            if (extractionRoot.activeSelf != show)
                extractionRoot.SetActive(show);
            if (!show)
                return;

            extractionFill.anchorMax = new Vector2(active.Progress01, 1f);
            float remaining = active.HoldSeconds * (1f - active.Progress01);
            extractionLabel.text = $"EXTRACTING  {remaining:0.0}s";
        }

        void ShowResult(RaidResult result)
        {
            bool extracted = result.Outcome == RaidState.Extracted;

            resultTitle.text = extracted ? "EXTRACTED" : "YOU DIED";
            resultTitle.color = extracted ? GoodColor : BadColor;

            string subtitle = extracted ? "Loot secured in storage" : "Raid inventory lost";
            if (result.ItemsNotStored > 0)
                subtitle += $"  ({result.ItemsNotStored} did not fit)";
            if (result.XpEarned > 0)
                subtitle += $"\n+{result.XpEarned} XP  ({result.Kills} {(result.Kills == 1 ? "kill" : "kills")})";
            resultSubtitle.text = subtitle;

            var lines = new StringBuilder();
            foreach (ItemStack stack in result.Items)
            {
                string hex = ColorUtility.ToHtmlStringRGB(RarityColors.Get(stack.Item.Rarity));
                lines.Append($"<color=#{hex}>{stack.Item.DisplayName}</color>  x{stack.Count}\n");
            }

            resultItems.text = lines.Length > 0 ? lines.ToString() : "Nothing";

            toast.text = string.Empty;
            extractionRoot.SetActive(false);
            resultPanel.SetActive(true);
        }
    }
}
