using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    public enum CampSize { Small, Medium, Large }

    // What a raider camp is made of, per size: which piece stands where, where the crate, the alarm and the guards are. All in
    // metres round the middle of the camp, open to +z. The editor builds one prefab per size from it (RaiderCampBuilder),
    // RaiderCamps puts it on the map. Two pieces either touch or leave a metre for the player, and nothing stands closer than
    // a metre to the edge of the free ground a site has (RaiderCampTests).
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CampKits
    {
        public const string Watchpost = "Camp_Watchpost", Banner = "Camp_Banner", Siren = "Camp_Siren", Campfire = "Campfire";

        public readonly struct Piece
        {
            public readonly string Model;
            public readonly Vector2 At;
            public readonly float Yaw;

            public Piece(string model, float x, float z, float yaw = 0f)
            {
                Model = model;
                At = new Vector2(x, z);
                Yaw = yaw;
            }
        }

        public sealed class Kit
        {
            public CampSize Size;
            // radius of the free, level ground it needs, and how far its pieces reach
            public float Ground, Reach;
            public Piece[] Pieces;
            public Vector2 Fire;
            public Piece Crate, Siren;
            // container prefab; what lies in it is the business of its loot table
            public string Container;
            public Vector2[] Posts;
        }

        static readonly Kit[] kits =
        {
            new Kit
            {
                Size = CampSize.Small, Ground = 4.2f, Reach = 3.2f, Container = "Container_SupplyCrate",
                Fire = new Vector2(0.2f, 1.1f), Crate = new Piece("Crate", 1.5f, -1.35f, 270f), Siren = new Piece(Siren, -2.4f, 1.4f),
                Pieces = new[] { new Piece(Campfire, 0.2f, 1.1f), new Piece("Tent_Small", -1f, -1.2f), new Piece("Sandbags", 0.5f, 2.4f) },
                Posts = new[] { new Vector2(2.4f, 0.5f), new Vector2(-1.4f, 1.9f), new Vector2(2.5f, 1.6f) }
            },
            new Kit
            {
                Size = CampSize.Medium, Ground = 5f, Reach = 4.05f, Container = "Container_ArmoredCrate",
                Fire = new Vector2(0f, 0.75f), Crate = new Piece("Crate", 3.2f, -0.35f, 270f), Siren = new Piece(Siren, -3.3f, 1.4f),
                Pieces = new[]
                {
                    new Piece(Campfire, 0f, 0.75f), new Piece(Watchpost, -2.15f, -1.25f), new Piece("Tent_Small", 0.8f, -2.2f),
                    new Piece(Banner, 3.4f, -1.55f, 180f), new Piece("Sandbags", 2f, 2.1f), new Piece("Camp_Spikes", -1.35f, 2.87f)
                },
                Posts = new[] { new Vector2(2f, 0.7f), new Vector2(-1.9f, 1.1f), new Vector2(0.3f, 3.5f), new Vector2(-0.5f, -0.35f) }
            },
            new Kit
            {
                Size = CampSize.Large, Ground = 6.25f, Reach = 5.25f, Container = "Container_WeaponCase",
                Fire = new Vector2(0f, 1.9f), Crate = new Piece("Crate", 4.2f, 0.65f, 270f), Siren = new Piece(Siren, -4.4f, 1.2f),
                Pieces = new[]
                {
                    new Piece(Campfire, 0f, 1.9f), new Piece(Watchpost, -3.25f, -1.55f), new Piece("Tent_Small", -0.3f, -3.4f),
                    new Piece("Tent_Small", 2.5f, -2.6f), new Piece(Banner, 4.4f, 1.85f, 180f), new Piece("Camp_Table", -0.3f, -0.5f),
                    new Piece("Sandbags", 2f, 3.85f), new Piece("Camp_Spikes", -2.3f, 3.6f)
                },
                Posts = new[] { new Vector2(1.3f, 0.4f), new Vector2(-2.4f, 1.2f), new Vector2(2.6f, 1.6f), new Vector2(-0.1f, 3.5f) }
            }
        };

        public static IReadOnlyList<Kit> All => kits;

        public static Kit Of(CampSize size) => kits[(int)size];

        // Width and depth of what blocks the way; zero: one walks over it.
        public static Vector2 Footprint(string model)
        {
            switch (model)
            {
                case "Tent_Small": return new Vector2(1.8f, 2.6f);
                case "Sandbags": return new Vector2(2.4f, 0.4f);
                case Watchpost: return new Vector2(2.1f, 2.1f);
                case "Camp_Spikes": return new Vector2(2.3f, 0.5f);
                case "Camp_Table": return new Vector2(1.7f, 0.8f);
                case Banner: return new Vector2(0.4f, 0.4f);
                case Siren: return new Vector2(0.5f, 0.5f);
                case "Crate": return new Vector2(1.9f, 1f);
                default: return Vector2.zero;
            }
        }

        // The ground a piece takes, around the middle of the camp.
        public static Rect Area(in Piece piece)
        {
            Vector2 size = Footprint(piece.Model);
            if (Mathf.RoundToInt(piece.Yaw / 90f) % 2 != 0)
                size = new Vector2(size.y, size.x);
            return new Rect(piece.At - size * 0.5f, size);
        }
    }
}
