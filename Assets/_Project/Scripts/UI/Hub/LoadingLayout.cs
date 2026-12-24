using UnityEngine;

namespace Dustline.UI
{
    // Where the painted loading picture (Resources/UI/splash, the logo is part of it) goes. It covers the screen like
    // "scale and crop", but it is moved and sized so that the whole logo stays on the screen: clear of the edges, of the
    // notch and of the bar at the bottom. No scene, so a test can check every screen shape.
    public static class LoadingLayout
    {
        public const float ArtAspect = 1920f / 1080f;
        // the logo with its rocks in the picture, 0 to 1 from the top left
        public static readonly Rect Logo = new Rect(0.309f, 0.043f, 0.382f, 0.412f);
        // free around the logo, and what bar and tip take at the bottom (Loading.uss), in panel units
        public const float Margin = 24f, BottomRoom = 200f;

        // The place of the picture on a screen of this size. top, side: what the notch takes (side: the larger one, the logo
        // stands in the middle).
        public static Rect Art(Vector2 screen, float top, float side)
        {
            float width = Mathf.Max(screen.x, screen.y * ArtAspect);
            // a notch at the top: larger, so the logo gets lower without a gap above the picture
            width = Mathf.Max(width, (top + Margin) / Logo.y * ArtAspect);
            // never so large that the logo does not fit (only on very narrow and very flat windows; the page shows there)
            width = Mathf.Min(width, Mathf.Max(1f, screen.x - 2f * (side + Margin)) / Logo.width);
            width = Mathf.Min(width, Mathf.Max(1f, screen.y - BottomRoom - top - Margin) / Logo.height * ArtAspect);

            float height = width / ArtAspect;
            float y = Mathf.Max((screen.y - height) * 0.5f, top + Margin - Logo.y * height);
            // too low for the picture: better a strip at the bottom, behind the bar, than one at the top
            if (height < screen.y)
                y = Mathf.Max(0f, top + Margin - Logo.y * height);
            return new Rect((screen.x - width) * 0.5f, y, width, height);
        }

        public static Rect LogoOn(Rect art) =>
            new Rect(art.x + Logo.x * art.width, art.y + Logo.y * art.height, Logo.width * art.width, Logo.height * art.height);
    }
}
