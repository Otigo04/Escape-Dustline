#if UNITY_EDITOR
using System.Collections.Generic;

namespace Dustline.Raid
{
    // The pieces beyond the edge of the maps (tools/blender/make_border_kit.py writes the models and, with --sizes, these
    // measures): how far a piece reaches to its sides, to its front (-z) and back, how high it is, how many triangles.
    public static class MapBorderKit
    {
        public const string Folder = "Assets/_Project/Art/Models/Border/";

        public readonly struct Size
        {
            public readonly float Wide, Front, Back, High;
            public readonly int Triangles;

            public Size(float wide, float front, float back, float high, int triangles)
            {
                Wide = wide;
                Front = front;
                Back = back;
                High = high;
                Triangles = triangles;
            }

            public float Radius => (Wide + (Front + Back) * 0.5f) * 0.5f;
        }

        public static readonly Dictionary<string, Size> Sizes = new Dictionary<string, Size>
        {
            { "Oak", new Size(2.66f, 2.38f, 2.63f, 6.65f, 536) },
            { "Beech", new Size(2.08f, 1.67f, 1.69f, 8.9f, 444) },
            { "Birch", new Size(1.49f, 1.17f, 1.35f, 7.01f, 458) },
            { "Spruce_A", new Size(1.59f, 1.87f, 1.77f, 8.1f, 341) },
            { "Spruce_B", new Size(1.04f, 1.24f, 1.23f, 8.0f, 311) },
            { "Scots", new Size(2.13f, 1.79f, 1.24f, 7.9f, 444) },
            { "Snag", new Size(1.01f, 0.54f, 0.57f, 4.7f, 148) },
            { "Young_Leaf", new Size(0.93f, 0.72f, 0.65f, 3.4f, 275) },
            { "Young_Spruce", new Size(0.79f, 0.79f, 0.97f, 2.65f, 149) },
            { "Sapling", new Size(0.81f, 0.74f, 0.78f, 2.0f, 208) },
            { "Hazel", new Size(1.22f, 1.1f, 1.03f, 2.03f, 472) },
            { "Thorn", new Size(0.99f, 0.67f, 0.64f, 1.37f, 324) },
            { "Fern", new Size(0.76f, 0.7f, 0.68f, 0.46f, 128) },
            { "Bramble", new Size(1.11f, 0.97f, 0.99f, 0.74f, 288) },
            { "Grass", new Size(0.41f, 0.43f, 0.38f, 0.83f, 45) },
            { "Flowers", new Size(0.42f, 0.43f, 0.46f, 0.93f, 130) },
            { "Reed", new Size(0.59f, 0.33f, 0.33f, 1.41f, 122) },
            { "Rock_A", new Size(1.1f, 0.73f, 0.68f, 0.9f, 120) },
            { "Rock_B", new Size(1.01f, 0.78f, 0.62f, 0.86f, 160) },
            { "Outcrop", new Size(1.79f, 0.9f, 1.0f, 1.95f, 256) },
            { "Log", new Size(1.51f, 0.62f, 0.75f, 0.99f, 192) },
            { "Stump", new Size(0.73f, 0.77f, 0.62f, 0.55f, 126) },
            { "Roots", new Size(1.27f, 0.56f, 0.8f, 1.27f, 272) },
            { "Fence", new Size(1.32f, 0.16f, 0.26f, 1.12f, 196) },
            { "Fence_Broken", new Size(1.39f, 0.37f, 0.53f, 1.08f, 276) },
            { "Gate", new Size(1.7f, 0.16f, 0.1f, 1.38f, 488) },
            { "Wall", new Size(1.27f, 0.54f, 0.29f, 1.02f, 988) },
            { "Block", new Size(0.98f, 0.32f, 0.32f, 0.86f, 172) },
            { "Barrier", new Size(1.2f, 0.33f, 0.33f, 1.59f, 260) },
            { "Tree_Down", new Size(3.51f, 0.97f, 1.08f, 1.5f, 368) },
            { "Palm", new Size(2.32f, 2.27f, 2.46f, 6.4f, 352) },
            { "Jungle", new Size(3.38f, 3.15f, 2.24f, 7.63f, 499) },
            { "BigLeaf", new Size(1.08f, 1.19f, 0.78f, 1.58f, 144) },
            { "Container_A", new Size(3.08f, 1.22f, 1.22f, 2.58f, 608) },
            { "Container_B", new Size(3.08f, 1.22f, 1.22f, 2.58f, 608) },
            { "Container_C", new Size(3.08f, 1.22f, 1.22f, 2.58f, 608) },
            { "Container_Stack", new Size(3.22f, 1.33f, 1.43f, 5.14f, 1216) },
            { "Pallets", new Size(1.42f, 0.55f, 0.75f, 1.03f, 428) },
            { "Scrap", new Size(1.6f, 1.21f, 1.02f, 1.33f, 172) },
            { "Pipes", new Size(2.2f, 1.45f, 1.45f, 1.63f, 276) },
        };
    }
}
#endif
