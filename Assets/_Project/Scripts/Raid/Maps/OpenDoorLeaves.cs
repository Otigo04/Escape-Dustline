using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Door leaves of the Forest and the Quarry that stand open into the way and have no collision in their models
    // (tools/blender/forest/buildings.py and quarry/buildings.py: leaf). The ones that lie flat against a wall are left out.
    public static class OpenDoorLeaves
    {
        public readonly struct Leaf
        {
            public readonly Vector2 Hinge;
            public readonly float Width, Height, Yaw;

            public Leaf(float x, float z, float width, float height, float yaw)
            {
                Hinge = new Vector2(x, z);
                Width = width;
                Height = height;
                Yaw = yaw;
            }

            // The middle of the leaf in the space of its building; it runs along +x of its yaw.
            public Vector3 Center
            {
                get
                {
                    float r = Yaw * Mathf.Deg2Rad;
                    return new Vector3(Hinge.x + Mathf.Cos(r) * Width * 0.5f, Height * 0.5f, Hinge.y - Mathf.Sin(r) * Width * 0.5f);
                }
            }

            public Vector3 Size => new Vector3(Width, Height, 0.12f);
        }

        static readonly Leaf[] none = new Leaf[0];

        static readonly Dictionary<string, Leaf[]> byModel = new Dictionary<string, Leaf[]>
        {
            ["Forest_RangerHouse"] = new[] { new Leaf(-0.47f, -2.6f, 1.2f, 2.2f, 118f) },
            ["Forest_Boathouse"] = new[] { new Leaf(-3.12f, 1.56f, 1.5f, 2.45f, 242f), new Leaf(-3.12f, -1.56f, 1.5f, 2.45f, 118f) },
            ["Forest_HunterHut"] = new[] { new Leaf(1.37f, -1.45f, 1.1f, 2f, 24f) },
            ["Quarry_WeighHouse"] = new[] { new Leaf(2.195f, -1.53f, 1.5f, 2.1f, -88f) }
        };

        public static IEnumerable<string> Models => byModel.Keys;
        public static Leaf[] Of(string model) => byModel.TryGetValue(model, out Leaf[] leaves) ? leaves : none;
    }
}
