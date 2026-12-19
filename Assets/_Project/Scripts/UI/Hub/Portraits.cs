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
