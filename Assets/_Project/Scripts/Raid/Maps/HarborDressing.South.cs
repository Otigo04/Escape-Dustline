using System.Collections.Generic;
using UnityEngine;
using Zone = Dustline.Raid.HarborZone;

namespace Dustline.Raid
{
    // The scenes of the south shore: the quay of the freighter, the shipyard, Cutters' Beach, the cannery and the jungle.
    // What grows without a tale of its own is in HarborDressing.Green.cs.
    public static partial class HarborDressing
    {
        static IEnumerable<Scene> Quays()
        {
            yield return new Scene("boarding_queue", Zone.Shipyard, -12.5f, -40f, "Boarding for the MS Halden, row A to F. They stood here for two nights and let the old ones sit.", (s, d) =>
            {
                for (int i = 0; i < 6; i++)
                    d.Chalk(i * 0.8f - 2f, 0.9f, 0.5f, 0.08f);
                d.Bench(0f, 0f, 3f);
                d.Case(-0.9f, 0.44f, 0f, "leather", 5f);
                d.Case(0.5f, 0.44f, 0f, "coral", -9f, 0.5f);
                d.Case(-2.2f, 0f, 0.1f, "blue", 30f);
                d.Teddy(0f, 0.44f, 0f, "cream");
                d.Solid(0f, 0f, 3f, 0.4f, 0.6f);
                s.P("Prop_Signs_C", 4f, 0.4f);
            });
            yield return new Scene("thermos_line", Zone.Shipyard, -2.5f, -44.4f, "Tea for whoever waits. The thermos went from hand to hand and came back full.", (s, d) =>
            {
                d.Table(0f, 0f, 1.6f, 0.7f, "wood");
                d.Drum(-0.4f, 0.74f, 0f, 0.09f, 0.34f, "teal", 8);
                for (int i = 0; i < 5; i++)
                    d.Cup(i * 0.17f - 0.1f, 0.74f, i % 2 * 0.2f - 0.1f, i % 2 == 0 ? "white" : "sky");
                s.P("Prop_Crates_B", -5.4f, -0.1f, 14f);
                s.P("Prop_Umbrella", 2.2f, 0f);
            });
            yield return new Scene("cargo_nobody", Zone.Shipyard, 15f, -43f, "Cargo without an address. It says: to whoever is hungry, love, H.", (s, d) =>
            {
                s.P("Prop_Crates_A", 0f, 0f, 0f);
                s.P("Prop_Cans_B", 3f, 0.3f);
                s.P("Prop_Forklift", 8f, 0.6f, 70f);
            });
            yield return new Scene("goodbye_wall", Zone.Shipyard, -44f, -41f, "See you on board, in forty handwritings. A child has added: which one is ours?", (s, d) =>
            {
                Wall(s, d, "Prop_Mural_B", 0f, 0f, 0f);
                d.Box(-2.7f, 0f, -0.2f, 0.4f, 0.4f, 0.4f, "wood_l", 12f);
                s.P("Prop_Planter_A", 2.8f, 0.3f);
            });
            yield return new Scene("crane_cafe", Zone.Shipyard, -54f, -42f, "Coffee for the crane man goes up on a rope. The cup comes down with a drawing in it.", (s, d) =>
            {
                s.P("Prop_CafeTable", 0f, 0f, 10f);
                s.P("Prop_Barrels_B", 0.1f, -2.4f, 30f);
                s.P("Prop_Ropes_A", 3f, 0.4f);
            });
            yield return new Scene("lost_property", Zone.Shipyard, 23f, -46f, "Gloves, left. Forty-one of them. Somewhere is a man with forty-one right ones.", (s, d) =>
            {
                d.Bar(-1.4f, 1.6f, 0f, 1.4f, 1.6f, 0f, 0.05f, "rope");
                d.Pole(-1.4f, 0f, 1.65f);
                d.Pole(1.4f, 0f, 1.65f);
                string[] colors = { "coral", "teal", "black", "banana", "white", "leather", "blue" };
                for (int i = 0; i < 9; i++)
                    d.Box(i * 0.3f - 1.2f, 1.34f, 0f, 0.14f, 0.24f, 0.05f, colors[i % 7], 0f, 0f, i * 5f - 20f);
                d.Solid(0f, 0f, 3f, 0.3f, 1.6f);
                s.P("Prop_Bin", 3f, 0.2f);
            });
        }

        static IEnumerable<Scene> Yard()
        {
            yield return new Scene("welders_stars", Zone.Shipyard, -30f, -47f, "On the plate he has welded the stars, from memory, for his daughter. Two are his own.", (s, d) =>
            {
                s.P("Prop_Weld", -0.4f, 0.2f);
                d.Box(2.6f, 0f, 0.2f, 1.8f, 1.6f, 0.08f, "steel_d", 0f, 8f);
                for (int i = 0; i < 9; i++)
                    d.Box(2f + i * 5 % 7 * 0.2f, 0.4f + i * 3 % 5 * 0.24f, 0.14f - i * 3 % 5 * 0.033f, 0.05f, 0.05f, 0.03f, "banana", 0f, 8f, 45f);
                d.Solid(2.6f, 0.2f, 1.8f, 0.4f, 1.6f);
            });
            yield return new Scene("yard_plates", Zone.Shipyard, -40.8f, -50.6f, "Plates for the hull, numbered. Number 212 has become a table and does not regret it.", (s, d) =>
            {
                for (int i = 0; i < 4; i++)
                    d.Box(i % 2 * 0.1f, i * 0.09f, i % 3 * 0.08f, 2.8f, 0.08f, 1.6f, i % 2 == 0 ? "steel" : "rust", i * 3f - 4f);
                d.Solid(0f, 0f, 2.9f, 1.8f, 0.5f);
                s.P("Prop_Barrels_A", 4f, 0.4f, 50f);
                s.P("Prop_Weld", -5f, 0.6f, 20f);
            });
            yield return new Scene("scaffold_lunch", Zone.Shipyard, -20f, -54f, "The lunch break is still up there: four sandwiches, one bitten.", (s, d) =>
            {
                s.P("Prop_Scaffold_4", -0.3f, -1.2f, 0f);
                s.P("Prop_Scaffold_4", -9.9f, -1.5f, 0f);
                s.P("Prop_Timber", 6.3f, -1.8f, 30f);
            });
            yield return new Scene("rib_rest", Zone.Shipyard, -50.4f, -56.9f, "Ribs of a ship that would have been called Patience.", (s, d) =>
            {
                for (int i = 0; i < 4; i++)
                {
                    float z = i * 0.8f - 1.2f;
                    d.Bar(-1.3f, 0.1f, z, -0.7f, 0f, z, 0.16f, "wood");
                    d.Bar(-0.7f, 0f, z, 0.7f, 0f, z, 0.16f, "wood");
                    d.Bar(0.7f, 0f, z, 1.3f, 1f, z, 0.16f, "wood");
                    d.Bar(1.3f, 1f, z, 1.4f, 1.9f, z, 0.16f, "wood_l");
                }
                d.Solid(0.3f, 0f, 2.6f, 2.8f, 1f);
                s.P("Prop_Crates_A", 5f, 0f, 20f);
            });
            yield return new Scene("propeller_wish", Zone.Shipyard, -9f, -60f, "One turns it once and wishes something. The bearing is worn out, the wishes were many.", (s, d) =>
            {
                s.P("Prop_Propeller", 0f, 0f, 90f);
                s.P("Prop_Ropes_B", 0f, -4.6f, 40f);
                Coil(d, -1.8f, 1.6f, 0.4f, "rope");
            });
            yield return new Scene("christening", Zone.Shipyard, -9f, -72f, "The bottle for the christening hangs ready. It has been replaced twice, it was hot.", (s, d) =>
            {
                d.Pole(0f, 0f, 2.8f, "wood");
                d.Bar(0f, 2.75f, 0f, -1f, 2.75f, 0f, 0.08f, "wood");
                d.Bar(-0.95f, 1.8f, 0f, -0.95f, 2.75f, 0f, 0.02f, "rope");
                d.Bottle(-0.95f, 1.5f, 0f);
                d.Bunting(0f, 2.7f, 0f, 0.4f, 2.2f, 5.4f, 9, "coral", "banana", "teal_l");
                d.Pole(0.4f, 5.4f, 2.3f);
                s.P("Prop_Timber", 0.6f, -4f, 90f);
            });
            yield return new Scene("sail_sheets", Zone.Shipyard, -38f, -85f, "New sails, stretched to dry. One of them has a goal painted on it.", (s, d) =>
            {
                d.Pole(-2.2f, 0f, 2.6f);
                d.Pole(2.2f, 0f, 2.6f);
                d.Washing(-2.2f, 2.5f, 0f, 2.2f, 2.5f, 0f, "bbb", "white", "tent_o", "cloth_w");
                s.P("Prop_Crates_A", 0f, -3.6f, 0f);
            });
            yield return new Scene("yard_dog", Zone.Shipyard, -17f, -84f, "Beware of the dog. Below it, smaller: he is shy.", (s, d) =>
            {
                d.Box(0f, 0f, 0f, 1f, 0.7f, 1.2f, "hull");
                d.Box(-0.28f, 0.72f, 0f, 0.8f, 0.07f, 1.4f, "wood_d", 0f, 0f, 32f);
                d.Box(0.28f, 0.72f, 0f, 0.8f, 0.07f, 1.4f, "wood_d", 0f, 0f, -32f);
                d.Box(0f, 0.05f, -0.61f, 0.44f, 0.5f, 0.02f, "black");
                d.Solid(0f, 0f, 1.1f, 1.3f, 1f);
                d.Plate(-0.9f, 0f, -0.9f, null, "steel");
                s.P("Prop_Tent", 5f, 0f, 60f);
                s.P("Prop_Barrels_B", -5f, 0.6f, 0f);
            });
            yield return new Scene("spring_paint", Zone.Shipyard, -54.6f, -69.8f, "Rust protection in pink. It was cheap, and then everybody liked it.", (s, d) =>
            {
                for (int i = 0; i < 5; i++)
                    d.Drum(i % 3 * 0.42f - 0.42f, i / 3 * 0.42f, i / 3 * 0.1f, 0.19f, 0.4f, i == 3 ? "steel" : "pink", 9);
                Stain(d, 0.2f, -0.9f, 0.7f, "pink");
                d.Solid(0f, 0f, 1.3f, 0.5f, 0.8f);
                s.P("Prop_Anchor", 0.5f, 5.3f, 60f);
                s.P("Prop_Weld", 0f, -5f, 90f);
            });
            yield return new Scene("keel_chess", Zone.Shipyard, -34f, -79.4f, "Bolts against nuts. The nuts are three moves from winning and one shift short.", (s, d) =>
            {
                d.Crate(0f, 0f, 0.8f, 0.7f, 0.8f, "wood_l", 6f);
                d.Chess(0f, 0.7f, 0f, 6f);
                d.Stool(0.9f, 0.1f, "teal");
                d.Stool(-0.9f, -0.1f, "coral");
                s.P("Prop_Barrels_A", 3f, 0.6f, 20f);
            });
            yield return new Scene("template_loft", Zone.Shipyard, -38f, -57.6f, "Wooden templates, every curve of her. Hung up side by side they look like a wave.", (s, d) =>
            {
                for (int i = 0; i < 6; i++)
                    d.Box(i * 0.5f - 1.25f, 0f, 0f, 0.44f, 1.1f + Mathf.Sin(i * 1.1f) * 0.4f, 0.08f, i % 2 == 0 ? "wood_l" : "deck", 0f, 7f);
                d.Solid(0f, 0f, 3.1f, 0.4f, 1.4f);
            });
            yield return new Scene("rivet_buckets", Zone.Shipyard, -17.6f, -47.6f, "Rivets by length, and one bucket of rivets that had other plans.", (s, d) =>
            {
                for (int i = 0; i < 4; i++)
                    Bucket(d, i * 0.42f - 0.63f, 0f, i == 3 ? "pink" : "steel_d", i == 3 ? "brass" : "iron");
                d.Solid(0f, 0f, 1.7f, 0.4f, 0.4f);
                s.P("Prop_Crates_A", 2.1f, 0.8f, 8f);
            });
        }

        static IEnumerable<Scene> Beach()
        {
            yield return new Scene("cutters_fire", Zone.CuttersBeach, -77.6f, -76f, "They cut ships by day and sang by night. The songs were about ships that are whole.", (s, d) =>
            {
                s.P("Prop_Campfire", 0f, 0f);
                s.P("Wild_Driftwood_A", 3.1f, -0.8f, 70f);
                s.P("Wild_Driftwood_B", -2.6f, -0.5f, 110f);
                s.Smoke(0f, 0.9f, 0f);
                d.Pot(1.1f, 0f, -1.1f, "iron");
            });
            yield return new Scene("plate_rows", Zone.CuttersBeach, -103.1f, -78.5f, "Pieces of a liner in the order of the alphabet. Somebody wanted to build her again.", (s, d) =>
            {
                for (int i = 0; i < 5; i++)
                {
                    d.Box(i * 0.9f - 1.8f, 0f, 0f, 0.1f, 1.2f + i % 3 * 0.3f, 1.9f, i % 2 == 0 ? "hull" : "white", 0f, 0f, -14f);
                    d.Drum(i * 0.9f - 1.95f, 0.8f, 0.2f, 0.17f, 0.04f, "glass", 8, 0f);
                }
                d.Solid(0f, 0f, 4.2f, 1.9f, 1.4f);
                s.P("Wild_Rocks_A", -1f, 3.1f, 40f);
            });
            yield return new Scene("sand_ship", Zone.CuttersBeach, -97.2f, -86.4f, "A ship of sand, true to scale. The tide has asked for it eleven times and gets a no.", (s, d) =>
            {
                d.Box(0f, 0f, 0f, 2.6f, 0.34f, 0.8f, "sand_d");
                d.Box(0.3f, 0.34f, 0f, 1.2f, 0.26f, 0.5f, "sand_d");
                d.Drum(0.3f, 0.6f, 0f, 0.14f, 0.3f, "sand", 7);
                d.Bar(-0.9f, 0.34f, 0f, -0.9f, 1f, 0f, 0.03f, "wood_l");
                d.Box(-0.76f, 0.78f, 0f, 0.26f, 0.18f, 0.02f, "coral");
                d.Solid(0f, 0f, 2.6f, 0.85f, 0.6f);
                Bucket(d, -1.9f, 0.4f, "coral");
                s.P("Prop_Umbrella", 2.8f, 0.8f);
            });
            yield return new Scene("whale_bones", Zone.CuttersBeach, -75.4f, -55f, "The bones were here before the harbor. It was built around them, one does not argue.", (s, d) =>
            {
                s.P("Wild_WhaleBones", -0.4f, 3.1f, 20f);
                s.P("Wild_Rocks_B", 2.4f, 4.5f, 10f);
            });
            yield return new Scene("surf_club", Zone.CuttersBeach, -69.4f, -76f, "The surf club has two members and no waves. The meetings were legendary.", (s, d) =>
            {
                s.P("Prop_Surfboard", -1f, -1.3f, 20f);
                s.P("Prop_Surfboard", 1.6f, 2f, -14f);
                d.DeckChair(0.4f, -1.8f, 0f, "tent_o");
                s.P("Prop_Barrels_A", 4.6f, 1.7f, 0f);
            });
            yield return new Scene("sub_garden", Zone.CuttersBeach, -78.6f, -50f, "The submarine's crew planted sea holly on the bow. For camouflage, it says in the log.", (s, d) =>
            {
                s.P("Wild_Driftwood_B", -0.1f, 0.2f);
                s.P("Wild_Reeds", 3.6f, -2f);
                s.P("Prop_LifeRing", -3.7f, 0.2f, 20f);
            });
            yield return new Scene("treasure_hole", Zone.CuttersBeach, -72.2f, -91.4f, "They dug for the treasure for a summer. In the hole lies an IOU.", (s, d) =>
            {
                Stain(d, 0f, 0f, 1f, "soil_d", 0.012f);
                d.Drum(1.6f, 0f, 0.3f, 0.7f, 0.5f, "sand_d", 8);
                d.Drum(1.6f, 0.5f, 0.3f, 0.35f, 0.3f, "sand", 7);
                d.Solid(1.6f, 0.3f, 1.2f, 1.2f, 0.6f);
                d.Bar(1.5f, 0.5f, 0.1f, 1.9f, 1.7f, 0.2f, 0.05f, "wood_l");
                d.Box(0f, 0.013f, 0f, 0.2f, 0.01f, 0.28f, "paper", 30f);
                s.P("Wild_Rocks_C", 10f, 0.4f, 0f);
            });
            yield return new Scene("drift_gallery", Zone.CuttersBeach, -110f, -56f, "Driftwood with names. This one is called Aunt, one sees it at once.", (s, d) =>
            {
                s.P("Wild_Driftwood_C", -1.8f, -0.9f, 30f);
                s.P("Wild_Rocks_A", 0.4f, -10.7f, 120f);
                d.Box(1.6f, 0f, 0.8f, 0.05f, 0.7f, 0.05f, "wood_d");
                d.Box(1.6f, 0.6f, 0.76f, 0.5f, 0.2f, 0.03f, "paper", 8f);
            });
            yield return new Scene("cutters_tent", Zone.CuttersBeach, -96f, -78.6f, "Gloves on, boots off. Whoever slept here trusted the wreck next door.", (s, d) =>
            {
                s.P("Prop_Tent", 0f, 0f, 200f);
                d.Shoes(1.9f, -1.4f, 20f, "leather");
                s.P("Prop_Barrels_B", 3.4f, 1.6f, 40f);
            });
            yield return new Scene("tide_table", Zone.CuttersBeach, -60.2f, -46.9f, "High tide, low tide, tide of visitors. The last column is zeros, and then one: you.", (s, d) =>
            {
                d.Board(0f, 0f, 0f, 1.6f, 1.1f, "blue", "white", "white", "white", "banana");
                s.P("Prop_Fence_4", -15.3f, 2.6f, 4f);
                s.P("Prop_Bench", 0.4f, -3.3f, 0f);
            });
            yield return new Scene("south_dunes", Zone.CuttersBeach, -92f, -90.6f, "Behind this dune one cannot hear the harbor. There is a hollow in the shape of two people.", (s, d) =>
            {
                s.P("Wild_Reeds", 3.9f, -2f, 0f);
                s.P("Wild_Reeds", -5.1f, -1.5f);
                s.P("Wild_Rocks_B", -0.5f, 1.3f, 70f);
            });
            yield return new Scene("message_stones", Zone.CuttersBeach, -60.8f, -56f, "Stones in the sand, large enough for a plane: WE ARE FINE, SEND LEMONS.", (s, d) =>
            {
                for (int i = 0; i < 9; i++)
                    d.Drum(Mathf.Sin(i * 0.8f) * 0.5f, 0f, i * 0.34f - 1.4f, 0.15f, 0.12f, i % 2 == 0 ? "white" : "bone", 6);
                s.P("Wild_Rocks_C", 7.6f, -4.7f, 30f);
            });
            yield return new Scene("captains_bath", Zone.CuttersBeach, -91.9f, -64f, "The bath of the first class. The tide fills it at six, bring a towel.", (s, d) =>
            {
                d.Box(0f, 0.1f, 0f, 1.8f, 0.5f, 0.8f, "white");
                d.Box(0f, 0.6f, 0f, 1.6f, 0.02f, 0.62f, "sky");
                d.Box(-0.8f, 0.6f, 0f, 0.08f, 0.24f, 0.08f, "brass");
                d.Solid(0f, 0f, 1.8f, 0.8f, 0.7f);
            });
            yield return new Scene("crab_parliament", Zone.CuttersBeach, -105f, -70.1f, "Four crabs around a tin. The motion has been before the house since low tide.", (s, d) =>
            {
                Can(d, 0f, 0f, 0f, "hazard");
                for (int i = 0; i < 4; i++)
                {
                    Vector2 seat = Off(0.8f + i % 2 * 0.15f, 0f, i * 90f + 20f);
                    s.Props.Add(new HarborLayout.Prop("Wild_Crab", s.At.x + seat.x, s.At.y + seat.y, i * 90f + 110f));
                }
            });
            yield return new Scene("last_sandcastle", Zone.CuttersBeach, -101.4f, -45.8f, "A castle with a moat, a flag and a mooring for liners. High water respects it, so far.", (s, d) =>
            {
                d.Drum(0f, 0f, 0f, 0.9f, 0.35f, "sand", 9);
                d.Drum(0f, 0.35f, 0f, 0.5f, 0.4f, "sand", 8);
                for (int i = 0; i < 4; i++)
                    d.Drum(i % 2 * 1f - 0.5f, 0.35f, i / 2 * 1f - 0.5f, 0.16f, 0.5f, "bone", 7);
                d.Pole(0f, 0f, 1.5f);
                d.Box(0.18f, 1.25f, 0f, 0.34f, 0.2f, 0.02f, "coral");
                d.Solid(0f, 0f, 1.7f, 1.7f, 0.8f);
            });
        }

        static IEnumerable<Scene> Factory()
        {
            yield return new Scene("can_pyramid", Zone.FishFactory, -2f, -52f, "A pyramid for the works anniversary. The last can is missing, it is behind the third machine.", (s, d) =>
            {
                for (int y = 0; y < 5; y++)
                    for (int i = 0; i < 5 - y; i++)
                        Label(d, i * 0.42f - (4 - y) * 0.21f, y * 0.4f, 0f, 0.2f, 0.4f, (i + y) % 3 == 0 ? "red" : (i + y) % 3 == 1 ? "teal" : "banana");
                d.Solid(0f, 0f, 2.1f, 0.45f, 1.6f);
                s.P("Prop_Cans_A", 4f, 0.6f);
            });
            yield return new Scene("shift_clock", Zone.FishFactory, 9f, -53f, "Three sardines on the clock. When all three look up it is time to go home.", (s, d) =>
            {
                d.Board(0f, 0f, 0f, 1.6f, 1f, "white", "red", "teal", "black");
                for (int i = 0; i < 3; i++)
                    Fish(d, i * 0.5f - 0.5f, 1.82f, 0f, 0.4f, "fish", i * 30f);
                s.P("Prop_HandCart", 3.6f, 0.2f, 75f);
                s.P("Prop_Pots_B", 9f, 0.4f, 20f);
            });
            yield return new Scene("label_artist", Zone.FishFactory, -2.8f, -64f, "He drew each sardine with another face. The third from the left is the director.", (s, d) =>
            {
                d.Table(0f, 0f, 0.8f, 1.8f, "wood_l");
                for (int i = 0; i < 5; i++)
                    d.Box(0f, 0.745f + i * 0.004f, i * 0.32f - 0.64f, 0.4f, 0.004f, 0.24f, i % 2 == 0 ? "banana" : "sky", i * 6f);
                d.Chair(-0.8f, 0f, 270f);
                s.P("Prop_Cans_B", 0.4f, -5f, 90f);
                s.P("Prop_Crates_B", 0.4f, 5.2f, 90f);
            });
            yield return new Scene("ice_slide", Zone.FishFactory, -3f, -80.2f, "Waste ice from the cold store. In August the whole street was on it, on trays.", (s, d) =>
            {
                for (int i = 0; i < 4; i++)
                    d.Box(0f, 0f, i * 0.8f - 1.2f, 1.6f, 1.1f - i * 0.25f, 0.82f, i % 2 == 0 ? "ice" : "white");
                d.Solid(0f, 0f, 1.6f, 3.2f, 0.9f);
                d.Box(0f, 1.12f, -1.2f, 0.7f, 0.04f, 0.5f, "red", 20f);
                s.P("Prop_Barrels_A", 0.4f, -7f, 0f);
            });
            yield return new Scene("smoke_break", Zone.FishFactory, 26.2f, -64f, "A bench, an ashtray, a view of the jungle. It was a wall when the bench was put here.", (s, d) =>
            {
                s.P("Prop_Bench", -1.8f, 2.6f, 90f);
                s.P("Prop_Bin", -1.7f, 3.9f);
                s.P("Prop_Cans_A", 3.1f, -6f, 90f);
                s.P("Prop_Crates_A", 3.3f, -12.7f, 90f);
            });
            yield return new Scene("fish_heads", Zone.FishFactory, 12f, -90.4f, "Heads on the left, tails on the right, regrets in the middle.", (s, d) =>
            {
                d.Crate(-1.2f, 0f, 1.2f, 0.7f, 0.9f, "sky", 0f, 0f, "fish_d");
                d.Crate(1.2f, 0f, 1.2f, 0.7f, 0.9f, "coral", 0f, 0f, "fish");
                d.Flowers(0f, 0f, 0f, "blossom", "white");
                s.P("Prop_WaterTank", 6.6f, 0f);
                s.P("Prop_Barrels_B", -7f, 0f, 15f);
            });
        }

        static IEnumerable<Scene> Forest()
        {
            yield return new Scene("jungle_gate", Zone.Jungle, 31f, -30f, "PLEASE DO NOT FEED THE FOREST. Somebody did.", (s, d) =>
            {
                s.P("Prop_Signs_A", 0f, 0f, 90f);
                s.P("Wild_Roots_A", 2.5f, -0.4f, 20f);
                s.P("Wild_Banana_A", 4f, -3f, 0f);
                d.Box(0.7f, 0.004f, 0.6f, 1.6f, 0.02f, 0.3f, "leaf_l", 40f);
            });
            yield return new Scene("banana_count", Zone.Jungle, 36.2f, -58.9f, "Freight papers: 212,000 bananas. Counted on arrival: one forest.", (s, d) =>
            {
                s.P("Wild_Parrot_Sit", 1.8f, -1.6f, 230f);
                s.P("Wild_BananaPile", 0f, 0.4f, 20f);
                d.Table(3f, 0.4f, 1f, 0.7f, "wood");
                Bananas(d, 3f, 0.74f, 0.4f, 30f);
                d.Box(2.7f, 0.745f, 0.3f, 0.22f, 0.02f, 0.3f, "paper", 12f);
            });
            yield return new Scene("orchid_shop", Zone.Jungle, 56f, -26f, "Take what you like. The price is a compliment, said aloud, to the plant.", (s, d) =>
            {
                d.Table(0f, 0f, 2.4f, 0.7f, "deck");
                string[] blooms = { "orchid", "hibiscus", "blossom", "banana", "orchid" };
                for (int i = 0; i < 5; i++)
                    d.Flowers(i * 0.46f - 0.92f, 0.74f, 0f, blooms[i], i % 2 == 0 ? "coral" : "teal");
                s.P("Wild_Flower_A", 4f, 0.6f, 0f);
                s.P("Wild_Mushrooms_A", -3.4f, 1.2f, 0f);
            });
            yield return new Scene("fruit_ladder", Zone.Jungle, 32.6f, -90f, "The ladder leads into a tree that was not there when it was put up.", (s, d) =>
            {
                s.P("Wild_Tree_C", 0f, 0f, 0f);
                foreach (int a in new[] { -1, 1 })
                    d.Bar(a * 0.25f, 0f, -1.7f, a * 0.25f, 3f, -0.6f, 0.07f, "wood_l");
                for (int i = 1; i < 7; i++)
                    d.Bar(-0.25f, i * 0.42f, -1.7f + i * 0.154f, 0.25f, i * 0.42f, -1.7f + i * 0.154f, 0.05f, "wood_l");
                d.Solid(0f, -1.2f, 0.7f, 1.2f, 2.6f);
            });
            yield return new Scene("tea_of_the_castaways", Zone.Jungle, 46.7f, -62.8f, "Four of the crew stayed the first winter. The cups hang on lianas, for order.", (s, d) =>
            {
                s.P("Wild_Parrot_Sit", 2f, -1.6f, 40f);
                s.P("Prop_Hammock", 0f, 0f, 14f);
                s.P("Prop_Campfire", 4.3f, -0.3f);
                s.P("Wild_Lianas_A", -0.7f, -1f, 0f);
                d.Cup(2.2f, 0f, 0.8f, "teal_l");
            });
            yield return new Scene("steamer_piano", Zone.Jungle, 62f, -84f, "The ship's piano. A fern plays the bass, slowly.", (s, d) =>
            {
                s.P("Wild_Parrot_Sit", -1.8f, -1.4f, 150f);
                d.Box(0f, 0f, 0f, 1.5f, 1.2f, 0.6f, "wood_d", -8f);
                d.Box(0f, 0.7f, -0.42f, 1.4f, 0.1f, 0.3f, "wood_d", -8f);
                d.Box(0f, 0.8f, -0.44f, 1.3f, 0.02f, 0.2f, "white", -8f);
                for (int i = 0; i < 9; i++)
                    d.Box(i * 0.14f - 0.56f, 0.82f, -0.38f - (i - 4) * 0.02f, 0.05f, 0.02f, 0.12f, "black", -8f);
                d.Solid(0f, -0.1f, 1.6f, 0.9f, 1.2f, -8f);
                d.Stool(0f, -1.1f);
                s.P("Wild_Fern_C", 1.8f, 0.5f, 0f);
                s.P("Wild_Mushrooms_B", -2.2f, 0.6f, 0f);
            });
            yield return new Scene("lifeboat_pond", Zone.Jungle, 88f, -84.4f, "Lifeboat 3. It has saved eleven orchids so far.", (s, d) =>
            {
                s.P("Ship_Rowboat_B", 0f, 0f, 72f, 0.05f);
                for (int i = 0; i < 5; i++)
                    d.Flowers(i * 0.6f - 1.2f, 0.5f, i * 0.18f - 0.36f, i % 2 == 0 ? "orchid" : "hibiscus", "coconut");
                s.P("Wild_Flower_B", 4.6f, 1f, 0f);
            });
            yield return new Scene("frog_choir", Zone.Jungle, 48.8f, -50.6f, "They stop when somebody comes, and go on when they like him.", (s, d) =>
            {
                for (int i = 0; i < 4; i++)
                {
                    d.Drum(i * 0.5f - 0.75f, 0f, i % 2 * 0.3f, 0.13f, 0.05f, "moss", 7);
                    d.Box(i * 0.5f - 0.75f, 0.05f, i % 2 * 0.3f, 0.12f, 0.08f, 0.13f, "leaf_l", i * 30f);
                }
                s.P("Wild_Reeds", -1.2f, 1.4f, 0f);
            });
            yield return new Scene("menu_of_the_cook", Zone.Jungle, 87.1f, -26.4f, "Monday: banana. Tuesday: fried banana. Wednesday: guess, and be kind.", (s, d) =>
            {
                d.Board(0f, 0f, 0f, 1.5f, 1.2f, "leaf_d", "banana", "white", "banana", "white", "banana");
                Bananas(d, -0.9f, 0f, -0.4f, 10f);
                Bananas(d, -1.2f, 0f, -0.1f, 70f);
                s.P("Wild_Banana_B", -5.6f, -0.3f, 0f);
            });
            yield return new Scene("watering_cans", Zone.Jungle, 74.2f, -22f, "Forty watering cans, all in use. He does the round twice a day and says good night to each.", (s, d) =>
            {
                string[] colors = { "teal", "coral", "steel", "banana", "sky", "mint" };
                for (int i = 0; i < 8; i++)
                {
                    float x = i % 4 * 0.5f - 0.75f, z = i / 4 * 0.6f - 0.3f;
                    d.Drum(x, 0f, z, 0.14f, 0.3f, colors[i % 6], 8);
                    d.Bar(x - 0.1f, 0.1f, z, x - 0.34f, 0.34f, z, 0.04f, colors[i % 6]);
                }
                d.Solid(0f, 0f, 2f, 1f, 0.4f);
                s.P("Wild_Flower_C", 3f, 0.6f, 0f);
            });
            yield return new Scene("sleeping_captain", Zone.Jungle, 54f, -88.6f, "The captain's chair with his jacket. The jacket has grown into it. So, they say, did he.", (s, d) =>
            {
                d.Chair(0f, 0f, 20f, "red");
                d.Box(0f, 0.9f, 0.22f, 0.5f, 0.1f, 0.12f, "blue", 20f);
                d.Box(0f, 0.5f, 0.12f, 0.46f, 0.42f, 0.06f, "blue", 20f);
                d.Drum(0.02f, 0.47f, -0.04f, 0.15f, 0.1f, "white", 9);
                s.P("Wild_Fern_A", 1.3f, 0.4f, 0f);
                s.P("Wild_Flower_D", -2.2f, 0.2f, 0f);
            });
            yield return new Scene("east_lookout", Zone.Jungle, 103f, -22.6f, "From here one saw the light of the pilot boat. The tree has moved in front of it, sorry, it says.", (s, d) =>
            {
                s.P("Prop_Bench", 0f, 0f);
                s.P("Wild_Palm_C", 3.7f, 1f, 0f);
                d.Radio(0.5f, 0.47f, 0f, 14f, "teal");
            });
        }

        // where crabs sit, HarborDressingLife.CrabRoom free around each
        public static Vector3[] CrabPlaces() => new[]
        {
            HarborLayout.At(-101f, -72f), HarborLayout.At(-83f, -62f), HarborLayout.At(-73.6f, -47f), HarborLayout.At(-108f, -84f), HarborLayout.At(-87f, 21.6f), HarborLayout.At(-88f, 59f)
        };

        public static IEnumerable<CheckpointDressing.Small> CrabParts() =>
            new CheckpointDressing.Scene("crab", default, 0f, 0f, "", d => Crab(d, 0f, 0f, 0f)).Smalls;
    }
}
