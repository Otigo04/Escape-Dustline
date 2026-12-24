using UnityEngine;

namespace Dustline.UI
{
    // The raid window: how large the map is, how large its signposts are, and how much width the side panel gets. In one
    // place, so a test can check on the usual screen shapes that no signpost covers another one or lies under the panel.
    public static class WorldMapLayout
    {
        public const float MapAspect = 16f / 9f;
        // the signposts end here (part of the map's width), so the panel may cover everything right of it
        public const float PinsEnd = 0.655f;
        public const float PanelMin = 600f, PanelMax = 860f;

        // A signpost with its pole, drawn for a map of DesignWidth and scaled with the real one. They stand as close as they
        // can: wider ones would touch.
        public const float DesignWidth = 1369f, SignWidth = 210f, SignHeight = 100f;
        public const float CampWidth = 186f, CampHeight = 50f, CampLift = 26f;

        public struct Sizes
        {
            public float MapWidth, MapHeight, Panel, Sign;
        }

        // The map is as tall as the window and keeps its shape, the panel takes the rest of the width. On a squarer screen
        // the map gets smaller instead of losing its right signposts under the panel.
        public static Sizes Fit(Vector2 room)
        {
            Sizes s;
            s.MapWidth = Mathf.Max(1f, Mathf.Min(room.y * MapAspect, (room.x - PanelMin) / PinsEnd));
            s.MapHeight = s.MapWidth / MapAspect;
            s.Panel = Mathf.Clamp(room.x - s.MapWidth * PinsEnd, PanelMin, PanelMax);
            s.Sign = s.MapWidth / DesignWidth;
            return s;
        }

        // The largest letters with which a name still fits on one line (Bebas Neue is about 0.41 em wide).
        public static float TitleSize(int letters, float width, float largest) =>
            Mathf.Clamp(width / (Mathf.Max(1, letters) * 0.42f), 30f, largest);
    }
}
