using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The faces of the people who talk (Resources/Portraits, rendered by Dustline > Render NPC Portraits).
    public static class Portraits
    {
        // The file name for a speaker: "Mara (radio)" and "Camp Elder" are both Mara.
        public static string KeyFor(string speaker)
        {
            if (string.IsNullOrEmpty(speaker))
                return null;
            if (speaker.StartsWith("Mara") || speaker == "Camp Elder")
                return "elder";
            return speaker.ToLowerInvariant().Replace(' ', '_');
        }

        // A round picture of the person who gives a quest, size in pixels. The drawn portraits show the whole upper body, here
        // only the head counts.
        public static VisualElement Round(string giver, float size, params string[] classes)
        {
            VisualElement frame = UiKit.Div(classes);
            frame.AddToClassList("npc-face");
            frame.pickingMode = PickingMode.Ignore;
            IStyle f = frame.style;
            f.width = f.height = size;
            f.flexShrink = 0f;
            f.overflow = Overflow.Hidden;
            f.backgroundColor = new Color(0.13f, 0.15f, 0.22f, 1f);
            f.borderTopLeftRadius = f.borderTopRightRadius = f.borderBottomLeftRadius = f.borderBottomRightRadius = size * 0.5f;
            f.borderTopWidth = f.borderBottomWidth = f.borderLeftWidth = f.borderRightWidth = Mathf.Max(2f, size * 0.035f);
            f.borderTopColor = f.borderBottomColor = f.borderLeftColor = f.borderRightColor = new Color(1f, 0.8f, 0.35f, 0.75f);
            var face = new VisualElement { name = "face", pickingMode = PickingMode.Ignore };
            face.style.position = Position.Absolute;
            face.style.unityBackgroundScaleMode = ScaleMode.ScaleToFit;
            frame.Add(face);
            ShowGiver(frame, giver);
            return frame;
        }

        // Changes the person of a round picture; hidden if there is none.
        public static void ShowGiver(VisualElement round, string giver)
        {
            VisualElement face = round.Q("face");
            bool found = !string.IsNullOrEmpty(giver) && Apply(face, Quests.QuestKinds.GiverName(giver));
            round.style.display = found ? DisplayStyle.Flex : DisplayStyle.None;
            // Mara's picture is a close-up already
            bool closeUp = giver == Quests.QuestKinds.Mara;
            face.style.width = face.style.height = Length.Percent(closeUp ? 100f : 170f);
            face.style.left = Length.Percent(closeUp ? 0f : giver == "weapon_dealer" ? -48f : -37f);
            face.style.top = Length.Percent(closeUp ? 0f : -2f);
        }

        // Sets the face as the element's background. False if there is none for this speaker.
        public static bool Apply(VisualElement element, string speaker)
        {
            string key = KeyFor(speaker);
            var texture = key != null ? Resources.Load<Texture2D>("Portraits/" + key) : null;
            element.style.backgroundImage = texture != null ? new StyleBackground(texture) : new StyleBackground(StyleKeyword.None);
            return texture != null;
        }
    }
}
