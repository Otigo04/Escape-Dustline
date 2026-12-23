using System.Collections.Generic;
using Prop = Dustline.Raid.HarborLayout.Prop;

namespace Dustline.Raid
{
    // What stands at Rust Harbor without a tale of its own: lamps along the quays and streets, bollards, the jungle, and what
    // the sea left on the beach. The places were picked once so that nothing stands in anything, on a way or too close to
    // something else for a body to pass, and are written down here: every raid finds the same forest. Checked by
    // HarborContentTests.
    public static partial class HarborDressing
    {
        // piece, then x, z and yaw of each
        static readonly (string piece, float[] at)[] grown =
        {
            ("Quay_Bollard", new[] { -61f, -41.5f, 90f, -61f, -33.5f, 90f, -53.5f, 15f, 0f, -37.5f, 15f, 0f, -29.5f, 15f, 0f, -21.5f, 15f, 0f, -13.5f, 15f, 0f, -5.5f, 15f, 0f, 2.5f, 15f, 0f,
                10.5f, 15f, 0f, 18.5f, 15f, 0f, -93.5f, 23f, 180f, -86.1f, 23f, 180f, -70.1f, 23f, 180f, -40f, -32.9f, 0f }),
            ("Quay_Lamp", new[] { -82.3f, 23.1f, 276f, -68.9f, 17f, 96f, -52.7f, 21.5f, 269f, -37.6f, 17.1f, 89f, -21.5f, 21.8f, 273f, -7.8f, 16.5f, 93f, 7.2f, 15.7f, 93f, 23.1f, 18.2f,
                300f, 28.1f, 3.4f, 0f, 28.1f, -11.6f, 0f, 28.1f, -27.6f, 0f, 17.3f, -35.4f, 246f, 4.1f, -44.3f, 90f, -10.9f, -39.7f, 270f, -25.9f, -43.8f, 90f, -37.7f, -37.8f, 89f, -52.6f,
                -38.2f, 89f, -60.6f, -47.1f, 55f, -77.9f, -45f, 263f, -91.7f, -45.9f, 268f, 25.8f, 28.8f, 198f, 35f, 42.3f, 222f, 37f, 56.1f, 184f, 37.1f, 71.9f, 180f, 46.5f, 89.9f, 260f,
                63f, 84.5f, 90f, 79f, 92.3f, 270f, 93.4f, 91.8f, 276f, 111.3f, 89.9f, 276f, 93.4f, 80.2f, 118f, 107.8f, 72.8f, 2f, 100.1f, 57.6f, 191f, 95.9f, 44.3f, 231f, 87.6f, 30f, 180f,
                87.6f, 14f, 180f, 93.6f, -2.3f, 6f, 74.7f, -9.7f, 81f, 60.6f, -2.8f, 275f, 44.6f, -1.5f, 274f, 8.8f, 25.9f, 2f, 2.9f, 38.5f, 190f, 8.7f, 50.6f, 342f, 8.7f, 59.8f, 17f, 4.2f,
                72.9f, 185f, -47.4f, 71f, 180f, -37.9f, 83.4f, 255f, -21.2f, 83.4f, 283f, -59.6f, -64f, 180f, -59.6f, -80f, 180f, 18.8f, -45.9f, 266f, 29.6f, -56f, 0f, 29.6f, -72f, 0f,
                29.6f, -88f, 0f }),
            ("Wild_Banana_A", new[] { 54.5f, -85.4f, 270f, 30.2f, -85.2f, 110f, 71.2f, -91.3f, 80f, 78.8f, -31.5f, 80f }),
            ("Wild_Banana_B", new[] { 62.6f, -76.1f, 20f, 99.7f, -88.1f, 280f, 94.6f, -80.1f, 20f, 31.8f, -62f, 70f, 59f, -22.3f, 160f }),
            ("Wild_Driftwood_A", new[] { -109.8f, -71.2f, 50f, -110.8f, -61.7f, 120f }),
            ("Wild_Driftwood_B", new[] { -99.9f, -59.9f, 60f, -104.4f, -89.4f, 50f }),
            ("Wild_Driftwood_C", new[] { -73.2f, -57.6f, 130f, -100.5f, -81.8f, 110f }),
            ("Wild_Fern_A", new[] { 57.5f, -46.4f, 40f, 45.7f, -55.9f, 220f, 89.3f, -36.6f, 350f, 89.6f, -19.8f, 40f, 53.1f, -79.4f, 300f, 93.3f, -34f, 50f, 61f, -43.9f, 280f, 59.3f, -68.8f,
                320f, 91.7f, -84.9f, 350f, 61.1f, -27f, 50f, 50.8f, -88.4f, 240f, 52.7f, -34.1f, 300f, 75.6f, -89f, 230f, 92.7f, -90.3f, 180f, 89.7f, -81.1f, 350f, 68.1f, -78.1f, 340f,
                52.8f, -22f, 170f, 67.2f, -34.5f, 120f, 79.7f, -20.5f, 280f, 53.2f, -66.8f, 340f, 101.2f, -67.1f, 180f, 60.9f, -92.3f, 150f, 42.8f, -91.4f, 20f, 101.3f, -31.8f, 80f, 97.8f,
                -72.6f, 230f, 56.7f, -37.5f, 340f, 30.5f, -43.9f, 250f, 55f, -17.4f, 320f, 35.7f, -17.4f, 300f, 29.7f, -11.7f, 200f, 59.9f, -10f, 100f }),
            ("Wild_Fern_B", new[] { 87.9f, -91.6f, 80f, 50f, -38.5f, 130f, 59.6f, -19.7f, 230f, 65.9f, -25.5f, 300f, 71.7f, -88.9f, 210f, 76.3f, -81.1f, 280f, 30.7f, -89.8f, 270f, 30.9f,
                -80.7f, 270f, 61.5f, -73.7f, 200f, 92.8f, -77.5f, 280f, 38.3f, -91.4f, 320f, 56.4f, -53.7f, 340f, 75.9f, -29.2f, 150f, 97.8f, -38.9f, 290f, 48.4f, -19.8f, 160f, 37.6f,
                -55.9f, 70f, 50.6f, -57.5f, 130f, 55.2f, -58.4f, 60f, 62.8f, -80.2f, 150f, 99.2f, -44.6f, 120f, 81.7f, -90.7f, 20f, 99.6f, -85.8f, 150f, 87.9f, -28.8f, 90f, 101.1f, -82.3f,
                270f, 53.8f, -50.2f, 0f, 70f, -26.5f, 70f, 48.6f, -12.7f, 0f, 43.2f, -12.8f, 190f, 53.4f, -10.8f, 190f }),
            ("Wild_Fern_C", new[] { 34.2f, -63.9f, 330f, 31.4f, -38.2f, 60f, 90.2f, -25.2f, 130f, 49f, -92.1f, 170f, 100.2f, -78.2f, 340f, 60.4f, -36.2f, 80f, 95.5f, -82.6f, 260f, 96.5f,
                -24.6f, 190f, 32.8f, -23.5f, 10f, 41.3f, -44.7f, 10f, 31.2f, -56.4f, 340f, 37.1f, -49.8f, 210f, 78.5f, -34.5f, 280f, 72.6f, -33.9f, 10f, 65.7f, -83.9f, 80f, 72.4f, -23.7f,
                280f, 34.4f, -90.6f, 60f, 40.2f, -21.7f, 170f, 54.1f, -40.9f, 320f, 31f, -71.1f, 80f, 66.3f, -20.9f, 130f, 59.5f, -78.6f, 350f, 35.3f, -60.4f, 260f, 64.1f, -89.6f, 250f,
                31.1f, -28.8f, 200f, 40.2f, -26f, 150f }),
            ("Wild_Flower_A", new[] { 30.7f, -66.9f, 260f, 100.7f, -92.5f, 20f, 84.5f, -90.8f, 40f, 35.5f, -49.1f, 200f, 31.2f, -42.5f, 10f, 102f, -32.6f, 90f }),
            ("Wild_Flower_B", new[] { 74.5f, -83.4f, 260f, 58.4f, -34.5f, 220f, 54.1f, -56.3f, 60f, 29.9f, -82.5f, 50f, 34.2f, -61.5f, 250f }),
            ("Wild_Flower_C", new[] { 55.2f, -40.1f, 180f, 72.2f, -25.1f, 80f, 58.7f, -91.9f, 200f, 101.1f, -47.3f, 40f }),
            ("Wild_Flower_D", new[] { 57.2f, -68.1f, 90f, 100.4f, -84.3f, 350f, 91f, -80.1f, 100f, 91.7f, -88f, 190f, 66.4f, -89.3f, 290f }),
            ("Wild_Lianas_A", new[] { 71.6f, -20.9f, 110f, 36.6f, -19.8f, 150f, 48.2f, -22.6f, 190f, 32.8f, -42.7f, 180f }),
            ("Wild_Lianas_B", new[] { 95.7f, -38f, 310f, 50.8f, -40.3f, 250f, 101.2f, -25.8f, 80f, 83.7f, -86.9f, 220f }),
            ("Wild_Mushrooms_A", new[] { 40.3f, -24.3f, 340f, 62.7f, -27.4f, 40f, 74.2f, -90.2f, 80f, 101.2f, -22.1f, 210f, 62f, -40.7f, 60f }),
            ("Wild_Mushrooms_B", new[] { 95.2f, -34.6f, 150f, 68.3f, -81f, 150f, 50.1f, -34.1f, 210f, 40.1f, -41.2f, 230f, 31.7f, -20f, 340f }),
            ("Wild_Palm_A", new[] { 77.3f, -27.6f, 30f, 33f, -32.8f, 0f, 59.2f, -27.8f, 130f, 98.1f, -35.8f, 110f }),
            ("Wild_Palm_B", new[] { 52.8f, -37.3f, 350f, 61.2f, -38.8f, 140f, 36.4f, -92f, 220f, 52.7f, -58.4f, 110f }),
            ("Wild_Palm_C", new[] { 110.5f, -19.5f, 140f, 30.3f, -33f, 30f, 45.7f, -91.1f, 100f, 98.2f, -28.6f, 350f, 45.1f, -19.5f, 20f }),
            ("Wild_Reeds", new[] { -95f, -87.7f, 20f, -71.5f, -77.8f, 150f }),
            ("Wild_Rocks_A", new[] { -110.3f, -80.8f, 250f, -94.3f, -45.8f, 0f }),
            ("Wild_Rocks_B", new[] { -63.1f, -82.3f, 190f, -60.9f, -73.4f, 80f }),
            ("Wild_Rocks_C", new[] { -111.8f, -46.2f, 0f, -83.5f, -78.2f, 10f }),
            ("Wild_Roots_A", new[] { 43.3f, -59.5f, 120f, 85.6f, -23.2f, 100f, 64.1f, -75.9f, 10f, 35f, -28.2f, 180f, 49f, -62.8f, 70f }),
            ("Wild_Roots_B", new[] { 45.2f, -46.2f, 170f, 88.1f, -31.5f, 200f, 69.8f, -34.9f, 200f, 101.2f, -38.1f, 70f, 58.8f, -46.3f, 80f, 111.3f, -21.9f, 330f }),
            ("Wild_Roots_C", new[] { 64.5f, -20.6f, 130f, 76.2f, -33.2f, 30f, 52.7f, -26.4f, 210f, 36.2f, -88.8f, 340f }),
            ("Wild_Tree_A", new[] { 77.6f, -91f, 200f, 53.1f, -91.6f, 30f, 98.3f, -78.1f, 110f, 48.7f, -26.3f, 110f, 53.8f, -19.6f, 260f }),
            ("Wild_Tree_B", new[] { 58.4f, -74.9f, 100f, 66.2f, -82.2f, 100f, 44f, -45.1f, 270f, 62.7f, -90.6f, 290f }),
            ("Wild_Tree_C", new[] { 42f, -20.4f, 180f, 68.8f, -21f, 280f, 30.3f, -23.7f, 30f, 32.2f, -58.9f, 240f, 34.4f, -50f, 20f }),
            ("Wild_Tree_D", new[] { 94.5f, -86.1f, 280f, 81.1f, -19.5f, 290f, 30.8f, -41f, 40f, 85.1f, -84.2f, 210f, 98.1f, -23.5f, 160f }),
            ("Wild_Undergrowth_A", new[] { 55.2f, -35.2f, 140f, 60f, -80.8f, 90f, 55.3f, -23.6f, 280f, 85.1f, -20.5f, 240f, 100.4f, -42.4f, 220f, 59.2f, -40.7f, 80f }),
            ("Wild_Undergrowth_B", new[] { 38.1f, -22.8f, 340f, 99f, -91.2f, 40f, 89.4f, -87.5f, 320f, 47.7f, -89.1f, 240f, 97f, -32.2f, 240f, 74.9f, -19.6f, 170f, 101f, -28.9f, 0f }),
            ("Wild_Undergrowth_C", new[] { 97.6f, -81.4f, 350f, 33.7f, -35.9f, 10f, 37.3f, -62.7f, 110f, 65.4f, -78.5f, 260f, 86.4f, -33.8f, 200f, 93.8f, -88.3f, 280f }),
            ("Wild_Undergrowth_D", new[] { 47.7f, -42.9f, 30f, 45f, -24.8f, 240f, 87.2f, -81.6f, 350f, 68.6f, -23.9f, 70f, 100.8f, -72.7f, 250f, 56.7f, -91.3f, 200f, 107.4f, -19.2f, 300f }),
        };

        public static IEnumerable<Prop> Grown()
        {
            foreach (var (piece, at) in grown)
                for (int i = 0; i < at.Length; i += 3)
                    yield return new Prop(piece, at[i], at[i + 1], at[i + 2]);
            // every fourth bollard belongs to a gull
            float[] bollards = System.Array.Find(grown, g => g.piece == "Quay_Bollard").at;
            for (int i = 0; bollards != null && i < bollards.Length; i += 12)
                yield return new Prop("Wild_Gull_Sit", bollards[i], bollards[i + 1], i * 25f % 360f, 0, null, HarborKit.Info("Quay_Bollard").Size.y);
        }
    }
}
