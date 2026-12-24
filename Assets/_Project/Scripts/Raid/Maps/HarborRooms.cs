using System.Collections.Generic;
using Scene = Dustline.Raid.HarborDressing.Scene;
using Zone = Dustline.Raid.HarborZone;

namespace Dustline.Raid
{
    // What people left inside. The models bring their furniture; this is the one thing in each room that says who lived there,
    // so that no two houses of the same model are the same. Named in_ and the landmark. All of it is small and stands at a
    // free piece of wall.
    public static class HarborRooms
    {
        public static IEnumerable<Scene> Rooms()
        {
            // ----- the village on stilts: five models, eleven households -----
            yield return new Scene("in_stilt_1", Zone.StiltVillage, -102f, 50f, "A school for three children. Today's word: horizon.", (s, d) =>
            {
                d.Crate(0f, 0f, 0.7f, 0.4f, 0.45f, "wood_l");
                d.Book(-0.15f, 0.4f, 0f, "coral", 12f);
                d.Book(0.18f, 0.4f, 0.05f, "teal", -20f);
                d.Solid(0f, 0f, 0.7f, 0.45f, 0.5f);
            });
            yield return new Scene("in_stilt_2", Zone.StiltVillage, -84.2f, 50f, "Forty jars of buttons. He sold fish, she only took buttons for change.", (s, d) =>
            {
                string[] colors = { "coral", "teal", "hazard", "sky", "pink", "white" };
                d.Crate(0f, 0f, 0.8f, 0.5f, 0.4f, "wood");
                for (int i = 0; i < 6; i++)
                    d.Drum(i % 3 * 0.24f - 0.24f, 0.5f, i / 3 * 0.18f - 0.09f, 0.07f, 0.16f, colors[i], 7);
                d.Solid(0f, 0f, 0.8f, 0.4f, 0.7f);
            });
            yield return new Scene("in_stilt_3", Zone.StiltVillage, -72f, 50f, "Three suitcases, packed since the first siren. In the smallest: a teddy, on top, so it can breathe.", (s, d) =>
            {
                d.Case(0f, 0f, 0f, "leather", 4f, 0.8f, 0.24f, 0.5f);
                d.Case(0f, 0.24f, 0f, "teal", -6f);
                d.Teddy(0f, 0.44f, 0f, "sand");
                d.Solid(0f, 0f, 0.8f, 0.5f, 0.6f);
            });
            yield return new Scene("in_stilt_4", Zone.StiltVillage, -103.6f, 61f, "He built the harbor from matches. It is finished but for the crane, there were no more matches.", (s, d) =>
            {
                d.Table(0f, 0f, 0.8f, 0.5f, "wood_l");
                for (int i = 0; i < 5; i++)
                    d.Box(i * 0.13f - 0.26f, 0.74f, i % 2 * 0.16f - 0.08f, 0.09f, 0.08f + i % 3 * 0.05f, 0.1f, "sand");
                d.Solid(0f, 0f, 0.8f, 0.5f, 0.8f);
            });
            yield return new Scene("in_stilt_5", Zone.StiltVillage, -104.5f, 70.4f, "Shoes for eight feet. They left barefoot, it was August.", (s, d) =>
            {
                string[] colors = { "coral", "petrol", "leather", "hazard" };
                for (int i = 0; i < 4; i++)
                    d.Shoes(i * 0.32f - 0.48f, 0f, 0f, colors[i]);
            });
            yield return new Scene("in_stilt_6", Zone.StiltVillage, -74.2f, 60.1f, "A drum kit of pots. The neighbours asked for it to be moved to the mainland.", (s, d) =>
            {
                d.Pot(-0.3f, 0f, 0f, "petrol", 0.2f);
                d.Pot(0.12f, 0f, 0.1f, "coral", 0.16f);
                d.Pot(0.45f, 0f, -0.05f, "steel", 0.13f);
                d.Solid(0.05f, 0f, 1f, 0.45f, 0.4f);
            });
            yield return new Scene("in_stilt_7", Zone.StiltVillage, -73.6f, 69.2f, "The radio is warm. Nobody admits to it.", (s, d) =>
            {
                d.Crate(0f, 0f, 0.6f, 0.55f, 0.45f, "buoy_w");
                d.Radio(0f, 0.55f, 0f, 8f, "teal");
                d.Solid(0f, 0f, 0.6f, 0.45f, 0.8f);
            });
            yield return new Scene("in_stilt_8", Zone.StiltVillage, -85.1f, 71.3f, "Everything here is lashed down. She was a cook at sea for thirty years and does not trust floors.", (s, d) =>
            {
                d.Crate(0f, 0f, 0.8f, 0.6f, 0.45f, "deck");
                d.Box(-0.2f, 0.6f, 0f, 0.05f, 0.02f, 0.47f, "rope");
                d.Box(0.2f, 0.6f, 0f, 0.05f, 0.02f, 0.47f, "rope");
                d.Bottle(0f, 0.6f, 0f, "green");
                d.Solid(0f, 0f, 0.8f, 0.45f, 0.8f);
            });
            yield return new Scene("in_stilt_9", Zone.StiltVillage, -98.4f, 82.2f, "A chessboard, white to move. The other board stands across the water; they shouted.", (s, d) =>
            {
                d.Crate(0f, 0f, 0.6f, 0.6f, 0.6f, "wood_d");
                d.Chess(0f, 0.6f, 0f, 0f);
                d.Solid(0f, 0f, 0.6f, 0.6f, 0.7f);
            });
            yield return new Scene("in_stilt_10", Zone.StiltVillage, -80.85f, 83.7f, "The other board. Black has thought about it since June.", (s, d) =>
            {
                d.Drum(0f, 0f, 0f, 0.3f, 0.62f, "buoy", 10);
                d.Chess(0f, 0.62f, 0f, 45f);
                d.Solid(0f, 0f, 0.6f, 0.6f, 0.7f);
            });
            yield return new Scene("in_stilt_11", Zone.StiltVillage, -72.6f, 82f, "A cradle made of half a barrel. It rocks when a boat goes by.", (s, d) =>
            {
                d.Box(0f, 0.08f, 0f, 0.8f, 0.3f, 0.45f, "wood");
                d.Box(0.05f, 0.38f, 0f, 0.6f, 0.05f, 0.38f, "sky");
                d.Solid(0f, 0f, 0.8f, 0.45f, 0.45f);
            });

            // ----- on board and up the light -----
            yield return new Scene("in_ship_hold_a", Zone.Freighter, -20.1f, -24.2f, "The stowaways' corner: two cups, one blanket, a calendar of a country that no longer exists.", (s, d) =>
            {
                d.Crate(0f, 0f, 0.7f, 0.45f, 0.5f, "wood_l");
                d.Cup(-0.12f, 0.45f, 0f, "coral");
                d.Cup(0.14f, 0.45f, 0.06f, "sky");
                d.Solid(0f, 0f, 0.7f, 0.5f, 0.5f);
            });
            yield return new Scene("in_ship_hold_b", Zone.Freighter, -3.5f, -25f, "Freight without papers: one crate of snow globes. It snows on twelve harbors.", (s, d) =>
            {
                d.Crate(0f, 0f, 0.8f, 0.5f, 0.5f, "wood");
                for (int i = 0; i < 3; i++)
                {
                    d.Drum(i * 0.22f - 0.22f, 0.5f, 0f, 0.07f, 0.04f, "wood_d", 7);
                    d.Drum(i * 0.22f - 0.22f, 0.54f, 0f, 0.06f, 0.1f, "ice", 7);
                }
                d.Solid(0f, 0f, 0.8f, 0.5f, 0.6f);
            });
            yield return new Scene("in_ship_stern", Zone.Freighter, 13.5f, -23.4f, "The engineer's garden. The engine room had the best climate on board.", (s, d) =>
            {
                d.Flowers(-0.25f, 0f, 0f, "hibiscus", "coral");
                d.Flowers(0.2f, 0f, 0.05f, "banana", "teal");
            });
            yield return new Scene("in_lighthouse", Zone.Lighthouse, -103f, 19f, "The keeper's log, 41 volumes. Every entry ends with: nothing to report, beautiful.", (s, d) =>
            {
                string[] colors = { "petrol", "coral", "leather", "teal", "sand" };
                for (int i = 0; i < 5; i++)
                    d.Book(i % 2 * 0.03f, i * 0.06f, 0f, colors[i], i * 7f - 14f);
                d.Solid(0f, 0f, 0.35f, 0.35f, 0.35f);
            });

            // ----- the boxes -----
            yield return new Scene("in_box_a", Zone.Boxtown, 48.4f, 34.2f, "Six toothbrushes in a tin, each with a name. One says GUEST.", (s, d) =>
            {
                d.Crate(0f, 0f, 0.6f, 0.7f, 0.4f, "box_t");
                d.Drum(0f, 0.7f, 0f, 0.07f, 0.12f, "steel", 8);
                for (int i = 0; i < 3; i++)
                    d.Box(i * 0.04f - 0.04f, 0.78f, 0f, 0.015f, 0.13f, 0.015f, i == 0 ? "coral" : i == 1 ? "teal" : "hazard");
                d.Solid(0f, 0f, 0.6f, 0.4f, 0.9f);
            });
            yield return new Scene("in_box_c", Zone.Boxtown, 75.5f, 34.9f, "Her sewing table. The flags of nine shipping lines have become one summer dress.", (s, d) =>
            {
                d.Table(0f, 0f, 0.9f, 0.5f, "wood_l");
                d.Box(-0.1f, 0.74f, 0f, 0.32f, 0.22f, 0.14f, "black");
                d.Box(0.25f, 0.74f, 0f, 0.26f, 0.04f, 0.34f, "coral");
                d.Solid(0f, 0f, 0.9f, 0.5f, 0.95f);
            });
            yield return new Scene("in_box_d", Zone.Boxtown, 48.1f, 12.2f, "A bottle per letter that was answered. There are three. The crate would take sixty.", (s, d) =>
            {
                d.Crate(0f, 0f, 0.8f, 0.35f, 0.5f, "wood_d");
                for (int i = 0; i < 3; i++)
                    d.Bottle(i * 0.18f - 0.18f, 0.35f, 0f, i == 1 ? "coral" : "green");
                d.Solid(0f, 0f, 0.8f, 0.5f, 0.6f);
            });
            yield return new Scene("in_box_f", Zone.Boxtown, 76f, 12f, "The trophy of the box league. It is a lamp.", (s, d) =>
            {
                d.Crate(0f, 0f, 0.5f, 0.6f, 0.5f, "box_y");
                d.Drum(0f, 0.6f, 0f, 0.1f, 0.05f, "wood_d", 8);
                d.Drum(0f, 0.65f, 0f, 0.03f, 0.2f, "brass", 6);
                d.Drum(0f, 0.85f, 0f, 0.12f, 0.12f, "brass", 9);
                d.Solid(0f, 0f, 0.5f, 0.5f, 1f);
            });
        }
    }
}
