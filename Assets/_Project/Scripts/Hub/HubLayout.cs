using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Hub
{
    // The fixed part of the hub: the player's tent and the signpost stand where they always stand.
    // The player's buildings and decorations go around them (their cells are obstacles of the base layout).
    // Coordinates are in meters on the plot, 1 cell = 1 m; the camera looks from (0,0) toward (+x,+z).
    public static class HubLayout
    {
        public struct Structure
        {
            public HubPlace Place;
            public string ModelKey;
            public Vector2 Center;
            public int Width;
            public int Depth;
        }

        public struct Npc
        {
            public string Id;
            public string DisplayName;
            public HubPlace Place;
            // Where the character stands, relative to the structure's center (meters).
            public Vector2 Offset;
            // Height of the floor there: the stalls stand on planks.
            public float Floor;
            public string Hair;
            public string Hat;
            public string Top;
            public string Pants;
            public int SkinTone;
            public int HairColor;
            // Extra clothes and props from the model (see Extra_* parts in tools/blender/make_character.py).
            public string[] Extras;
        }

        // ModelKey is the name of the model slot in HubConfig. A new camp is only the player's tent (with Mara beside it)
        // and the signpost that leads out to the raids; everything else has to be built.
        public static readonly Structure[] Structures =
        {
            new Structure { Place = HubPlace.RaidGate, ModelKey = "signpost", Center = new Vector2(16f, 29.5f), Width = 2, Depth = 1 },
            new Structure { Place = HubPlace.Elder, ModelKey = "home_tent", Center = new Vector2(19f, 19f), Width = 6, Depth = 4 },
        };

        // Who stands at the fixed structures.
        public static readonly Npc[] Npcs =
        {
            new Npc { Id = "elder", DisplayName = "Mara", Place = HubPlace.Elder, Offset = new Vector2(2.4f, -1.2f), Hair = "hair_short", Hat = "hat_cowboy", Top = "top_basic", Pants = "pants_brown", SkinTone = 0, HairColor = 5, Extras = new[] { "Extra_Beard", "Extra_Scarf", "Extra_Cane" } },
        };

        // Who moves in with a building the player puts up. Offset is from the building's center, before rotation.
        public static readonly Npc[] Staff =
        {
            new Npc { Id = "quartermaster", DisplayName = "Quartermaster", Place = HubPlace.Quartermaster, Offset = new Vector2(0f, 0.3f), Floor = 0.1f, Hair = "hair_short", Hat = "hat_cap", Top = "top_green", Pants = "pants_brown", SkinTone = 1, HairColor = 2, Extras = new[] { "Extra_Apron" } },
            new Npc { Id = "weapon_dealer", DisplayName = "Weapon Dealer", Place = HubPlace.WeaponDealer, Offset = new Vector2(0f, 0.3f), Floor = 0.1f, Hair = "hair_mohawk", Hat = "", Top = "top_basic", Pants = "pants_black", SkinTone = 2, HairColor = 1, Extras = new[] { "Extra_Apron" } },
            new Npc { Id = "armor_dealer", DisplayName = "Armor Dealer", Place = HubPlace.ArmorDealer, Offset = new Vector2(0f, 0.3f), Floor = 0.1f, Hair = "hair_buzz", Hat = "hat_helmet", Top = "top_green", Pants = "pants_brown", SkinTone = 3, HairColor = 0, Extras = new[] { "Extra_Beard" } },
            new Npc { Id = "scrap_dealer", DisplayName = "Scrap Dealer", Place = HubPlace.ScrapDealer, Offset = new Vector2(0f, 0.3f), Floor = 0.1f, Hair = "hair_long", Hat = "hat_goggles", Top = "top_gold", Pants = "pants_brown", SkinTone = 0, HairColor = 3, Extras = new[] { "Extra_Apron" } },
            new Npc { Id = "tailor", DisplayName = "Tailor", Place = HubPlace.Tailor, Offset = new Vector2(0.65f, 0.1f), Floor = 0.1f, Hair = "hair_bun", Hat = "", Top = "top_gold", Pants = "pants_black", SkinTone = 3, HairColor = 4, Extras = new[] { "Extra_Tape", "Extra_Glasses" } },
        };

        // The cells nothing can be built on. A margin in front of each structure keeps the way to it free.
        public static IReadOnlyList<RectInt> Obstacles => obstacles ??= BuildObstacles();

        static List<RectInt> obstacles;

        public static RectInt FootprintOf(Structure s)
        {
            int x = Mathf.RoundToInt(s.Center.x - s.Width * 0.5f);
            int z = Mathf.FloorToInt(s.Center.y - s.Depth * 0.5f);
            return new RectInt(x, z, s.Width, s.Depth);
        }

        static List<RectInt> BuildObstacles()
        {
            var list = new List<RectInt>();
            foreach (Structure s in Structures)
            {
                RectInt r = FootprintOf(s);
                // keep the strip in front of the structure (toward the camera) free as well
                list.Add(new RectInt(r.xMin, r.yMin - 2, r.width, r.height + 2));
            }
            return list;
        }

        // The gap in the far fence (x in meters) where the gate of Hub_Environment stands.
        public const float GateFrom = 12f, GateTo = 20f;

        // Where the player appears when the hub opens.
        public static readonly Vector3 SpawnPoint = new Vector3(16f, 0.1f, 14f);
    }
}
