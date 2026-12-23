using System.Collections.Generic;
using UnityEngine;
using Zone = Dustline.Raid.HarborZone;

namespace Dustline.Raid
{
    // The scenes of the north shore: the village on stilts, the mole, the fish market with the yard behind it, Anchor Street.
    public static partial class HarborDressing
    {
        // ----- the village on stilts -----

        static IEnumerable<Scene> Stilts()
        {
            yield return new Scene("smoke_ovens", Zone.StiltVillage, -94.8f, 66f, "Three ovens made of buoys. The eels were for Sunday. It has been Sunday for a while.", (s, d) =>
            {
                for (int i = 0; i < 3; i++)
                {
                    float x = i * 1.5f - 1.5f;
                    d.Drum(x, 0.02f, 0f, 0.46f, 1.1f, i == 1 ? "rust" : "buoy", 10);
                    d.Drum(x, 1.12f, 0f, 0.3f, 0.16f, "iron", 8);
                    d.Drum(x, 1.28f, 0f, 0.09f, 0.8f, "iron", 6);
                    d.Box(x, 0.3f, -0.45f, 0.36f, 0.36f, 0.05f, "iron");
                    d.Solid(x, 0f, 0.95f, 0.95f, 1.4f);
                }
                s.Smoke(-1.5f, 2.2f, 0f);
                d.Bar(-2.2f, 1.9f, 1.1f, 2.2f, 1.9f, 1.1f, 0.05f, "wood_l");
                foreach (float x in new[] { -2.2f, 2.2f })
                    d.Pole(x, 1.1f, 1.95f);
                for (int i = 0; i < 9; i++)
                    d.Box(i * 0.45f - 1.8f, 1.2f + i % 3 * 0.05f, 1.1f, 0.09f, 0.66f, 0.05f, i % 4 == 0 ? "salmon" : "fish_d", i * 17f);
            });
            yield return new Scene("sunday_table", Zone.StiltVillage, -86.1f, 63.8f, "Laid for eleven, with a high chair. Whoever is missing gets a plate all the same.", (s, d) =>
            {
                d.Table(0f, 0f, 3.6f, 0.9f, "wood", 0f, 0.74f, "cloth_w");
                for (int i = 0; i < 5; i++)
                {
                    float x = i * 0.7f - 1.4f;
                    d.Plate(x, 0.755f, -0.26f, i % 2 == 0 ? "salmon" : null);
                    d.Plate(x, 0.755f, 0.26f, i == 3 ? "fish" : null);
                    d.Stool(x, -0.78f, i % 2 == 0 ? "teal_l" : "coral");
                }
                d.Bench(0f, 0.85f, 3.2f);
                Lantern(d, 0f, 0.755f, 0f);
                d.Bottle(0.5f, 0.755f, 0.04f);
            });
            yield return new Scene("net_mender", Zone.StiltVillage, -96.4f, 58.4f, "He mended the same hole for eleven weeks. It let him sit in the sun.", (s, d) =>
            {
                s.P("Prop_Nets_A", 0.2f, 0.4f, 12f);
                d.Stool(1.7f, -0.6f, "deck");
                d.Drum(1.9f, 0f, 0.1f, 0.14f, 0.2f, "rope", 8);
            });
            yield return new Scene("diving_marks", Zone.StiltVillage, -85f, 57.6f, "Depths of the summer, by name. Lotte is ahead, Lotte is six.", (s, d) =>
            {
                d.Board(0f, 0f, 90f, 1.4f, 1f, "teal", "white", "banana", "white", "coral");
                d.Shoes(-0.7f, -0.9f, 100f, "coral");
                d.Shoes(-0.7f, 0.8f, 80f, "sky");
                s.P("Prop_LifeRing", 0.5f, 1.8f, 90f);
            });
            yield return new Scene("lantern_square", Zone.StiltVillage, -91f, 57.2f, "Lit every evening, so that nobody who comes by water has to ask.", (s, d) =>
            {
                s.P("Dock_Lanterns_6", 0.2f, -0.1f);
                Coil(d, -4.2f, 0.2f);
            });
            yield return new Scene("angler_breakfast", Zone.StiltVillage, -103.2f, 90.4f, "Two eggs, one fork. He is out for a moment, and has been since spring.", (s, d) =>
            {
                d.Table(0f, 0f, 1f, 0.7f, "wood_l");
                d.Plate(-0.2f, 0.74f, 0f, "banana");
                d.Cup(0.28f, 0.74f, 0.1f, "teal_l");
                d.Chair(0f, 0.7f, 0f);
                d.Bar(0.9f, 0f, 0.6f, 1.1f, 2.4f, 1.4f, 0.04f, "wood_l");
                s.P("Prop_Pots_A", -4.6f, 0.9f, 20f);
            });
            yield return new Scene("anglers", Zone.StiltVillage, -90f, 91f, "Three rods in the water. The fish have an agreement with them.", (s, d) =>
            {
                for (int i = 0; i < 3; i++)
                {
                    float x = i * 2.4f - 3.2f;
                    d.Stool(x, 0f, i == 1 ? "buoy" : "deck");
                    d.Bar(x + 0.4f, 0.3f, 0.5f, x + 0.8f, 1.7f, 2.4f, 0.035f, "wood_l");
                    Bucket(d, x - 0.55f, 0.2f, i == 0 ? "sky" : "teal", i == 2 ? "fish" : null);
                }
                s.P("Prop_Umbrella", 3.3f, -1.9f);
                d.Solid(4.2f, -0.4f, 0.4f, 0.4f, 2f);
            });
            yield return new Scene("anglers_cooler", Zone.StiltVillage, -94f, 87.6f, "Inside: ice, two lemonades and a note that says the third one was delicious.", (s, d) =>
            {
                d.Crate(0f, 0f, 0.9f, 0.5f, 0.6f, "sky", 90f);
                d.Bottle(0.05f, 0.5f, 0.1f, "teal_l");
                d.Case(0.1f, 0.5f, -0.2f, "leather", 70f, 0.3f, 0.12f, 0.22f);
            });
            yield return new Scene("pot_wall", Zone.StiltVillage, -107.2f, 60.8f, "Lobster pots. The lobsters use them as a guest house.", (s, d) =>
            {
                s.P("Prop_Pots_B", -0.8f, -2.2f, 90f);
                Coil(d, -0.2f, 1.6f, 0.3f);
            });
            yield return new Scene("buoy_school", Zone.StiltVillage, -109.6f, 67.7f, "Every buoy has a face. The third one is the teacher.", (s, d) =>
            {
                for (int i = 0; i < 3; i++)
                {
                    d.Drum(0f, 0.02f, i * 0.7f - 0.7f, 0.26f, 0.5f, i == 2 ? "buoy_w" : "buoy", 9);
                    d.Drum(0f, 0.52f, i * 0.7f - 0.7f, 0.1f, 0.2f, "iron", 6);
                    d.Box(-0.27f, 0.32f, i * 0.7f - 0.78f, 0.02f, 0.06f, 0.06f, "black");
                    d.Box(-0.27f, 0.32f, i * 0.7f - 0.62f, 0.02f, 0.06f, 0.06f, "black");
                }
                d.Solid(0f, 0f, 0.55f, 2f, 0.8f);
            });
            yield return new Scene("village_post", Zone.StiltVillage, -69f, 46.2f, "Eleven letter boxes for eleven huts. Number seven gets the most, from number eight.", (s, d) =>
            {
                d.Box(0f, 0.9f, 0f, 2f, 0.06f, 0.3f, "wood_d");
                foreach (float x in new[] { -0.9f, 0.9f })
                    d.Pole(x, 0f, 0.95f);
                string[] colors = { "coral", "teal", "banana", "sky", "mint", "pink", "white", "violet" };
                for (int i = 0; i < 8; i++)
                    d.Box(i % 4 * 0.48f - 0.72f, 0.96f + i / 4 * 0.32f, 0f, 0.42f, 0.28f, 0.3f, colors[i]);
                d.Solid(0f, 0f, 2f, 0.4f, 1.6f);
            });
            yield return new Scene("cat_bench", Zone.StiltVillage, -99.7f, 46.1f, "The bench belongs to a cat. Everybody else asks first.", (s, d) =>
            {
                s.P("Prop_Bench", 0f, 0f);
                d.Box(0.3f, 0.5f, -0.05f, 0.4f, 0.16f, 0.24f, "tent_o", 10f);
                d.Box(0.55f, 0.54f, -0.08f, 0.16f, 0.15f, 0.15f, "tent_o", 20f);
                s.P("Dock_Post", 2.3f, 0.3f);
            });
            yield return new Scene("north_wash", Zone.StiltVillage, -96.6f, 78f, "The wash of the whole north walk. Nobody knows whose stripes they are, everybody has worn them.", (s, d) =>
            {
                d.Pole(-2.6f, 0.4f, 2.3f);
                d.Pole(2.6f, 0.4f, 2.3f);
                d.Washing(-2.6f, 2.2f, 0.4f, 2.6f, 2.2f, 0.4f, "sbtks", "teal_l", "cloth_w", "blue", "coral");
            });
            yield return new Scene("barrel_drum", Zone.StiltVillage, -75.6f, 78.1f, "The orchestra of the village: four barrels and one man who could not count.", (s, d) =>
            {
                s.P("Prop_Barrels_A", -0.1f, -1.4f, 5f);
                d.Bar(1.3f, 0.5f, -0.2f, 1.7f, 0.5f, 0f, 0.04f, "wood_l");
            });
            yield return new Scene("east_walk_pots", Zone.StiltVillage, -78f, 57.2f, "Tomatoes in fish crates. They taste of the sea, a little, if one wants them to.", (s, d) => d.Bed4(0f, 0f, 2.2f, 0.7f, 90f, "poppy"));
            yield return new Scene("moored", Zone.StiltVillage, -96f, 52f, "They are tied with bows, so that the children can untie them.", (s, d) =>
            {
                s.P("Ship_Rowboat_A", 0.6f, 0f, 84f, HarborPlan.WaterY);
                s.P("Ship_Rowboat_B", 27f, 13.8f, 10f, HarborPlan.WaterY);
                s.P("Ship_Rowboat_A", 2.4f, 21.4f, 160f, HarborPlan.WaterY);
            });
            yield return new Scene("cat_ferry", Zone.StiltVillage, -92f, 64f, "A raft for one cat. It goes across when the fish is better over there.", (s, d) => s.P("Dock_Corner", -0.9f, 4.9f, 0f, HarborPlan.WaterY + 0.1f));
            yield return new Scene("pier_lights", Zone.StiltVillage, -91.7f, 34.5f, "Lights for the way home. The third one is for a cat and hangs lower.", (s, d) =>
            {
                for (int i = 0; i < 3; i++)
                {
                    float z = i * 6f - 6f;
                    d.Box(0f, 0f, z, 0.16f, i == 2 ? 0.5f : 1.6f, 0.16f, "wood_d");
                    Lantern(d, 0f, i == 2 ? 0.5f : 1.6f, z, i == 1 ? "red" : "hazard");
                    d.Solid(0f, z, 0.24f, 0.24f, 1.7f);
                }
            });
            yield return new Scene("first_post", Zone.StiltVillage, -109.6f, 81.4f, "WELCOME, carved by hand. The N was sold out.", (s, d) =>
            {
                s.P("Dock_Post", 0f, 0f, 90f);
                s.P("Prop_LifeRing", 0f, -1.2f, 90f);
            });
        }

        // ----- mole and fish market -----

        static IEnumerable<Scene> MoleAndMarket()
        {
            yield return new Scene("keepers_garden", Zone.Lighthouse, -83f, 22.6f, "The keeper grew leeks. A light is good, he said, but it is not soup.", (s, d) =>
            {
                d.Bed4(0f, 0f, 2.6f, 1f, 0f, "leaf_l", "white");
                Bucket(d, 1.8f, 0.1f, "steel", "sky");
            });
            yield return new Scene("ship_watchers", Zone.Lighthouse, -77.4f, 22.4f, "They noted every ship that passed. The last page says: a white one, with music.", (s, d) =>
            {
                s.P("Prop_Bench", 0f, 0.4f);
                d.Book(0.4f, 0.48f, 0.35f, "blue", 14f);
                d.Bar(1.7f, 0f, 0f, 1.7f, 1.2f, 0f, 0.07f, "iron");
                d.Bar(1.7f, 1.2f, 0.25f, 1.7f, 1.35f, -0.35f, 0.13f, "brass");
                d.Solid(1.7f, 0f, 0.4f, 0.4f, 1.3f);
            });
            yield return new Scene("mole_ropes", Zone.Lighthouse, -78.6f, 15.6f, "Rope for a ship that never came as close as announced.", (s, d) =>
            {
                s.P("Quay_Bollard", 0f, 0f);
                s.P("Prop_Ropes_A", 2.4f, 0.5f, 30f);
            });
            yield return new Scene("bottle_post", Zone.Lighthouse, -69f, 22.6f, "Bottles with letters, sorted by handwriting. Collected on the first of the month, by the sea.", (s, d) =>
            {
                d.Crate(0f, 0f, 1.6f, 0.6f, 0.8f, "wood_l", 0f, 0f, "sand");
                for (int i = 0; i < 6; i++)
                    d.Bottle(i % 3 * 0.42f - 0.42f, 0.6f, i / 3 * 0.34f - 0.17f, i % 2 == 0 ? "teal_l" : "green");
                s.P("Prop_Signs_A", 1.9f, 0.3f);
            });
            yield return new Scene("light_spares", Zone.Lighthouse, -94f, 15.4f, "A spare lens. In it the harbor stands on its head and looks better.", (s, d) =>
            {
                d.Crate(0f, 0f, 1.2f, 0.7f, 1f, "wood_l", 8f);
                d.Drum(0f, 0.7f, 0f, 0.36f, 0.5f, "ice", 10);
                d.Drum(0f, 1.2f, 0f, 0.4f, 0.06f, "brass", 10);
            });

            // the quay in front of the hall
            yield return new Scene("photo_tuna", Zone.FishMarket, -57f, 26f, "Your face here. Three hundred and four kilos, and it smiles in every picture.", (s, d) =>
            {
                s.P("Prop_Tuna", -0.4f, 0.2f);
                d.Box(2.6f, 0f, 0.4f, 1.1f, 1.9f, 0.06f, "teal");
                d.Drum(2.6f, 1.38f, 0.33f, 0.17f, 0.1f, "black", 9, 90f);
                d.Solid(2.6f, 0.4f, 1.1f, 0.3f, 1.9f);
                d.Chalk(1.2f, -2.4f, 1f, 0.12f);
            });
            yield return new Scene("gull_court", Zone.FishMarket, -46.4f, 28.6f, "Five gulls sat here every morning and decided who had to share.", (s, d) =>
            {
                s.P("Prop_Crates_A", 0f, 0f, 14f);
                s.P("Wild_Gull_Sit", 1.9f, -0.4f, 200f);
                s.P("Wild_Gull_Sit", -2f, -0.8f, 120f);
            });
            yield return new Scene("tired_forklift", Zone.FishMarket, -39f, 26f, "It has carried forty thousand tons of herring and dreams of flowers. Somebody has noticed.", (s, d) =>
            {
                s.P("Prop_Forklift", 0f, 0f, 62f);
                d.Flowers(2.1f, 0f, 0.4f, "hibiscus", "teal");
            });
            yield return new Scene("chowder_cart", Zone.FishMarket, -31.6f, 29.6f, "Chowder, one size, one price, one spoon. The spoon comes back or the cook comes after it.", (s, d) =>
            {
                s.P("Prop_FoodCart_A", 0f, 0f, 10f);
                s.P("Prop_CafeTable", -3f, -1.4f, 20f);
                s.P("Prop_CafeTable", 2.8f, -1.2f, 70f);
                s.Smoke(0f, 2.4f, 0.3f);
            });
            yield return new Scene("kerb_sale", Zone.FishMarket, -56f, 32.4f, "The stall outside the hall sold what the hall did not want to know about.", (s, d) => s.P("Prop_IceTable_B", 0f, 0f, 0f));
            yield return new Scene("ice_blocks", Zone.FishMarket, -34f, 22.8f, "Ice for the night shift. The children cut windows into it and looked at summer.", (s, d) =>
            {
                d.Box(0f, 0f, 0f, 0.9f, 0.6f, 0.6f, "ice", 6f);
                d.Box(1f, 0f, 0.1f, 0.8f, 0.5f, 0.6f, "ice", -9f);
                d.Box(0.45f, 0.6f, 0f, 0.8f, 0.45f, 0.55f, "ice", 14f);
                Stain(d, 0.4f, -0.2f, 1.3f, "petrol_l");
                Fish(d, 0.4f, 1.05f, 0f, 0.5f, "salmon", 20f);
                d.Solid(0.5f, 0f, 1.9f, 0.7f, 1f);
            });
            yield return new Scene("scooter_rank", Zone.FishMarket, -18.5f, 27f, "The auctioneer's scooter. It is parked across two places, he always bid on both.", (s, d) =>
            {
                s.P("Prop_Scooter", -1.3f, 1f, 34f);
                s.P("Prop_Barrels_B", 2.4f, 2f, 40f);
                Stain(d, -0.2f, 0.6f, 0.4f, "black");
            });
            yield return new Scene("auction_losers", Zone.FishMarket, -63f, 31f, "Whoever was outbid sat here. The bench is long.", (s, d) =>
            {
                d.Bench(0f, 0f, 2.6f, 90f);
                s.P("Prop_Bin", 0f, 2.4f);
                s.P("Prop_Barrels_A", 0f, -3.4f, 60f);
                for (int i = 0; i < 5; i++)
                    d.Box(0.7f + i % 2 * 0.3f, 0.01f, i * 0.5f - 1f, 0.12f, 0.01f, 0.18f, "paper", i * 40f);
            });
            yield return new Scene("market_sign", Zone.FishMarket, -62.4f, 21.8f, "FRESH, it says. Somebody has added: once.", (s, d) =>
            {
                s.P("Prop_Signs_B", 0f, 0f);
                s.P("Prop_Planter_A", 3.2f, 0.6f);
            });
            yield return new Scene("eel_race", Zone.FishMarket, -62.6f, 42f, "Two gutters, two eels, one winner. The winner was let go, that was the rule.", (s, d) =>
            {
                foreach (int a in new[] { -1, 1 })
                {
                    d.Box(a * 0.3f, 0.4f, 0f, 0.4f, 0.1f, 4.4f, "steel");
                    d.Box(a * 0.3f, 0.5f, 0f, 0.28f, 0.02f, 4.3f, "petrol_l");
                    d.Box(a * 0.3f, 0.52f, a * 0.8f, 0.05f, 0.04f, 0.6f, "black", a * 8f);
                }
                foreach (float z in new[] { -1.8f, 1.8f })
                    d.Box(0f, 0f, z, 0.9f, 0.4f, 0.1f, "wood_d");
                d.Solid(0f, 0f, 1.1f, 4.4f, 0.6f);
            });
            yield return new Scene("swordfish_duel", Zone.FishMarket, -63f, 51f, "Two fishermen settled it like gentlemen. The third one cooked the swords.", (s, d) =>
            {
                s.P("Prop_Swordfish", 0f, 0f, 90f);
                s.P("Prop_Crates_B", 0.3f, 4f, 80f);
            });
            yield return new Scene("scale_corner", Zone.FishMarket, -23f, 40f, "The scale is honest to the gram. There is a thumb painted on it, crossed out.", (s, d) =>
            {
                d.Crate(0f, 0f, 0.9f, 0.5f, 0.7f, "steel_d");
                d.Box(0f, 0.5f, 0.1f, 0.12f, 0.9f, 0.12f, "iron");
                d.Drum(0f, 1.2f, 0.02f, 0.3f, 0.1f, "white", 12, 90f);
                d.Box(0f, 1.38f, -0.04f, 0.03f, 0.2f, 0.02f, "red", 0f, 0f, 24f);
                s.P("Prop_Crates_C", 0.2f, 3f, 90f);
                s.P("Prop_IceTable_A", 0.2f, -4f, 90f);
            });
            yield return new Scene("apron_hooks", Zone.FishMarket, -23f, 52f, "Aprons, washed for Monday. Name tags on the inside, jokes on the outside.", (s, d) =>
            {
                d.Pole(0f, -2f, 2.2f);
                d.Pole(0f, 2f, 2.2f);
                d.Washing(0f, 2.1f, -2f, 0f, 2.1f, 2f, "bskb", "white", "teal_l", "coral");
                s.P("Prop_HandCart", 0.6f, 4.4f, 20f);
            });

            // the yard behind it: where boats spend the winter
            yield return new Scene("winter_boats", Zone.FishMarket, -46.7f, 61.1f, "In winter one turned them over and lived below for a week, for the peace.", (s, d) =>
            {
                s.P("Ship_Rowboat_B", -0.4f, -2f, 84f, 0.05f);
                s.P("Ship_Rowboat_A", 6.1f, 5f, 108f, 0.05f);
                d.Crate(-3.2f, 0.4f, 0.6f, 0.5f, 0.6f, "teal", 12f);
                Bucket(d, -3.3f, -0.5f, "red", "red");
            });
            yield return new Scene("paint_shed", Zone.FishMarket, -56f, 83f, "Eleven tries for the right blue. The sea was used for comparison and did not hold still.", (s, d) =>
            {
                string[] tries = { "blue", "sky", "petrol", "teal", "petrol_l", "teal_l", "mint" };
                for (int i = 0; i < tries.Length; i++)
                    d.Box(i * 0.4f - 1.2f, 0.5f, 0f, 0.36f, 1.1f, 0.06f, tries[i], 0f, 6f);
                d.Box(0f, 0f, 0.1f, 3f, 0.5f, 0.12f, "wood_d");
                d.Solid(0f, 0f, 3f, 0.4f, 1.6f);
                for (int i = 0; i < 4; i++)
                    Bucket(d, i * 0.5f - 2f, -1f - i % 2 * 0.3f, tries[i], tries[i]);
                Stain(d, 0.8f, -1.2f, 0.6f, "sky");
                s.P("Prop_Scaffold_4", 7f, 7.6f);
            });
            yield return new Scene("anchor_yard", Zone.FishMarket, -62.4f, 62.1f, "Anchors nobody wanted to pull up. They were happy where they lay, says the label.", (s, d) =>
            {
                s.P("Prop_Anchor", 0f, 0f, 30f);
                s.P("Prop_Anchor", -2.4f, 3.2f, 110f);
                Coil(d, 1.8f, 1.6f, 0.4f);
            });
            yield return new Scene("buoy_painters", Zone.FishMarket, -39f, 58.8f, "Buoys dry here. One has been given a hat.", (s, d) =>
            {
                s.P("Prop_Buoys_A", 0f, 0.4f, 0f);
                s.P("Prop_Buoys_B", 6.6f, 0.4f, 25f);
                d.Box(0f, 1.6f, 0.4f, 0.4f, 0.03f, 0.4f, "sand_d", 20f);
            });
            yield return new Scene("net_poles", Zone.FishMarket, -26f, 65f, "Nets hang here like fog that has been told to wait.", (s, d) =>
            {
                s.P("Prop_Nets_B", -0.4f, 1.8f, 90f);
                s.P("Prop_Nets_A", 0.7f, 6.2f, 80f);
                d.Stool(-1.8f, 1.2f);
            });
            yield return new Scene("yard_garden", Zone.FishMarket, -35f, 86f, "Cabbages in a rowing boat. It is on course.", (s, d) =>
            {
                d.Bed4(0f, 0f, 3.2f, 1.2f, 8f, "leaf_l", "violet", "leaf_l");
                d.Bed4(0.6f, 3f, 2.8f, 1f, -4f, "poppy", "banana");
                d.Bar(2.4f, 0f, 0.2f, 2.4f, 1.6f, 0.2f, 0.06f, "wood_l");
                d.Bar(1.9f, 1.2f, 0.2f, 2.9f, 1.2f, 0.2f, 0.05f, "wood_l");
                d.Box(2.4f, 0.8f, 0.2f, 0.4f, 0.5f, 0.12f, "blue");
                d.Drum(2.4f, 1.5f, 0.2f, 0.14f, 0.24f, "canvas");
            });
            yield return new Scene("propeller_sun", Zone.FishMarket, -24f, 80f, "Polished every week. In the evening it throws the sun into the net loft.", (s, d) =>
            {
                s.P("Prop_Propeller", -0.7f, -1.2f, 40f);
                s.P("Prop_Timber", 0.3f, 5.4f, 84f);
                s.P("Prop_Ropes_B", -0.4f, -3f, 0f);
            });
            yield return new Scene("card_boat", Zone.FishMarket, -61.4f, 90f, "Skat for three. The fourth man kept the score and won.", (s, d) =>
            {
                d.Crate(0f, 0f, 1f, 0.7f, 1f, "wood_l", 20f);
                for (int i = 0; i < 7; i++)
                    d.Box(i % 3 * 0.2f - 0.2f, 0.705f + i * 0.004f, i / 3 * 0.24f - 0.2f, 0.1f, 0.004f, 0.15f, i % 2 == 0 ? "white" : "red", i * 33f);
                d.Stool(1f, 0.1f);
                d.Stool(-0.9f, 0.4f, "teal");
                d.Stool(0.1f, -1f, "coral");
                s.P("Prop_Pots_A", 1f, 2.4f, 10f);
            });
            yield return new Scene("tent_of_the_watch", Zone.FishMarket, -26.6f, 90.4f, "The night watch slept here by day and by night.", (s, d) =>
            {
                s.P("Prop_Tent", 0f, 0f, 20f);
                s.P("Prop_Campfire", -4f, -1.4f);
            });
            yield return new Scene("bottle_ships", Zone.FishMarket, -49f, 76f, "Ships in bottles. The smallest is called MS Halden, and there is somebody on deck, waving.", (s, d) =>
            {
                d.Table(0f, 0f, 2.2f, 0.8f, "wood_l", 6f);
                string[] hulls = { "hull", "white", "teal", "blue" };
                for (int i = 0; i < 4; i++)
                {
                    float x = i * 0.48f - 0.72f;
                    d.Drum(x, 0.76f, 0f, 0.1f, 0.34f, "glass", 7, 90f, 90f);
                    d.Box(x, 0.97f, 0f, 0.16f, 0.04f, 0.06f, hulls[i]);
                }
                d.Chair(0.2f, 0.8f, 0f);
                Lantern(d, 0.9f, 0.74f, 0.2f);
                s.P("Prop_Barrels_B", -3.4f, 1.4f, 0f);
            });
            yield return new Scene("smoker_wood", Zone.FishMarket, -64f, 74f, "Beech for the smokehouse. One log is carved into a herring and nobody burns it.", (s, d) =>
            {
                s.P("Prop_Timber", 3f, 4.1f, 90f);
                s.P("Prop_Crates_B", 1f, 6f, 12f);
            });
            yield return new Scene("oar_fence", Zone.FishMarket, -40f, 33.4f, "Oars, planted like a fence. In May two of them had leaves.", (s, d) =>
            {
                for (int i = 0; i < 7; i++)
                {
                    float x = i * 0.5f - 1.5f;
                    d.Box(x, 0f, 0f, 0.07f, 1.5f + i % 3 * 0.15f, 0.07f, "wood_l", 0f, 0f, i % 2 * 5f);
                    d.Box(x, 1.3f + i % 3 * 0.15f, 0f, 0.2f, 0.5f, 0.05f, i % 2 == 0 ? "coral" : "teal", 0f, 0f, i % 2 * 5f);
                }
                d.Box(1.5f, 1.2f, -0.06f, 0.14f, 0.08f, 0.02f, "leaf_l", 0f, 0f, 30f);
                d.Solid(0f, 0f, 3.3f, 0.25f, 1.8f);
            });
        }

        // ----- Anchor Street -----

        static IEnumerable<Scene> Street()
        {
            yield return new Scene("bronze_sailor", Zone.AnchorStreet, 1.8f, 26.7f, "To all who went out. The gull on his head was not planned, it is in the budget now.", (s, d) =>
            {
                s.P("Prop_Statue", -0.6f, 0.3f);
                s.P("Prop_Planter_B", -3.8f, 0.9f, -8f);
                s.P("Prop_Planter_A", 0f, 2.8f, 8f);
                d.Flowers(0.7f, 0f, -1.5f, "hibiscus", "white");
                Lantern(d, -0.6f, 0f, -1.5f, "red");
            });
            yield return new Scene("street_arch", Zone.AnchorStreet, -1.6f, 30.8f, "ANCHOR STREET. Two letters are out, it reads better that way.", (s, d) =>
            {
                s.P("Prop_NeonSign_A", 0f, 0f);
                s.P("Prop_Bin", 1.5f, 0.2f);
            });
            yield return new Scene("jukebox_square", Zone.AnchorStreet, 1.7f, 62.4f, "The jukebox knows three songs. The street has danced to all of them, once at a funeral.", (s, d) =>
            {
                s.P("Prop_Jukebox", 0f, 1.6f);
                s.P("Prop_CafeTable", -3f, 0.6f, 15f);
                s.P("Prop_CafeTable", 0.8f, 3.7f, 50f);
                foreach (int a in new[] { -1, 1 })
                    d.Chalk(a * 0.3f, -1f, 0.12f, 0.3f, a * 14f, "pink");
                foreach (int a in new[] { -1, 1 })
                    d.Chalk(a * 0.3f + 0.6f, -1.8f, 0.12f, 0.3f, a * -20f, "teal_l");
                d.Shoes(1.3f, 0.6f, 40f, "red");
            });
            yield return new Scene("last_orders", Zone.AnchorStreet, 1.6f, 45f, "LAST ORDERS, says the board. Below it the orders go on for two more metres.", (s, d) =>
            {
                d.Board(0f, 0f, 90f, 1.1f, 1.1f, "black", "white", "pink", "white", "banana", "white");
                s.P("Prop_NeonSign_F", 0.3f, 2.8f, 90f);
            });
            yield return new Scene("spelling", Zone.AnchorStreet, -11.2f, 34.6f, "TATOOS. Eleven customers pointed it out. He gave each of them the missing T, on the arm.", (s, d) =>
            {
                Hung(s, d, "Prop_NeonSign_B", 0f, 0f, 0f, 1.4f);
                d.Stool(1.9f, 0.2f, "red");
            });
            yield return new Scene("hot_eel", Zone.AnchorStreet, 14.4f, 74.6f, "It said HOTEL once. Business has been better since.", (s, d) => Hung(s, d, "Prop_NeonSign_E", 0f, 0f, 0f, 2.1f));
            yield return new Scene("singers_queue", Zone.AnchorStreet, 9.8f, 34f, "They queued here with their song in their hand. Number forty was always the captain, always the same song.", (s, d) =>
            {
                for (int i = 0; i < 3; i++)
                {
                    d.Drum(i * 1.1f - 1.1f, 0f, 0f, 0.16f, 0.05f, "brass", 8);
                    d.Drum(i * 1.1f - 1.1f, 0.05f, 0f, 0.035f, 0.9f, "brass", 6);
                }
                d.Bar(-1.1f, 0.88f, 0f, 1.1f, 0.88f, 0f, 0.05f, "cloth_r");
                d.Solid(0f, 0f, 2.4f, 0.3f, 1f);
                s.P("Prop_Bench", 0.2f, 1.6f, 0f);
                d.Box(0.4f, 0.48f, 1.5f, 0.2f, 0.01f, 0.28f, "paper", 20f);
            });
            yield return new Scene("needle_chair", Zone.AnchorStreet, -10.6f, 43.4f, "Price list: anchor, one can. Heart, two cans. The name of your sergeant: free.", (s, d) =>
            {
                d.Board(0f, 1.2f, 0f, 1.6f, 1f, "white", "blue", "red", "blue");
                d.DeckChair(-1.8f, 0f, 10f, "red");
                s.P("Prop_Planter_C", 2.8f, 0.9f, 0f);
            });
            yield return new Scene("lonely_socks", Zone.AnchorStreet, -5.6f, 61.6f, "Single socks, on a line, by size. Two of them have found each other.", (s, d) =>
            {
                d.Pole(-3f, 0f, 2.2f);
                d.Pole(3f, 0f, 2.2f);
                d.Washing(-3f, 2.1f, 0f, 3f, 2.1f, 0f, "ookokooo", "coral", "teal_l", "banana", "white", "violet");
                d.Crate(-1f, 0.9f, 0.8f, 0.5f, 0.6f, "sky", 5f, 0f, "white");
                d.Crate(1.4f, 1f, 0.8f, 0.45f, 0.6f, "pink", -8f, 0f, "cloth_b");
            });
            yield return new Scene("scooter_wedding", Zone.AnchorStreet, 2f, 70.6f, "JUST MARRIED, and cans on a string. They got as far as the hotel.", (s, d) =>
            {
                s.P("Prop_Scooter", 0f, 0f, 200f);
                for (int i = 0; i < 4; i++)
                    Can(d, 0.6f + i * 0.28f, 0f, 1.3f + i % 2 * 0.25f, i % 2 == 0 ? "red" : "teal");
                d.Box(0f, 0.004f, 2.4f, 1.8f, 0.01f, 0.4f, "blossom", 12f);
                s.P("Prop_Planter_A", -2.4f, 2.6f, 90f);
            });
            yield return new Scene("lost_captains", Zone.AnchorStreet, 4.4f, 76.8f, "Caps, left at the hotel desk and put on hooks in the rain. Finder's fee: a story.", (s, d) =>
            {
                d.Bar(-1.2f, 1.5f, 0f, 1.2f, 1.5f, 0f, 0.07f, "wood");
                d.Pole(-1.2f, 0f, 1.55f);
                d.Pole(1.2f, 0f, 1.55f);
                for (int i = 0; i < 5; i++)
                {
                    d.Drum(i * 0.48f - 0.96f, 1.56f, 0f, 0.15f, 0.08f, i == 2 ? "blue" : "white", 9);
                    d.Box(i * 0.48f - 0.96f, 1.56f, -0.15f, 0.2f, 0.02f, 0.1f, "black");
                }
                d.Solid(0f, 0f, 2.6f, 0.3f, 1.6f);
            });
            yield return new Scene("wash_basket_race", Zone.AnchorStreet, -13.4f, 52f, "The laundry had a rear exit and a hill. It had a race as well.", (s, d) =>
            {
                s.P("Prop_HandCart", 0f, 0f, 10f);
                s.P("Prop_Laundry_A", -3.6f, 3f, 90f);
                d.Crate(-3.4f, -1.4f, 1f, 0.5f, 0.7f, "wood_l", 14f, 0f, "cloth_b");
            });
            yield return new Scene("mural_whale", Zone.AnchorStreet, -18.4f, 42f, "The whale was painted from memory, and from love. It has five fins.", (s, d) =>
            {
                Wall(s, d, "Prop_Mural_A", 0f, 0f, 90f);
                Bucket(d, -0.9f, 1f, "teal", "teal");
                Bucket(d, -0.8f, 1.5f, "pink", "pink");
                d.Box(-1.3f, 0f, -0.8f, 0.5f, 0.45f, 0.5f, "wood_l", 15f);
            });
            yield return new Scene("boules", Zone.AnchorStreet, -15f, 32f, "Cannonballs. The game lasted since April and was very close.", (s, d) =>
            {
                d.Box(0f, 0.002f, 0f, 2.4f, 0.012f, 5.4f, "sand");
                foreach (var (x, z) in new[] { (0.3f, 1.2f), (-0.2f, 1.7f), (0.6f, 1.9f), (-0.5f, 0.4f), (0.1f, 1.5f) })
                    d.Drum(x, 0.014f, z, z == 1.5f ? 0.05f : 0.1f, z == 1.5f ? 0.1f : 0.18f, z == 1.5f ? "red" : "iron", 8);
                s.P("Prop_Bench", -2.4f, 0.4f, 270f);
                s.P("Prop_Timber", 2.2f, 1.1f, 90f);
            });
            yield return new Scene("telephone_queue", Zone.AnchorStreet, -13f, 24.4f, "The box still rings at eight. It is somebody's mother, ask her how she is.", (s, d) =>
            {
                d.Box(0f, 0f, 0f, 1f, 0.12f, 1f, "red");
                d.Box(0f, 2.2f, 0f, 1.04f, 0.2f, 1.04f, "red");
                foreach (int a in new[] { -1, 1 })
                    foreach (int b in new[] { -1, 1 })
                        d.Box(a * 0.45f, 0.12f, b * 0.45f, 0.1f, 2.08f, 0.1f, "red");
                d.Box(0f, 0.12f, 0.44f, 0.8f, 2.08f, 0.04f, "glass");
                d.Box(0.44f, 0.12f, 0f, 0.04f, 2.08f, 0.8f, "glass");
                d.Box(0.05f, 1.1f, 0.3f, 0.3f, 0.4f, 0.16f, "black");
                d.Solid(0f, 0f, 1.05f, 1.05f, 2.4f);
                s.P("Prop_Bench", -2.8f, 0.5f);
                s.P("Prop_Crates_B", 3.8f, 1.4f, 15f);
            });
            yield return new Scene("bait_vending", Zone.AnchorStreet, 14.6f, 27.4f, "Bait, fresh, day and night. Button three has been a chocolate bar since June. Nobody complained.", (s, d) =>
            {
                d.Box(0f, 0f, 0f, 1.1f, 1.9f, 0.7f, "teal");
                d.Box(-0.15f, 0.7f, -0.36f, 0.66f, 1f, 0.03f, "glass");
                for (int i = 0; i < 6; i++)
                    d.Box(i % 3 * 0.2f - 0.35f, 0.8f + i / 3 * 0.4f, -0.38f, 0.12f, 0.16f, 0.02f, i == 2 ? "leather" : "salmon");
                d.Box(0.36f, 1.1f, -0.36f, 0.16f, 0.3f, 0.03f, "banana");
                d.Solid(0f, 0f, 1.1f, 0.75f, 1.9f);
                s.P("Prop_Pots_B", 3f, 0.6f, 10f);
                s.P("Prop_Buoys_C", -4f, 1.4f, 0f);
            });
            yield return new Scene("backstage", Zone.AnchorStreet, 26.9f, 39.1f, "Behind the bar: where the singers cried, laughed and tried the high note again.", (s, d) =>
            {
                d.Chair(0f, 0f, 270f, "pink");
                d.Box(0.9f, 0f, 0f, 0.1f, 1.8f, 0.8f, "wood_d");
                d.Box(0.84f, 0.3f, 0f, 0.03f, 1.4f, 0.66f, "ice");
                d.Solid(0.9f, 0f, 0.25f, 0.85f, 1.8f);
                d.Shoes(-0.5f, 0.9f, 250f, "pink");
                s.P("Prop_Bin", 0.2f, 2.4f);
                s.P("Prop_Barrels_A", 4.6f, -0.4f, 25f);
            });
            yield return new Scene("cat_council", Zone.AnchorStreet, 27f, 60f, "Behind the hotel kitchen, at six. The cats are never late, the cook was once.", (s, d) =>
            {
                string[] fur = { "black", "tent_o", "white", "concrete_d" };
                for (int i = 0; i < 4; i++)
                {
                    float a = i * 1.5f + 0.4f, x = Mathf.Sin(a) * 0.9f, z = Mathf.Cos(a) * 0.9f;
                    d.Box(x, 0f, z, 0.2f, 0.26f, 0.34f, fur[i], a * Mathf.Rad2Deg);
                    d.Box(x * 0.78f, 0.24f, z * 0.78f, 0.17f, 0.16f, 0.17f, fur[i], a * Mathf.Rad2Deg);
                }
                d.Plate(0f, 0f, 0f, "fish");
                s.P("Prop_Bin", 1.9f, 1.9f);
                s.P("Prop_Crates_A", 5f, -0.4f, 0f);
            });
            yield return new Scene("mattress_test", Zone.AnchorStreet, 28f, 69f, "Dry Land has fourteen beds and airs them on Thursdays. On this one lies a do not disturb sign.", (s, d) =>
            {
                d.Bed(0f, 0f, 14f, "teal_l");
                d.Bed(2.4f, 0.4f, -8f, "coral");
                s.P("Prop_Laundry_B", 5.4f, 0f, 90f);
                d.Box(0.05f, 0.24f, -0.2f, 0.2f, 0.01f, 0.36f, "red", 25f);
            });
            yield return new Scene("vow_wall", Zone.AnchorStreet, -1f, 80f, "For every one who came home a shell, for every one who did not a lantern. There are more shells.", (s, d) =>
            {
                d.Box(0f, 0f, 0f, 3f, 1f, 0.4f, "concrete");
                for (int i = 0; i < 12; i++)
                    d.Drum(i % 6 * 0.46f - 1.15f, 0.35f + i / 6 * 0.32f, -0.21f, 0.08f, 0.03f, i % 3 == 0 ? "blossom" : "bone", 6, 90f);
                for (int i = 0; i < 3; i++)
                    Lantern(d, i * 1f - 1f, 1f, 0f, i == 1 ? "red" : "hazard");
                d.Solid(0f, 0f, 3f, 0.45f, 1f);
                s.P("Prop_Bench", -0.2f, -2.4f, 180f);
            });
            yield return new Scene("bell_rope", Zone.AnchorStreet, 4f, 90.4f, "Ring once for the weather, twice for soup.", (s, d) =>
            {
                d.Bar(-0.8f, 0f, 0f, 0f, 2.3f, 0f, 0.09f, "wood");
                d.Bar(0.8f, 0f, 0f, 0f, 2.3f, 0f, 0.09f, "wood");
                d.Drum(0f, 1.45f, 0f, 0.26f, 0.36f, "brass", 9);
                d.Bar(0f, 0.6f, 0f, 0f, 1.45f, 0f, 0.03f, "rope");
                d.Solid(0f, 0f, 1.7f, 0.4f, 2f);
            });
            yield return new Scene("pew_boats", Zone.AnchorStreet, -13f, 86.6f, "Pews in front of the church, for those who prefer God with wind.", (s, d) =>
            {
                for (int i = 0; i < 3; i++)
                    d.Bench(0f, i * 1.7f - 1.7f, 2.8f, 0f, "deck");
                s.P("Prop_Anchor", 0.1f, -3.4f, 0f);
                s.P("Prop_Planter_C", -3.4f, 0f, 90f);
            });
            yield return new Scene("tug_crew", Zone.AnchorStreet, -11f, 76f, "The tug was hauled up here to be painted. The crew has painted everything else first.", (s, d) =>
            {
                s.P("Prop_CafeTable", 0f, 0f, 30f);
                s.P("Prop_Umbrella", -2.2f, -2.1f);
                s.P("Prop_Ropes_A", 3.8f, 0.2f, 0f);
            });
            yield return new Scene("menu_whale", Zone.AnchorStreet, 24.9f, 73.8f, "Today: soup. Yesterday: soup. Tomorrow, says the chalk, we will surprise you with soup.", (s, d) =>
            {
                d.Board(0f, 0f, 0f, 1.2f, 0.9f, "black", "white", "banana", "white");
                s.P("Prop_CafeTable", 1.7f, 1.4f, 0f);
                s.P("Prop_CafeTable", 8f, 0.4f, 45f);
            });
            yield return new Scene("diner_back", Zone.AnchorStreet, 28f, 89.6f, "Potatoes, eleven sacks, peeled for a ship that was late.", (s, d) =>
            {
                s.P("Prop_Crates_C", 0f, 0f, 8f);
                d.Stool(2f, -0.2f);
                Bucket(d, 2.6f, 0.2f, "steel", "cream");
                s.P("Prop_WaterTank", 6.4f, 0.8f);
                s.P("Prop_Grill", -5f, 0.2f);
            });
            yield return new Scene("harbor_clock", Zone.AnchorStreet, 27.4f, 55.4f, "Arrivals and departures. The board says MS Halden: boarding.", (s, d) =>
            {
                d.Board(0f, 0f, 0f, 2.4f, 1.3f, "petrol", "white", "banana", "white", "white", "red");
                s.P("Prop_Bench", 4f, 0.2f);
                d.Case(5.4f, 0f, 0f, "leather", 10f);
                d.Case(5.4f, 0.2f, 0f, "teal", -6f, 0.5f);
            });
            yield return new Scene("organ_pipe", Zone.AnchorStreet, -7f, 89f, "A pipe of the church organ, put out to be tuned by the wind. It has perfect pitch in a north-westerly.", (s, d) =>
            {
                d.Drum(0f, 0.3f, 0f, 0.22f, 2.4f, "brass", 9);
                d.Box(0f, 0f, 0f, 0.8f, 0.3f, 0.8f, "wood_d", 12f);
                d.Box(0f, 0.7f, -0.2f, 0.2f, 0.12f, 0.06f, "black");
                d.Solid(0f, 0f, 0.8f, 0.8f, 2.4f);
                s.P("Prop_Planter_B", 2.1f, 1.8f);
            });
        }
    }
}
