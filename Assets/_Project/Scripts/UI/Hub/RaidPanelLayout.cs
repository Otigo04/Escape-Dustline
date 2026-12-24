using System.Collections.Generic;
using UnityEngine;

namespace Dustline.UI
{
    // The side panel of the raid window from top to bottom: picture with the name, the text, the loadout, day or night, the
    // buttons. Only the text gives way when the room is short: it ends after a whole line and scrolls for the rest. The
    // sizes are those of WorldMap.uss, so a test can add them up for every map and screen.
    public static class RaidPanelLayout
    {
        // flat phones get a lower picture and lower buttons
        public const float TightBelow = 800f;
        // letters of a description: three lines on a phone, whole on every screen
        public const int LongestDescription = 175;

        // The text of the panel: 29 px letters, and how wide one is on average with its spaces (Bebas Neue, on the safe side).
        public const float Line = 35f, Letter = 10.2f;
        // left and right of the text: the padding of the panel and the gutter of ScrollLook
        public const float SideRoom = 54f;
        public const float DescriptionGap = 8f, Fact = 38f;
        // the line under the loadout that says what a death can cost (GearLoss.Hint)
        public const float Risk = 32f;

        public static bool Tight(float height) => height < TightBelow;

        // What is left for the text in a window of this height, with everything else in its place. The summary under the
        // gear takes two lines on a narrow panel.
        public static float TextRoom(float height, bool open, float panelWidth)
        {
            bool tight = Tight(height);
            float room = height - (tight ? 138f : 158f) - (tight ? 92f : 104f) - 16f;
            if (open)
                room -= (tight ? 90f : 102f) + 122f + Risk + (panelWidth < 800f ? 2f : 1f) * Line;
            return room;
        }

        // The height of the text on screen: all of it if it fits, else down to the last place where a line ends.
        // breaks: the lower edges of all lines, from the top.
        public static float Snap(float room, IReadOnlyList<float> breaks)
        {
            if (breaks.Count == 0)
                return Mathf.Max(0f, room);
            if (breaks[breaks.Count - 1] <= room)
                return breaks[breaks.Count - 1];
            float best = 0f;
            foreach (float y in breaks)
                if (y <= room)
                    best = Mathf.Max(best, y);
            return best;
        }
    }
}
