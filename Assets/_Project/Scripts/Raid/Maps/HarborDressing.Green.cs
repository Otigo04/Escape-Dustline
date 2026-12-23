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
            ("Quay_Bollard", new[] { -61f, -41.5f, 90f, -61f, -33.5f, 90f, -61.5f, 15f, 0f, -53.5f, 15f, 0f, -37.5f, 15f, 0f, -29.5f, 15f, 0f, -21.5f, 15f, 0f, -13.5f, 15f, 0f, -5.5f, 15f,
                0f, 2.5f, 15f, 0f, 10.5f, 15f, 0f, 18.5f, 15f, 0f, -93.5f, 23f, 180f, -86.1f, 23f, 180f, -70.1f, 23f, 180f }),
            ("Quay_Lamp", new[] { -82.3f, 23.1f, 276f, -68.9f, 17f, 96f, -52.7f, 21.5f, 269f, -37.6f, 17.1f, 89f, -21.5f, 21.8f, 273f, -7.8f, 16.5f, 93f, 7.2f, 15.7f, 93f, 23.1f, 18.2f,
                300f, 28.1f, 3.4f, 0f, 28.1f, -11.6f, 0f, 28.1f, -27.6f, 0f, 17.3f, -35.4f, 246f, 4.1f, -44.3f, 90f, -10.9f, -39.7f, 270f, -25.9f, -43.7f, 90f, -37.8f, -37.8f, 89f, -52.8f,
                -38.2f, 89f, -78f, -45f, 263f, -91.8f, -45.9f, 268f, 25.8f, 28.8f, 198f, 34.4f, 41.6f, 222f, 37f, 56.1f, 184f, 37.1f, 71.9f, 180f, 46.5f, 89.9f, 260f, 63f, 84.5f, 90f, 79f,
                92.3f, 270f, 93.4f, 91.8f, 276f, 111.3f, 89.9f, 276f, 93.4f, 80.2f, 118f, 107.8f, 72.8f, 2f, 100.1f, 57.6f, 191f, 95.9f, 44.3f, 231f, 87.6f, 30f, 180f, 87.6f, 14f, 180f,
                93.6f, -2.3f, 6f, 74.7f, -9.7f, 81f, 60.6f, -2.8f, 275f, 44.6f, -1.5f, 274f, 8.8f, 25.9f, 2f, 2.9f, 38.5f, 190f, 1.5f, 49.3f, 162f, 1.8f, 62f, 197f, 4.2f, 72.9f, 185f,
                -47.4f, 71f, 180f, -37.9f, 83.4f, 255f, -21.2f, 83.4f, 283f, -54.4f, -48f, 0f, -59.6f, -64f, 180f, -59.6f, -80f, 180f, 18.8f, -45.9f, 266f, 29.6f, -56f, 0f, 29.6f, -72f, 0f,
                29.6f, -88f, 0f }),
            ("Wild_Banana_A", new[] { 56.3f, -91.9f, 40f, 47.9f, -44.6f, 300f, 31.3f, -61.6f, 150f, 32.2f, -38.1f, 110f }),
            ("Wild_Banana_B", new[] { 70.4f, -92.2f, 230f, 50.8f, -55.2f, 50f, 98.7f, -82.1f, 200f, 99.2f, -91.6f, 90f }),
            ("Wild_Driftwood_A", new[] { -102.5f, -60f, 0f, -78.8f, -59.9f, 350f }),
            ("Wild_Driftwood_B", new[] { -109.8f, -71.2f, 50f, -98.4f, -45.7f, 60f }),
            ("Wild_Driftwood_C", new[] { -63.1f, -82.3f, 190f, -100.5f, -81.8f, 110f }),
            ("Wild_Fern_A", new[] { 92.5f, -89.3f, 240f, 34.2f, -63.9f, 330f, 34.4f, -88.9f, 100f, 89.6f, -19.8f, 40f, 49f, -92.1f, 170f, 49.5f, -37.8f, 70f, 76.3f, -81.1f, 280f, 95.5f,
                -82.6f, 260f, 96.5f, -24.6f, 190f, 101f, -91.7f, 270f, 61.1f, -27f, 50f, 50.8f, -88.4f, 240f, 101.4f, -47.7f, 260f, 89.7f, -81.1f, 350f, 52.9f, -81.8f, 40f, 30.3f, -37.7f,
                280f, 59.5f, -79.9f, 120f, 60.8f, -89.7f, 270f, 53.2f, -66.8f, 340f, 33.4f, -92.4f, 200f, 101.2f, -67.1f, 180f, 100f, -22.6f, 60f, 64.8f, -91.3f, 110f, 43.3f, -22.6f, 350f,
                78.6f, -29.3f, 80f, 79.5f, -91.1f, 250f, 92.9f, -37.4f, 240f, 53.9f, -15.8f, 20f, 29.7f, -11.7f, 200f, 59.9f, -10f, 100f, 44.7f, -17.6f, 180f }),
            ("Wild_Fern_B", new[] { 84.8f, -86.1f, 270f, 89.3f, -36.6f, 350f, 90.2f, -25.2f, 130f, 52.4f, -57.5f, 150f, 71.7f, -88.9f, 210f, 101f, -28.4f, 190f, 58.7f, -48f, 200f, 59.3f,
                -68.8f, 320f, 34.1f, -35f, 260f, 61.5f, -73.7f, 200f, 92.8f, -77.5f, 280f, 84.7f, -90f, 110f, 72.6f, -33.9f, 10f, 49.4f, -33.5f, 100f, 73.1f, -92.3f, 130f, 32.8f, -54.6f,
                110f, 70f, -26.2f, 20f, 47.7f, -56f, 50f, 45.8f, -43.1f, 100f, 48.6f, -51.9f, 70f, 74.4f, -24f, 200f, 44f, -89.2f, 250f, 57f, -56.4f, 300f, 101.1f, -82.3f, 270f, 53.6f,
                -77.7f, 210f, 47.6f, -24.5f, 120f, 48.6f, -12.7f, 0f, 43.2f, -12.8f, 190f, 53.4f, -10.8f, 190f, 59.7f, -15.7f, 50f }),
            ("Wild_Fern_C", new[] { 78.2f, -20.2f, 320f, 36.2f, -51.1f, 50f, 58.8f, -21.5f, 30f, 66.1f, -77.3f, 60f, 65.9f, -25.5f, 300f, 100.2f, -78.2f, 340f, 53.3f, -54f, 160f, 30.7f,
                -89.8f, 270f, 30.9f, -80.7f, 270f, 88.9f, -91.2f, 80f, 32.8f, -23.5f, 10f, 41.3f, -44.7f, 10f, 29.8f, -58.7f, 60f, 99.7f, -35.9f, 170f, 65.7f, -83.9f, 80f, 67.7f, -34.8f,
                280f, 98.9f, -43.4f, 330f, 54.4f, -86.3f, 170f, 55.3f, -36.1f, 300f, 46.7f, -46.8f, 260f, 31f, -71.1f, 80f, 66.3f, -20.9f, 130f, 94.6f, -32.7f, 260f, 57.1f, -41.4f, 20f,
                52.2f, -22.8f, 0f, 35.5f, -42.2f, 20f, 30.5f, -43.9f, 250f }),
            ("Wild_Flower_A", new[] { 30.7f, -66.9f, 260f, 64.5f, -20.6f, 130f, 29.6f, -80.3f, 280f, 101.1f, -71.6f, 210f, 59.7f, -74.6f, 340f, 102.8f, -25.4f, 190f }),
            ("Wild_Flower_B", new[] { 57.5f, -23.2f, 70f, 83.2f, -84.6f, 60f, 87.2f, -28.5f, 260f, 45.1f, -19.5f, 20f, 65.8f, -79.1f, 170f }),
            ("Wild_Flower_C", new[] { 74.5f, -83.4f, 260f, 59f, -81.9f, 70f, 98.2f, -28.6f, 350f, 57.7f, -46.3f, 240f }),
            ("Wild_Flower_D", new[] { 57.2f, -68.1f, 90f, 30.3f, -33f, 30f, 84.9f, -34.5f, 50f, 53.5f, -86.7f, 290f, 31f, -59.5f, 240f }),
            ("Wild_Lianas_A", new[] { 71.6f, -20.9f, 110f, 46.5f, -20.6f, 140f, 36.6f, -19.8f, 150f }),
            ("Wild_Lianas_B", new[] { 62.6f, -76.1f, 20f, 95.7f, -38f, 310f, 59.1f, -38.6f, 20f, 30.2f, -85.2f, 110f }),
            ("Wild_Mushrooms_A", new[] { 34.6f, -50.9f, 0f, 62.3f, -92.3f, 90f, 72.2f, -25.1f, 80f, 100.4f, -46.2f, 310f, 50.1f, -24.6f, 110f, 108.8f, -23.4f, 270f }),
            ("Wild_Mushrooms_B", new[] { 95.2f, -34.6f, 150f, 77.7f, -34.1f, 140f, 83.8f, -20.8f, 300f, 40.1f, -41.2f, 230f, 51.5f, -52.2f, 60f }),
            ("Wild_Palm_A", new[] { 77.3f, -27.6f, 30f, 33f, -32.8f, 0f, 98.3f, -78.1f, 110f, 48.7f, -26.3f, 110f }),
            ("Wild_Palm_B", new[] { 52.8f, -37.3f, 350f, 61.2f, -38.8f, 140f, 33.9f, -56.8f, 340f, 34.7f, -91.8f, 250f }),
            ("Wild_Palm_C", new[] { 110.5f, -19.5f, 140f, 95.1f, -91.1f, 190f, 100.4f, -84.3f, 350f, 31.1f, -23.6f, 130f, 43.2f, -47.5f, 250f, 62.5f, -27.2f, 130f }),
            ("Wild_Rocks_A", new[] { -112.5f, -91.1f, 170f, -62.5f, -72.4f, 310f, -73f, -76.9f, 220f }),
            ("Wild_Rocks_B", new[] { -110.3f, -80.8f, 250f, -112.2f, -60.3f, 130f }),
            ("Wild_Rocks_C", new[] { -111.8f, -46.2f, 0f, -83.5f, -78.2f, 10f }),
            ("Wild_Roots_A", new[] { 43.3f, -59.5f, 120f, 49.5f, -34.2f, 220f, 66.8f, -38.2f, 200f, 31f, -92f, 210f, 89f, -79.9f, 330f }),
            ("Wild_Roots_B", new[] { 95.5f, -79f, 120f, 55.2f, -40.1f, 180f, 58.4f, -34.5f, 220f, 84.7f, -92.2f, 150f, 47.1f, -89.9f, 190f }),
            ("Wild_Roots_C", new[] { 40.3f, -24.3f, 340f, 54.8f, -58.3f, 50f, 74.2f, -90.2f, 80f, 37.9f, -92.4f, 310f, 34f, -43.2f, 260f }),
            ("Wild_Tree_A", new[] { 77.6f, -91f, 200f, 53.1f, -91.6f, 30f, 46f, -53.5f, 140f, 30.8f, -41f, 40f, 53.8f, -19.6f, 260f }),
            ("Wild_Tree_B", new[] { 58.4f, -74.9f, 100f, 66.2f, -82.2f, 100f, 59.2f, -27.8f, 130f, 98.1f, -35.8f, 110f }),
            ("Wild_Tree_C", new[] { 42f, -20.4f, 180f, 68.8f, -21f, 280f, 43.6f, -91.3f, 50f, 30.3f, -19.8f, 110f, 85.9f, -88.3f, 260f }),
            ("Wild_Tree_D", new[] { 94.5f, -86.1f, 280f, 81.1f, -19.5f, 290f, 44f, -45.1f, 270f, 62.7f, -90.6f, 290f, 98.1f, -23.5f, 160f }),
            ("Wild_Undergrowth_A", new[] { 38.1f, -22.8f, 340f, 45f, -24.8f, 240f, 50.9f, -40.3f, 120f, 100.9f, -25.8f, 240f, 99.9f, -88f, 210f, 99.5f, -73.3f, 110f, 55.4f, -51.6f, 80f,
                60.7f, -42.3f, 270f }),
            ("Wild_Undergrowth_B", new[] { 37.8f, -89.8f, 260f, 31.8f, -51.6f, 310f, 76.9f, -31.6f, 20f, 55.3f, -23.6f, 280f, 68.6f, -23.9f, 70f, 100.1f, -39.5f, 50f, 49.6f, -22.4f, 330f,
                45.1f, -56.9f, 340f, 111.3f, -22.2f, 250f }),
            ("Wild_Undergrowth_C", new[] { 68.2f, -80.2f, 130f, 37.2f, -55.8f, 200f, 70.4f, -35f, 0f, 37.3f, -62.7f, 110f, 59.5f, -77.4f, 160f, 86.7f, -32.3f, 20f, 31.3f, -34.7f, 340f,
                81.8f, -88.8f, 20f }),
            ("Wild_Undergrowth_D", new[] { 52.7f, -34.4f, 220f, 89.5f, -87.5f, 150f, 87.2f, -81.6f, 350f, 63.3f, -80.7f, 30f, 92.4f, -80.3f, 100f, 97f, -32.2f, 240f, 74.9f, -19.6f, 170f,
                91.3f, -33.8f, 180f, 107.4f, -19.2f, 300f }),
        };

        public static IEnumerable<Prop> Grown()
        {
            foreach (var (piece, at) in grown)
                for (int i = 0; i < at.Length; i += 3)
                    yield return new Prop(piece, at[i], at[i + 1], at[i + 2]);
            // every fourth bollard belongs to a gull
            float[] bollards = System.Array.Find(grown, g => g.piece == "Quay_Bollard").at;
            for (int i = 0; bollards != null && i < bollards.Length; i += 12)
                yield return new Prop(Sitting("Wild_Gull"), bollards[i], bollards[i + 1], i * 25f % 360f, 0, null, HarborKit.Info("Quay_Bollard").Size.y);
        }

        // the bird with its wings folded; the flying one until HarborKit knows it
        static string Sitting(string bird) => HarborKit.Has(bird + "_Sit") ? bird + "_Sit" : bird;
    }
}
