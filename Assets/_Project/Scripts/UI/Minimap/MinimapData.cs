using UnityEngine;

namespace Dustline.UI
{
    // A baked top-down picture of one raid map (Dustline > Bake Minimaps), loaded from Resources/Minimap/<scene>.
    public class MinimapData : ScriptableObject
    {
        public const string Folder = "Minimap";

        public Texture2D Map;
        // world x/z of the picture's center
        public Vector2 Center;
        // side length of the square picture in meters
        public float Size = 100f;
        // the game camera's yaw, which the picture is turned by
        public float Yaw = 45f;

        public static MinimapData Load(string sceneName) => Resources.Load<MinimapData>(Folder + "/" + sceneName);
    }
}
