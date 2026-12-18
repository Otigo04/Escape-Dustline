using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Hub
{
    // The fixed part of the hub: raid gate, trader stalls and the elder stand where they always stand.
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
            public string Hair;
            public string Hat;
            public string Top;
            public string Pants;
            public int SkinTone;
            public int HairColor;
            // Extra clothes and props from the model (see Extra_* parts in tools/blender/make_character.py).
            public string[] Extras;
        }

        // ModelKey is the name of the model slot in HubConfig.
        public static readonly Structure[] Structures =
        {
            new Structure { Place = HubPlace.RaidGate, ModelKey = "raid_gate", Center = new Vector2(16f, 29.5f), Width = 8, Depth = 3 },
            new Structure { Place = HubPlace.Quartermaster, ModelKey = "stall", Center = new Vector2(6f, 21.5f), Width = 4, Depth = 3 },
            new Structure { Place = HubPlace.Tailor, ModelKey = "tailor", Center = new Vector2(26f, 21.5f), Width = 4, Depth = 3 },
            new Structure { Place = HubPlace.Elder, ModelKey = "elder", Center = new Vector2(16f, 22f), Width = 4, Depth = 4 },
        };

        public static readonly Npc[] Npcs =
        {
            new Npc { Id = "gatekeeper", DisplayName = "Gatekeeper", Place = HubPlace.RaidGate, Offset = new Vector2(-1.1f, -0.9f), Hair = "hair_buzz", Hat = "hat_helmet", Top = "top_black", Pants = "pants_black", SkinTone = 2, HairColor = 0, Extras = new[] { "Extra_Vest" } },
            new Npc { Id = "quartermaster", DisplayName = "Quartermaster", Place = HubPlace.Quartermaster, Offset = new Vector2(0f, 0.3f), Hair = "hair_short", Hat = "hat_cap", Top = "top_green", Pants = "pants_brown", SkinTone = 1, HairColor = 2, Extras = new[] { "Extra_Apron" } },
            new Npc { Id = "tailor", DisplayName = "Tailor", Place = HubPlace.Tailor, Offset = new Vector2(0.65f, 0.1f), Hair = "hair_bun", Hat = "", Top = "top_gold", Pants = "pants_black", SkinTone = 3, HairColor = 4, Extras = new[] { "Extra_Tape", "Extra_Glasses" } },
            new Npc { Id = "elder", DisplayName = "Camp Elder", Place = HubPlace.Elder, Offset = new Vector2(-0.9f, 0f), Hair = "hair_short", Hat = "hat_cowboy", Top = "top_basic", Pants = "pants_brown", SkinTone = 0, HairColor = 5, Extras = new[] { "Extra_Beard", "Extra_Scarf", "Extra_Cane" } },
        };

        // The cells nothing can be built on. A margin of one cell keeps the walkways around the structures free.
        public static IReadOnlyList<RectInt> Obstacles => obstacles ??= BuildObstacles();

        static List<RectInt> obstacles;

        public static RectInt FootprintOf(Structure s)
        {
            int x = Mathf.RoundToInt(s.Center.x - s.Width * 0.5f);
            int z = Mathf.RoundToInt(s.Center.y - s.Depth * 0.5f);
            return new RectInt(x, z, s.Width, s.Depth);
        }

        // Scenery props that stand on the plot (scene object "Hub Decor" in Base.unity: sandbags, lamps, crates, barrels, campfire).
        // Their cells are obstacles as well, so the player cannot build into them. Keep in step with the scene.
        public static readonly RectInt[] DecorAreas =
        {
            new RectInt(9, 26, 3, 5),    // left of the raid gate
            new RectInt(20, 26, 3, 5),   // right of the raid gate
            new RectInt(2, 20, 2, 4),    // left of the quartermaster
            new RectInt(9, 20, 2, 4),    // right of the quartermaster
            new RectInt(29, 20, 2, 4),   // right of the tailor
            new RectInt(22, 21, 2, 3),   // left of the tailor
            new RectInt(20, 15, 4, 4),   // camp fire with benches
        };

        static List<RectInt> BuildObstacles()
        {
            var list = new List<RectInt>(DecorAreas);
            foreach (Structure s in Structures)
            {
                RectInt r = FootprintOf(s);
                // keep the strip in front of the structure (toward the camera) free as well
                list.Add(new RectInt(r.xMin, r.yMin - 2, r.width, r.height + 2));
            }
            return list;
        }

        // Where the player appears when the hub opens.
        public static readonly Vector3 SpawnPoint = new Vector3(16f, 0.1f, 15f);
    }
}
