using System.Collections.Generic;
using UnityEngine;
using Zone = Dustline.Raid.HarborZone;

namespace Dustline.Raid
{
    // The scenes of the east shore: around the aquarium, Harbor Road, Boxtown with its upper walks and the east quay.
    public static partial class HarborDressing
    {
        static IEnumerable<Scene> AquariumSide()
        {
            yield return new Scene("ticket_queue", Zone.Aquarium, 56f, 48.6f, "Adults one can, children free, penguins by arrangement.", (s, d) =>
            {
                for (int i = 0; i < 4; i++)
                {
                    d.Drum(i * 1.2f - 1.8f, 0f, 0f, 0.15f, 0.05f, "brass", 8);
                    d.Drum(i * 1.2f - 1.8f, 0.05f, 0f, 0.035f, 0.9f, "brass", 6);
                }
                d.Bar(-1.8f, 0.88f, 0f, 1.8f, 0.88f, 0f, 0.05f, "blue");
                d.Solid(0f, 0f, 3.8f, 0.3f, 1f);
                s.P("Prop_Signs_C", -3.8f, 0.3f);
                s.P("Prop_Planter_A", 3.8f, 0.6f);
            });
            yield return new Scene("lunch_boxes", Zone.Aquarium, 74f, 48.4f, "Class 3b. Twenty-two lunch boxes, one of them with a crab in it that has eaten well.", (s, d) =>
            {
                d.Bench(0f, 0f, 3.6f);
                string[] colors = { "coral", "teal_l", "banana", "pink", "sky", "mint", "violet" };
                for (int i = 0; i < 7; i++)
                    d.Case(i * 0.46f - 1.4f, 0.44f, 0f, colors[i], i * 7f - 20f, 0.3f, 0.12f, 0.2f);
                for (int i = 0; i < 5; i++)
                    d.Box(i * 0.7f - 1.4f, 0f, 0.7f, 0.34f, 0.4f, 0.2f, colors[(i + 3) % 7], i * 11f);
                d.Solid(0f, 0f, 3.6f, 0.4f, 0.5f);
                s.P("Prop_Planter_C", 4f, 0.4f);
            });
            yield return new Scene("balloon_fish", Zone.Aquarium, 45.4f, 56f, "Fish balloons. They leave upwards, it is the only aquarium where that happens.", (s, d) =>
            {
                d.Crate(0f, 0f, 0.7f, 0.8f, 0.7f, "pink");
                string[] colors = { "coral", "banana", "teal_l", "violet", "sky" };
                for (int i = 0; i < 5; i++)
                {
                    float x = Mathf.Sin(i * 1.3f) * 0.6f, z = Mathf.Cos(i * 1.3f) * 0.4f, y = 2f + i % 3 * 0.32f;
                    d.Bar(0f, 0.8f, 0f, x, y, z, 0.012f, "white");
                    d.Drum(x, y, z, 0.21f, 0.32f, colors[i], 9);
                    d.Box(x + 0.26f, y + 0.08f, z, 0.16f, 0.2f, 0.03f, colors[i]);
                }
                s.P("Prop_FoodCart_B", 0.4f, 4.6f, 90f);
            });
            yield return new Scene("staff_smokers", Zone.Aquarium, 45.2f, 69.4f, "The divers' corner. Eight pairs of flippers, seven divers. He is on holiday, they said.", (s, d) =>
            {
                for (int i = 0; i < 4; i++)
                    d.Box(-0.3f, 0f, i * 0.5f - 0.8f, 0.6f, 0.05f, 0.24f, i % 2 == 0 ? "black" : "banana", i * 9f);
                d.Drum(0.4f, 0f, 1.6f, 0.13f, 0.8f, "banana", 8);
                d.Drum(0.7f, 0f, 1.5f, 0.13f, 0.8f, "steel", 8);
                d.Solid(0.55f, 1.55f, 0.6f, 0.4f, 0.8f);
                s.P("Prop_Bench", -0.3f, -5.1f, 90f);
                s.P("Prop_Barrels_B", 0.2f, 5f, 90f);
            });
            yield return new Scene("filter_yard", Zone.Aquarium, 59.5f, 84f, "Pumps for nine hundred tons of sea. One of them purrs, it was given a name and a blanket.", (s, d) =>
            {
                for (int i = 0; i < 3; i++)
                {
                    d.Drum(i * 2.2f - 2.2f, 0f, 0f, 0.7f, 1.3f, i == 1 ? "teal" : "petrol_l", 12);
                    d.Drum(i * 2.2f - 2.2f, 1.3f, 0f, 0.5f, 0.2f, "steel_d", 10);
                    d.Solid(i * 2.2f - 2.2f, 0f, 1.4f, 1.4f, 1.5f);
                }
                d.Bar(-2.2f, 1.6f, 0f, 2.2f, 1.6f, 0f, 0.16f, "steel");
                d.Box(0f, 1.2f, -0.3f, 1f, 0.05f, 1f, "cloth_r", 0f, 14f);
                s.P("Prop_WaterTank", 6.2f, -0.1f);
                s.P("Prop_Crates_A", -3.8f, -0.9f, 10f);
            });
            yield return new Scene("fish_transport", Zone.Aquarium, 74.8f, 84.8f, "Travelling tanks with air holes. LIVE ANIMALS, THIS SIDE UP, SAY HELLO.", (s, d) =>
            {
                for (int i = 0; i < 2; i++)
                {
                    float x = i * 2.6f - 1.3f;
                    d.Box(x, 0f, 0f, 1.5f, 0.2f, 1.1f, "wood_d");
                    d.Box(x, 0.2f, 0f, 1.4f, 0.9f, 1f, "ice");
                    d.Box(x, 1.1f, 0f, 1.5f, 0.1f, 1.1f, "steel_d");
                    d.Box(x, 0.5f, -0.52f, 0.5f, 0.3f, 0.02f, "red");
                    d.Solid(x, 0f, 1.5f, 1.1f, 1.2f);
                }
                s.P("Prop_HandCart", 4.4f, -0.2f, 80f);
                s.P("Prop_Barrels_A", -5.8f, -0.2f);
            });
            yield return new Scene("in_penguins", Zone.Aquarium, 91f, 68f, "Number eleven. The other ten took the ship, he had not finished his round.", (s, d) => s.P("Wild_Penguin", 0f, 0f, 200f));
            yield return new Scene("penguin_steps", Zone.Aquarium, 88f, 60.6f, "Small wet footprints, all in one direction. One pair comes back.", (s, d) =>
            {
                for (int i = 0; i < 14; i++)
                    foreach (int a in new[] { -1, 1 })
                        d.Box(i * 0.32f - 2f + a * 0.05f, 0.003f, a * 0.11f + Mathf.Sin(i * 0.5f) * 0.4f, 0.1f, 0.008f, 0.08f, "petrol", a * 15f);
                s.P("Prop_Signs_A", 3.4f, 0.4f);
                s.P("Prop_Bin", -3f, 0.6f);
            });
            yield return new Scene("herring_bar", Zone.Aquarium, 93f, 79f, "Feeding at two, at four, and whenever somebody looks sad.", (s, d) =>
            {
                d.Table(0f, 0f, 2f, 0.8f, "steel");
                for (int i = 0; i < 4; i++)
                    Fish(d, i * 0.42f - 0.65f, 0.74f, 0f, 0.34f, i == 2 ? "salmon" : "fish", 80f + i * 9f);
                Bucket(d, 1.5f, 0.2f, "sky", "fish");
                s.P("Prop_Pots_A", 3.4f, -0.3f, 30f);
                s.P("Prop_Bench", -4.4f, 0.6f);
            });
            yield return new Scene("coach_stop", Zone.Aquarium, 105.4f, 81.7f, "The coach to the hills. The timetable is a poem now, somebody had time.", (s, d) =>
            {
                d.Box(0f, 0f, 0.8f, 4f, 2.4f, 0.1f, "glass");
                d.Box(0f, 2.4f, 0.2f, 4.3f, 0.1f, 1.7f, "teal");
                foreach (int a in new[] { -1, 1 })
                    d.Box(a * 1.95f, 0f, -0.4f, 0.09f, 2.4f, 0.09f, "steel_d");
                d.Bench(0f, 0.3f, 2.8f, 0f, "deck");
                d.Case(-1f, 0.44f, 0.3f, "leather", 8f);
                d.Teddy(0.6f, 0.44f, 0.3f);
                d.Solid(0f, 0.5f, 4f, 0.8f, 2.4f);
            });
            yield return new Scene("road_block", Zone.Aquarium, 103.9f, 71.5f, "ROAD CLOSED. The road disagrees.", (s, d) =>
            {
                s.P("Prop_Barrier", -3.1f, 2.8f, 8f);
                s.P("Prop_Barrier", 4.6f, 0.5f, -12f);
                s.P("Prop_Sandbags", 7f, -1.6f, 90f);
                d.Drum(-2f, 0f, 0.3f, 0.2f, 0.5f, "buoy", 8);
                d.Drum(-2f, 0.2f, 0.3f, 0.17f, 0.14f, "white", 8);
            });
            yield return new Scene("last_luggage", Zone.Aquarium, 93.8f, 91.3f, "They packed for one night on a ship. Somebody packed a waffle iron.", (s, d) =>
            {
                string[] colors = { "leather", "teal", "red", "mint", "blue" };
                for (int i = 0; i < 5; i++)
                    d.Case(i * 0.75f - 1.5f, 0f, i % 2 * 0.3f, colors[i], i * 23f, 0.62f, 0.24f + i % 3 * 0.1f, 0.4f);
                d.Case(-0.7f, 0.36f, 0.1f, "violet", 12f, 0.5f);
                d.Drum(1.2f, 0.3f, 0.2f, 0.16f, 0.08f, "iron", 8);
                d.Solid(0f, 0.15f, 3.7f, 0.8f, 0.5f);
                s.P("Prop_HandCart", 2.4f, 0.7f, 60f);
                s.P("Prop_Umbrella", 6.4f, 0.5f);
            });
            yield return new Scene("road_camp", Zone.Aquarium, 104f, 56.4f, "They waited one night for the road to open. There is a guest book.", (s, d) =>
            {
                s.P("Prop_Tent", 3.6f, -1.3f, 30f);
                s.P("Prop_Campfire", 5.5f, 1.1f);
                d.Book(-1.8f, 0.01f, -1.6f, "red", 20f);
                s.P("Prop_Timber", 7f, 1.5f, 80f);
            });
            yield return new Scene("bicycle_bath", Zone.Aquarium, 91f, 53f, "A tub for shark number two, who was never delivered. It is used by sparrows.", (s, d) =>
            {
                d.Drum(0f, 0f, 0f, 1.3f, 0.7f, "sky", 14);
                d.Drum(0f, 0.7f, 0f, 1.2f, 0.02f, "petrol_l", 14);
                d.Box(0.2f, 0.72f, 0.1f, 0.05f, 0.3f, 0.4f, "steel_d", 20f, -18f);
                d.Solid(0f, 0f, 2.4f, 2.4f, 0.8f);
                Wall(s, d, "Prop_Mural_B", 3f, 4f, 0f, "teal_l");
                s.P("Prop_Crates_B", -4.2f, -2.6f, 20f);
            });
            yield return new Scene("quay_of_shells", Zone.Aquarium, 109f, 64f, "Shells, one for each visitor since opening. The counting child is grown up.", (s, d) =>
            {
                d.Drum(0f, 0f, 0f, 1f, 0.35f, "sand", 11);
                for (int i = 0; i < 16; i++)
                    d.Drum(Mathf.Sin(i * 2.4f) * 0.19f * Mathf.Sqrt(i), 0.35f, Mathf.Cos(i * 2.4f) * 0.19f * Mathf.Sqrt(i), 0.09f, 0.06f, i % 3 == 0 ? "blossom" : i % 3 == 1 ? "bone" : "salmon", 6);
                d.Solid(0f, 0f, 1.8f, 1.8f, 0.45f);
            });
            yield return new Scene("shell_game", Zone.Aquarium, 100.6f, 64.1f, "Three cups, one pearl. The queue of losers was so nice that people lost on purpose.", (s, d) =>
            {
                d.Table(0f, 0f, 1.1f, 0.6f, "pink");
                for (int i = 0; i < 3; i++)
                    d.Drum(i * 0.3f - 0.3f, 0.74f, 0f, 0.09f, 0.14f, "brass", 7);
                d.Drum(0.3f, 0.74f, -0.2f, 0.03f, 0.05f, "white", 6);
                s.P("Prop_Umbrella", -2.2f, -1.6f);
            });
            yield return new Scene("hitchhikers", Zone.Aquarium, 98.2f, 48.6f, "TO THE HILLS, says the cardboard. On the back: or anywhere.", (s, d) =>
            {
                d.Crate(0f, 0f, 0.9f, 0.5f, 0.6f, "wood_l", 14f);
                d.Box(0.1f, 0.5f, 0.1f, 0.9f, 0.5f, 0.03f, "sand", 10f, 12f);
                d.Case(1f, 0f, 0.1f, "teal", 30f);
                s.P("Prop_Planter_C", 0.4f, 1f, 0f);
            });
            yield return new Scene("the_arrow", Zone.Aquarium, 42f, 48f, "The arrow says: there. For thirty years people have gone there and come back content.", (s, d) => s.P("Prop_NeonSign_D", 2.5f, -0.7f, 0f));
            yield return new Scene("glass_tide", Zone.Aquarium, 40.2f, 82.3f, "Sea glass by colour. The blue took nine years.", (s, d) =>
            {
                string[] colors = { "teal", "sky", "green", "white", "blue" };
                for (int i = 0; i < 5; i++)
                {
                    d.Crate(0f, i * 0.5f - 1f, 0.7f, 0.45f, 0.44f, "wood_l", 0f, 0f, colors[i]);
                }
            });
        }

        static IEnumerable<Scene> Boxes()
        {
            // the yard between the two rows
            yield return new Scene("box_derby", Zone.Boxtown, 103.2f, 21f, "Upper Row against Lower Row, 212 to 209. The next goal wins, that was agreed long ago.", (s, d) =>
            {
                s.P("Prop_Goal", -7.4f, 0f, 270f);
                s.P("Prop_Goal", 7.4f, 0f, 90f);
                // the middle line is the painted one of the pitch (HarborBuilder)
                foreach (int a in new[] { -1, 1 })
                    d.Chalk(0f, a * 3.2f, 14.4f, 0.08f);
                d.Ball(2.6f, 0.01f, -1.4f, 0.16f, "white", "black");
            });
            yield return new Scene("subs_bench", Zone.Boxtown, 108f, 33.4f, "The bench for the substitutes. Average age: seventy-one.", (s, d) =>
            {
                d.Bench(0f, 0f, 3.4f, 0f, "box_t");
                d.Bottle(-1f, 0.44f, 0f, "teal_l");
                d.Bar(1.5f, 0.1f, 0.3f, 1.6f, 1f, 0.24f, 0.04f, "wood_l");
                d.Solid(0f, 0f, 3.4f, 0.35f, 0.5f);
            });
            yield return new Scene("score_wall", Zone.Boxtown, 98f, 34f, "Scores since April in chalk. The referee has signed under protest, every day.", (s, d) =>
            {
                d.Board(0f, 0f, 0f, 2.6f, 1.2f, "black", "white", "white", "banana", "white");
                s.P("Prop_Barrels_A", 3.5f, 0f, 12f);
            });
            yield return new Scene("soup_line", Zone.Boxtown, 71f, 17f, "The soup kitchen of box B has its tables where the ball does not reach. Usually.", (s, d) =>
            {
                s.P("Prop_CafeTable", 0.1f, 0.2f, 0f);
                s.P("Prop_Grill", -3.4f, -0.2f);
                s.Smoke(-3.6f, 1.2f, -0.6f);
            });
            yield return new Scene("bath_day", Zone.Boxtown, 51f, 17f, "Saturday: bath day. First the children, then the dog, then the goalkeeper.", (s, d) =>
            {
                d.Drum(0f, 0f, 0f, 0.6f, 0.55f, "steel", 12);
                d.Drum(0f, 0.55f, 0f, 0.54f, 0.04f, "white", 12);
                d.Box(0.2f, 0.6f, 0f, 0.14f, 0.1f, 0.2f, "banana");
                d.Solid(0f, 0f, 1.15f, 1.15f, 0.7f);
                Bucket(d, 1.1f, 0.4f, "coral");
                s.P("Prop_WaterTank", -4.2f, 0.4f);
            });
            yield return new Scene("box_wash", Zone.Boxtown, 79f, 22f, "A line from row to row. The shirts of both teams hang on it, side by side.", (s, d) =>
            {
                d.Pole(0f, -3.2f, 2.5f);
                d.Pole(0f, 3.2f, 2.5f);
                d.Washing(0f, 2.4f, -3.2f, 0f, 2.4f, 3.2f, "sksbskt", "box_r", "box_b", "box_y", "box_t");
                s.P("Prop_Planter_B", 1.6f, -3f, 90f);
            });
            // before the lower row, towards the jungle: gardens and workshops
            yield return new Scene("street_school", Zone.Boxtown, 48f, 1.4f, "Lesson one: what is a harbor? Answer on the slate: a place where things arrive.", (s, d) =>
            {
                d.Board(0f, 1f, 0f, 2.2f, 1.2f, "green", "white", "white", "banana");
                for (int i = 0; i < 6; i++)
                    d.Stool(i % 3 * 0.9f - 0.9f, -0.8f - i / 3 * 0.9f, i % 2 == 0 ? "box_y" : "box_b");
                d.Hopscotch(3.4f, -3.4f);
                s.P("Prop_Crates_A", -4.4f, 0f, 20f);
            });
            yield return new Scene("dominoes", Zone.Boxtown, 60f, 0f, "Dominoes. The box with the double six was moved out of the way, at the request of the double six.", (s, d) =>
            {
                s.P("Prop_CafeTable", 0f, 0f, 20f);
                s.P("Prop_Umbrella", 3.8f, 0.6f);
                s.P("Prop_Planter_C", -3.4f, 1.4f);
            });
            yield return new Scene("box_garden", Zone.Boxtown, 73.2f, 0.4f, "Chillies, onions, beans. The sign says: take one, plant one.", (s, d) =>
            {
                d.Bed4(0f, 0f, 3f, 1.1f, 0f, "poppy", "white");
                d.Bed4(0f, -2.6f, 3f, 1.1f, 0f, "leaf_l", "violet");
                d.Bed4(4.8f, -1.2f, 1.1f, 3.2f, 0f, "banana", "poppy", "banana");
                Bucket(d, -2f, 0.2f, "steel", "sky");
            });
            yield return new Scene("scrap_band", Zone.Boxtown, 49.7f, -8.8f, "Guitar of a petrol can, drums of everything. They were good, that is the worst part.", (s, d) =>
            {
                s.P("Prop_Barrels_B", 0f, 0f, 0f);
                d.Box(1.7f, 0f, 0f, 0.4f, 0.5f, 0.16f, "red", 14f);
                d.Box(1.7f, 0.5f, 0f, 0.07f, 0.7f, 0.05f, "wood_l", 14f);
                d.Stool(1.4f, 0.9f, "box_t");
                s.P("Prop_Hammock", -5.4f, -0.4f, 70f);
                s.P("Prop_Cans_A", 4.6f, -0.1f);
            });
            yield return new Scene("antenna_hill", Zone.Boxtown, 63.9f, -8.8f, "Eleven channels of snow and one with a cooking show. Everybody met here at seven.", (s, d) =>
            {
                s.P("Prop_Antenna", -2.2f, -1.7f);
                d.Crate(-2.4f, -0.4f, 0.8f, 0.6f, 0.6f, "box_b", 10f);
                d.Box(-2.4f, 0.6f, -0.4f, 0.6f, 0.46f, 0.4f, "black", 10f);
                d.Box(-2.44f, 0.66f, -0.61f, 0.46f, 0.34f, 0.02f, "sky", 10f);
                for (int i = 0; i < 4; i++)
                    d.Chair(i * 0.7f - 3.4f, -2.4f + i % 2 * 0.2f, 180f, i % 2 == 0 ? "box_r" : "box_y");
            });
            yield return new Scene("tyre_swing", Zone.Boxtown, 78f, -9.4f, "One swing, eighteen children, a list. The list is the best kept document of the harbor.", (s, d) =>
            {
                d.Bar(-1.4f, 0f, 0f, -1.1f, 2.8f, 0f, 0.13f, "wood");
                d.Bar(1.4f, 0f, 0f, 1.1f, 2.8f, 0f, 0.13f, "wood");
                d.Bar(-1.3f, 2.7f, 0f, 1.3f, 2.7f, 0f, 0.13f, "wood_d");
                d.Bar(0f, 0.9f, 0f, 0f, 2.7f, 0f, 0.04f, "rope");
                d.Drum(0f, 0.42f, 0f, 0.36f, 0.18f, "rubber", 11, 90f);
                foreach (int a in new[] { -1, 1 })
                    d.Solid(a * 1.3f, 0f, 0.35f, 0.3f, 2.8f);
                s.P("Prop_Bench", 0.1f, 0.6f);
            });
            yield return new Scene("pigeon_loft", Zone.Boxtown, 87.7f, 24.5f, "Pigeon post. The birds delivered to the wrong address and made two marriages.", (s, d) =>
            {
                d.Box(0f, 0.8f, 0f, 1.6f, 1.2f, 1f, "box_t");
                d.Box(0f, 2f, 0f, 1.8f, 0.1f, 1.2f, "wood_d");
                for (int i = 0; i < 6; i++)
                    d.Box(i % 3 * 0.46f - 0.46f, 0.92f + i / 3 * 0.5f, -0.51f, 0.26f, 0.3f, 0.02f, "black");
                foreach (int a in new[] { -1, 1 })
                    d.Box(a * 0.65f, 0f, 0f, 0.12f, 0.8f, 0.9f, "wood_d");
                d.Solid(0f, 0f, 1.6f, 1.05f, 2f);
                Wall(s, d, "Prop_Mural_C", 6f, 1.9f, 90f, "box_g");
            });
            yield return new Scene("plane_dream", Zone.Boxtown, 100.7f, 38.1f, "A plane of doors and bicycle parts. It has flown, once, nine metres. There were speeches.", (s, d) =>
            {
                d.Box(0f, 0.5f, 0f, 0.7f, 0.6f, 4f, "box_r");
                d.Box(0f, 1.1f, -0.6f, 6.4f, 0.1f, 1f, "canvas");
                d.Box(0f, 0.9f, 1.8f, 2f, 0.07f, 0.6f, "canvas");
                d.Box(0f, 0.9f, 1.9f, 0.08f, 0.8f, 0.5f, "box_y");
                d.Box(0f, 0.75f, -2.08f, 1.6f, 0.13f, 0.06f, "wood_l", 0f, 0f, 30f);
                foreach (int a in new[] { -1, 1 })
                    d.Drum(a * 0.5f, 0.1f, -0.8f, 0.3f, 0.08f, "rubber", 10, 90f, 90f);
                d.Solid(0f, 0f, 0.9f, 4f, 1.2f);
                d.Solid(0f, -0.6f, 6.4f, 1f, 1.2f);
                s.P("Prop_Crates_C", 5f, 3f, 0f);
            });
            yield return new Scene("runway", Zone.Boxtown, 109f, 40f, "Nine metres, measured by the whole town with their feet.", (s, d) =>
            {
                for (int i = 0; i < 9; i++)
                    d.Chalk(0f, i - 4f, 0.5f, 0.1f);
                d.Pole(1.4f, 4f, 1.8f);
                d.Box(1.7f, 1.4f, 4f, 0.6f, 0.36f, 0.03f, "box_y");
                s.P("Prop_Barrels_A", 3f, 0f, 90f);
                s.P("Prop_Tent", -1.5f, -4.8f, 100f);
            });
            yield return new Scene("hen_ship", Zone.Boxtown, 56f, 21f, "Hens in a lifeboat. Women, children and hens first, said the captain of the hens.", (s, d) =>
            {
                s.P("Ship_Rowboat_A", 1.4f, 0.6f, 78f, 0.05f);
                for (int i = 0; i < 3; i++)
                {
                    d.Box(i * 0.7f - 0.6f, 0f, -1.5f - i % 2 * 0.3f, 0.2f, 0.24f, 0.28f, i == 1 ? "leather" : "white", i * 70f);
                    d.Box(i * 0.7f - 0.6f, 0.24f, -1.56f - i % 2 * 0.3f, 0.09f, 0.12f, 0.09f, "red", i * 70f);
                }
                s.P("Prop_Fence_4", 1.4f, 3f);
                s.P("Prop_Fence_4", 3.56f, 1.1f, 90f);
            });
            yield return new Scene("kiln", Zone.Boxtown, 69.2f, 22.6f, "Bricks for a real house. They have eighty-four, a house needs nine thousand. It was a start.", (s, d) =>
            {
                d.Box(0f, 0f, 0f, 1.5f, 1.1f, 1.3f, "box_r");
                d.Box(0f, 1.1f, 0f, 1.1f, 0.4f, 0.9f, "rust");
                d.Box(0f, 1.5f, 0f, 0.4f, 0.8f, 0.4f, "concrete_d");
                d.Box(0f, 0.2f, -0.66f, 0.6f, 0.5f, 0.03f, "black");
                d.Solid(0f, 0f, 1.5f, 1.3f, 1.6f);
                s.Smoke(0f, 2.4f, 0f);
                for (int i = 0; i < 10; i++)
                    d.Box(1.9f + i % 3 * 0.26f, i / 3 * 0.13f, 0.1f, 0.23f, 0.12f, 0.5f, "coral");
                d.Solid(2.2f, 0.1f, 0.8f, 0.55f, 0.5f);
                s.P("Prop_Timber", -4f, 1f, 20f);
            });
            yield return new Scene("two_chairs_sea", Zone.Boxtown, 75.8f, 18.5f, "Two deck chairs with a view of a wall. Imagine the sea, she said. He did, for both.", (s, d) =>
            {
                d.DeckChair(-0.6f, 0f, 10f, "teal_l");
                d.DeckChair(0.6f, 0f, -10f, "coral");
                d.Cup(0f, 0f, -0.4f, "white");
                s.P("Prop_Umbrella", 1.8f, 0.8f);
                s.P("Prop_Surfboard", -2.4f, 0.8f, 0f);
            });
            yield return new Scene("last_garage", Zone.Boxtown, 95.5f, -0.7f, "An engine in pieces, each on a clean rag, each with a number. Number nine is missing.", (s, d) =>
            {
                d.Rug(0f, 0f, 2.4f, 1.6f, "canvas", "cloth_b");
                for (int i = 0; i < 8; i++)
                    d.Drum(i % 4 * 0.5f - 0.75f, 0.05f, i / 4 * 0.6f - 0.3f, 0.09f + i % 3 * 0.04f, 0.12f, i % 2 == 0 ? "steel" : "iron", 7);
                d.Crate(2.2f, 0.4f, 1f, 0.8f, 0.7f, "steel_d", 8f);
                d.Tyre(-2.2f, 0f, 0.5f);
                d.Tyre(-2.2f, 0.22f, 0.5f);
                d.Solid(-2.2f, 0.5f, 0.7f, 0.7f, 0.5f);
                s.P("Prop_Forklift", 6.4f, 1f, 110f);
            });
            yield return new Scene("fence_of_doors", Zone.Boxtown, 102f, -7f, "Doors of flats that are gone. All have been knocked on, out of politeness.", (s, d) =>
            {
                string[] colors = { "box_r", "mint", "white", "box_b", "banana" };
                for (int i = 0; i < 5; i++)
                {
                    d.Box(i * 0.96f - 1.92f, 0f, 0f, 0.9f, 2f, 0.08f, colors[i], i % 2 * 4f);
                    d.Box(i * 0.96f - 1.6f, 0.95f, -0.07f, 0.07f, 0.07f, 0.08f, "brass");
                }
                d.Solid(0f, 0f, 4.8f, 0.2f, 2f);
                s.P("Prop_Planter_A", -4.4f, 0f, 10f);
            });
            // the east quay
            yield return new Scene("crane_nest", Zone.Boxtown, 39.9f, -12.7f, "The crane man came down once a week. The storks above him never did.", (s, d) =>
            {
                s.P("Prop_Ropes_B", 0.6f, 0.6f, 20f);
                s.P("Prop_Crates_B", 0.9f, 11.8f, 80f);
                d.Box(-0.4f, 0f, 3f, 0.9f, 0.4f, 0.9f, "wood_l", 10f);
                d.Box(-0.4f, 0.4f, 3f, 0.4f, 0.14f, 0.3f, "leather", 30f);
            });
            yield return new Scene("steps_ferry", Zone.Boxtown, 32f, 4.6f, "FERRY TO THE HERRING. Leaves when it is full, or when somebody sings.", (s, d) =>
            {
                s.P("Prop_Signs_B", 0f, 0f, 90f);
                s.P("Prop_Bench", 0.4f, 2.4f, 90f);
                s.P("Prop_LifeRing", 0.4f, -2.4f, 90f);
            });
            yield return new Scene("quay_grill", Zone.Boxtown, 33.6f, 22f, "Squid on a stick. He gives you two and says that it was three.", (s, d) =>
            {
                s.P("Prop_FoodCart_B", 0f, 0f, 90f);
                s.P("Prop_CafeTable", 0.4f, -4.4f, 10f);
                s.P("Prop_Barrels_A", 0.4f, 5.1f, 90f);
                s.Smoke(0f, 2.4f, 0f);
            });
            yield return new Scene("harpoon_pillows", Zone.Boxtown, 34.7f, -17f, "Sandbags, sewn from curtains. War with flowers on it.", (s, d) =>
            {
                s.P("Prop_Sandbags", 0f, 0f, 90f);
                d.Box(0.2f, 0.95f, 0f, 0.5f, 0.14f, 0.7f, "blossom", 8f);
                s.P("Prop_Crates_A", 5.3f, 0.4f, 30f);
            });
            yield return new Scene("gate_of_boxtown", Zone.Boxtown, 38.6f, 40.4f, "BOXTOWN, population: come in.", (s, d) =>
            {
                s.P("Prop_NeonSign_C", 2.3f, -3.4f, 90f);
                s.P("Prop_Planter_C", 1.2f, -4.3f, 90f);
                s.P("Prop_Scooter", 5.1f, 0f, 100f);
            });
            yield return new Scene("upper_back_lane", Zone.Boxtown, 62f, 42f, "Behind the upper row: gas bottles, gossip and a very old parrot cage, open.", (s, d) =>
            {
                for (int i = 0; i < 3; i++)
                    d.Drum(i * 0.4f - 0.4f, 0f, 0f, 0.17f, 0.9f, i == 1 ? "box_r" : "steel", 8);
                d.Solid(0f, 0f, 1.2f, 0.36f, 0.9f);
                d.Drum(2f, 0.8f, 0f, 0.3f, 0.6f, "brass", 8);
                d.Pole(2f, 0f, 0.8f, "iron");
                s.P("Prop_Barrels_B", -5.4f, 0f, 10f);
                s.P("Prop_Bin", 5.6f, 0.2f);
                s.P("Prop_Laundry_A", 11f, 0.6f);
                s.P("Prop_Crates_B", 16.4f, 0f, 15f);
            });
            yield return new Scene("chess_uncle", Zone.Boxtown, 91f, 41f, "White to move since Whitsun. Do not touch, he is thinking.", (s, d) =>
            {
                d.Table(0f, 0f, 0.8f, 0.8f, "wood");
                d.Chess(0f, 0.74f, 0f, 10f);
                d.Chair(-0.8f, 0f, 270f, "box_t");
                d.Chair(0.8f, 0f, 90f, "box_y");
                s.P("Prop_Planter_B", 2.9f, 2.2f, 10f);
            });
            // the upper walks: 4 m wide, half of it stays free
            yield return new Scene("roof_melons", Zone.Boxtown, 55.1f, 30.1f, "Melons with a sea view. They are carried down in a pram.", (s, d) => d.Bed4(0f, 0.4f, 2f, 0.7f, 0f, "leaf_l"), 1);
            yield return new Scene("sky_chairs", Zone.Boxtown, 69f, 30f, "From here one saw the ship that did not leave. They kept the chairs all the same.", (s, d) =>
            {
                d.DeckChair(-0.5f, 0f, 0f, "box_y");
                d.DeckChair(0.5f, 0f, 0f, "box_t");
                Lantern(d, 1.2f, 0f, 0.3f);
            }, 1);
            yield return new Scene("walk_library", Zone.Boxtown, 54.7f, 7.4f, "Eleven books. All have a new ending, written by whoever could not stand the old one.", (s, d) =>
            {
                d.Box(0f, 0f, 0.3f, 1.2f, 1.4f, 0.3f, "wood");
                string[] colors = { "red", "teal", "banana", "blue", "mint", "violet" };
                for (int i = 0; i < 12; i++)
                    d.Box(i % 6 * 0.17f - 0.43f, 0.3f + i / 6 * 0.5f, 0.13f, 0.12f, 0.32f, 0.08f, colors[i % 6]);
                d.Solid(0f, 0.3f, 1.2f, 0.34f, 1.4f);
            }, 1);
            yield return new Scene("walk_radio", Zone.Boxtown, 68.6f, 8.5f, "The radio plays one station: the sea, live.", (s, d) =>
            {
                d.Crate(0f, 0.2f, 0.7f, 0.6f, 0.5f, "box_b");
                d.Radio(0f, 0.6f, 0.2f);
                d.Flowers(0.8f, 0f, 0.2f, "hibiscus", "box_y");
            }, 1);
            yield return new Scene("bus_home", Zone.Boxtown, 96f, 6f, "The front half of a bus. Next stop: breakfast.", (s, d) =>
            {
                d.Box(0f, 0.35f, 0f, 2.2f, 0.9f, 3.4f, "box_y");
                d.Box(0f, 1.25f, 0.05f, 2.1f, 0.8f, 3.3f, "glass");
                d.Box(0f, 2.05f, 0f, 2.3f, 0.14f, 3.5f, "white");
                foreach (int a in new[] { -1, 1 })
                    d.Drum(a * 1.05f, 0f, -0.9f, 0.4f, 0.2f, "rubber", 10, 90f, 90f);
                d.Box(0f, 1.4f, -1.62f, 1.7f, 0.5f, 0.02f, "coral");
                d.Solid(0f, 0f, 2.3f, 3.5f, 2.2f);
                d.Flowers(-1.5f, 0f, -1.3f, "hibiscus", "box_t");
                s.P("Prop_Bin", 2.8f, 1.2f);
            });
            yield return new Scene("letter_forge", Zone.Boxtown, 86.7f, -1.2f, "He cut names from sheet metal, for doors. The pile that is left over spells SORRY TWICE.", (s, d) =>
            {
                d.Crate(0f, 0f, 1.6f, 0.8f, 0.8f, "steel_d", 6f);
                for (int i = 0; i < 6; i++)
                    d.Box(i % 3 * 0.4f - 0.4f, 0.8f + i * 0.02f, i / 3 * 0.3f - 0.15f, 0.26f, 0.02f, 0.3f, i % 2 == 0 ? "box_r" : "brass", i * 24f);
                s.P("Prop_Weld", 0f, 2f, 20f);
            });
            yield return new Scene("marble_run", Zone.Boxtown, 106f, 6f, "Gutter, funnel, bathtub: a marble needs forty seconds. The record is an hour, there was a snail.", (s, d) =>
            {
                for (int i = 0; i < 4; i++)
                {
                    float y = 1.7f - i * 0.4f;
                    d.Box(0f, y, 0.2f * i - 0.3f, 2.2f, 0.07f, 0.14f, i % 2 == 0 ? "box_b" : "box_y", 0f, 0f, i % 2 == 0 ? -7f : 7f);
                }
                d.Pole(-1.1f, 0f, 2f);
                d.Pole(1.1f, 0f, 2f);
                d.Solid(0f, 0f, 2.4f, 0.9f, 1.8f);
                s.P("Prop_Crates_B", 4f, -1f, 0f);
            });
            yield return new Scene("weather_goat", Zone.Boxtown, 93f, -14.6f, "The stone hangs still: no wind. The stone is wet: rain. The stone is gone: storm, or cousins.", (s, d) =>
            {
                d.Bar(-0.7f, 0f, 0f, 0f, 1.9f, 0f, 0.09f, "wood");
                d.Bar(0.7f, 0f, 0f, 0f, 1.9f, 0f, 0.09f, "wood");
                d.Bar(0f, 1f, 0f, 0f, 1.85f, 0f, 0.03f, "rope");
                d.Drum(0f, 0.76f, 0f, 0.17f, 0.26f, "concrete_d", 7);
                d.Solid(0f, 0f, 1.6f, 0.4f, 1.8f);
                s.P("Prop_Timber", 3.6f, 1f, 60f);
            });
        }
    }
}
