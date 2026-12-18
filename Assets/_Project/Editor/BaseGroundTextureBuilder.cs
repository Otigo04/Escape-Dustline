using System.IO;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Bakes the packed-earth tile of the base plot into two PNGs (with and without grid lines).
    // One tile covers 8 x 8 cells (1 cell = 1 m): soft patches, pebbles, grid lines on the cell borders.
    // Run after changing the look: Dustline > Build Base Ground Textures.
    public static class BaseGroundTextureBuilder
    {
        const int TileCells = 8;
        const int CellPixels = 32;
        const string Folder = "Assets/_Project/Resources/Textures";

        [MenuItem("Dustline/Build Base Ground Textures")]
        public static void Build()
        {
            Directory.CreateDirectory(Folder);
            Write(withLines: true, Folder + "/BaseGround_Grid.png");
            Write(withLines: false, Folder + "/BaseGround_Flat.png");
            AssetDatabase.Refresh();
            foreach (string path in new[] { Folder + "/BaseGround_Grid.png", Folder + "/BaseGround_Flat.png" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.anisoLevel = 4;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }

            Debug.Log("Base ground textures built.");
        }

        static void Write(bool withLines, string path)
        {
            const int size = TileCells * CellPixels;
            var fill = new Color(0.62f, 0.48f, 0.33f);
            var border = new Color(0.50f, 0.38f, 0.26f);
            var random = new System.Random(11);
            float[,] coarse = TileNoise(random, 4);
            float[,] fine = TileNoise(random, 16);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float shade = 1f + (Sample(coarse, u, v) - 0.5f) * 0.22f + (Sample(fine, u, v) - 0.5f) * 0.08f;
                    bool onLine = withLines && (x % CellPixels < 2 || y % CellPixels < 2);
                    pixels[y * size + x] = (onLine ? border : fill) * shade;
                }
            }

            // pebbles: small darker or lighter dots, never on the grid lines
            for (int i = 0; i < 70; i++)
            {
                int px = random.Next(size), py = random.Next(size);
                float tone = random.NextDouble() < 0.5 ? 0.78f : 1.18f;
                for (int dy = 0; dy < 3; dy++)
                    for (int dx = 0; dx < 3 - (dy == 1 ? 0 : 1); dx++)
                    {
                        int x = (px + dx) % size, y = (py + dy) % size;
                        if (withLines && (x % CellPixels < 2 || y % CellPixels < 2))
                            continue;
                        Color c = pixels[y * size + x];
                        pixels[y * size + x] = new Color(c.r * tone, c.g * tone, c.b * tone, 1f);
                    }
            }

            for (int i = 0; i < pixels.Length; i++)
                pixels[i].a = 1f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        // Value noise on a wrapping lattice, so the tile has no seam.
        static float[,] TileNoise(System.Random random, int lattice)
        {
            var values = new float[lattice, lattice];
            for (int y = 0; y < lattice; y++)
                for (int x = 0; x < lattice; x++)
                    values[x, y] = (float)random.NextDouble();
            return values;
        }

        static float Sample(float[,] values, float u, float v)
        {
            int n = values.GetLength(0);
            float fx = u * n, fy = v * n;
            int x0 = Mathf.FloorToInt(fx) % n, y0 = Mathf.FloorToInt(fy) % n;
            int x1 = (x0 + 1) % n, y1 = (y0 + 1) % n;
            float tx = Mathf.SmoothStep(0f, 1f, fx - Mathf.Floor(fx)), ty = Mathf.SmoothStep(0f, 1f, fy - Mathf.Floor(fy));
            return Mathf.Lerp(Mathf.Lerp(values[x0, y0], values[x1, y0], tx), Mathf.Lerp(values[x0, y1], values[x1, y1], tx), ty);
        }
    }
}
