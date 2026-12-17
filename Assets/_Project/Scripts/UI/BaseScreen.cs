using System.Collections.Generic;
using System.Text;
using Dustline.Core;
using Dustline.Loot;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Dustline.UI
{
    // Minimum base screen for the vertical slice: shows the storage and starts the next raid.
    // The real base (buildings, upgrades) comes later. Texts are English (in-game labels).
    public class BaseScreen : MonoBehaviour
    {
        const int MaxListedStacks = 14;

        void Start()
        {
            UiFactory.EnsureEventSystem();

            Canvas canvas = UiFactory.CreateCanvas("Base UI", 0);
            canvas.transform.SetParent(transform, false);
            Transform root = canvas.transform;

            Text title = UiFactory.CreateLabel(root, "Title", "DUSTLINE", 110, TextAnchor.MiddleCenter, UiFactory.TextColor);
            title.rectTransform.sizeDelta = new Vector2(1400f, 140f);
            UiFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f));

            BuildStorage(root);

            Button start = UiFactory.CreateButton(root, "Start Raid", "Start Raid", new Vector2(600f, 160f), StartRaid);
            UiFactory.Place((RectTransform)start.transform, new Vector2(1f, 0.5f), new Vector2(-140f, 0f));
        }

        void BuildStorage(Transform root)
        {
            Inventory storage = SessionStash.Storage;

            RectTransform panel = UiFactory.CreatePanel(root, "Storage", UiFactory.PanelColor);
            panel.sizeDelta = new Vector2(760f, 700f);
            UiFactory.Place(panel, new Vector2(0f, 0.5f), new Vector2(100f, -40f));

            Text header = UiFactory.CreateLabel(panel, "Header", $"Storage  ({storage.UsedSlots} / {storage.Capacity} slots)", 44,
                TextAnchor.UpperLeft, UiFactory.TextColor);
            header.rectTransform.sizeDelta = new Vector2(700f, 60f);
            UiFactory.Place(header.rectTransform, new Vector2(0f, 1f), new Vector2(30f, -24f));

            Text list = UiFactory.CreateLabel(panel, "List", BuildStorageText(storage), 34, TextAnchor.UpperLeft, UiFactory.TextColor);
            list.rectTransform.sizeDelta = new Vector2(700f, 570f);
            UiFactory.Place(list.rectTransform, new Vector2(0f, 1f), new Vector2(30f, -100f));
        }

        static string BuildStorageText(Inventory storage)
        {
            List<ItemStack> stacks = storage.Snapshot();
            if (stacks.Count == 0)
                return "Empty. Extract loot from a raid to fill it.";

            var text = new StringBuilder();
            for (int i = 0; i < stacks.Count && i < MaxListedStacks; i++)
            {
                ItemStack stack = stacks[i];
                string hex = ColorUtility.ToHtmlStringRGB(RarityColors.Get(stack.Item.Rarity));
                text.Append($"<color=#{hex}>{stack.Item.DisplayName}</color>  x{stack.Count}\n");
            }

            if (stacks.Count > MaxListedStacks)
                text.Append($"... and {stacks.Count - MaxListedStacks} more");

            return text.ToString();
        }

        static void StartRaid() => SceneManager.LoadScene(SceneNames.Raid);
    }
}
