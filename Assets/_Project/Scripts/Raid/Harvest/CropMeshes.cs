using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Plain clumps made in code, for as long as the models are missing: thin blades with a head on top.
    public static class CropMeshes
    {
        public static float Height(Crop kind) => kind == Crop.Corn ? 2.6f : kind == Crop.Sunflower ? 1.8f : 1.5f;

        public static Mesh Clump(Crop kind)
        {
            switch (kind)
            {
                case Crop.Corn: return Build("Corn", 6, 2.6f, 0.16f, 0.2f, new Color(0.28f, 0.36f, 0.15f), new Color(0.5f, 0.56f, 0.22f), new Color(0.85f, 0.66f, 0.26f));
                case Crop.Sunflower: return Build("Sunflower", 5, 1.8f, 0.1f, 0.42f, new Color(0.26f, 0.36f, 0.14f), new Color(0.4f, 0.5f, 0.18f), new Color(0.93f, 0.69f, 0.12f));
                default: return Build("Wheat", 14, 1.5f, 0.07f, 0.13f, new Color(0.66f, 0.455f, 0.14f), new Color(0.8f, 0.6f, 0.21f), new Color(0.85f, 0.66f, 0.23f));
            }
        }

        public static Mesh Stubble() =>
            Build("Stubble", 8, 0.18f, 0.06f, 0f, new Color(0.5f, 0.36f, 0.14f), new Color(0.76f, 0.6f, 0.28f), Color.black);

        // blade: one triangle; head: two
        static Mesh Build(string name, int blades, float height, float width, float head, Color foot, Color tip, Color top)
        {
            var random = new System.Random(blades * 31 + 7);
            var points = new List<Vector3>();
            var colors = new List<Color>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            foot.a = 0f;
            tip.a = top.a = 1f;

            void Corner(Vector3 at, Color color, Vector3 normal)
            {
                triangles.Add(points.Count);
                points.Add(at);
                colors.Add(color);
                normals.Add(normal);
            }

            for (int i = 0; i < blades; i++)
            {
                float turn = i * 2.4f, out1 = 0.46f * Mathf.Sqrt((i + 0.5f) / blades);
                var at = new Vector3(Mathf.Cos(turn) * out1, 0f, Mathf.Sin(turn) * out1);
                float yaw = (float)random.NextDouble() * Mathf.PI;
                var side = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
                var face = new Vector3(-side.z, 0f, side.x);
                float h = height * (0.85f + 0.15f * (float)random.NextDouble());
                Vector3 end = at + Vector3.up * h + at * 0.2f;
                Corner(at - side * width, foot, face);
                Corner(end, tip, face);
                Corner(at + side * width, foot, face);
                if (head <= 0f)
                    continue;
                Vector3 low = end - Vector3.up * head * 1.3f, middle = end - Vector3.up * head * 0.5f;
                Corner(low, top, face);
                Corner(middle - side * head * 0.5f, top, face);
                Corner(middle + side * head * 0.5f, top, face);
                Corner(middle - side * head * 0.5f, top, face);
                Corner(end, top, face);
                Corner(middle + side * head * 0.5f, top, face);
            }

            var mesh = new Mesh { name = name + " (built in)" };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
