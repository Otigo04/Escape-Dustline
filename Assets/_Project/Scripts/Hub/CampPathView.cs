using System.Collections.Generic;
using Dustline.BaseBuilding;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Hub
{
    // The trodden paths on the camp ground: rebuilt whenever something is placed, moved, turned or stored
    // (CampPaths finds the ways, CampPathShape makes the ground shape). One mesh per 16 m chunk, flat on the ground,
    // painted trodden earth on a wider, darker rim, no shadows cast.
    public class CampPathView
    {
        readonly Transform parent;
        readonly Material material;
        readonly Material rimMaterial;
        readonly Dictionary<Vector2Int, MeshFilter> chunks = new Dictionary<Vector2Int, MeshFilter>();
        readonly Dictionary<Vector2Int, MeshFilter> rims = new Dictionary<Vector2Int, MeshFilter>();
        readonly CampPathShape.Settings shape = new CampPathShape.Settings();
        // the rim lies between the ground and the path
        readonly CampPathShape.Settings rimShape = new CampPathShape.Settings { Height = 0.011f };
        const float RimWidth = 0.27f;

        public CampPathShape.Field Field { get; private set; }
        public CampPathShape.Input Plan { get; private set; }

        // How long the last rebuild took (milliseconds), for the log and measuring on the phone.
        public double LastMilliseconds { get; private set; }

        public int RendererCount
        {
            get
            {
                int count = 0;
                foreach (Dictionary<Vector2Int, MeshFilter> layer in new[] { chunks, rims })
                    foreach (MeshFilter f in layer.Values)
                        if (f != null && f.GetComponent<MeshRenderer>().enabled)
                            count++;
                return count;
            }
        }

        public CampPathView(Transform parent, Material material, Material rimMaterial = null)
        {
            this.parent = parent;
            this.material = material;
            this.rimMaterial = rimMaterial;
        }

        // What stands on the plot, as CampPaths sees it: the player's objects and the fixed structures.
        public static List<CampPaths.Thing> Things(BaseLayout layout)
        {
            var things = new List<CampPaths.Thing>();
            foreach (HubLayout.Structure s in HubLayout.Structures)
                things.Add(new CampPaths.Thing { Id = string.Empty, Rect = HubLayout.FootprintOf(s), Rotation = 0, HasDoor = true });

            foreach (PlacedObject placed in layout.Objects)
            {
                bool door = HubPlaceInfo.ForBuilding(placed.definitionId) != HubPlace.None || placed.definitionId == "tent";
                things.Add(new CampPaths.Thing { Id = placed.definitionId, Rect = layout.GetBounds(placed), Rotation = placed.rotation, HasDoor = door });
            }

            return things;
        }

        // around: cells the paths have to go around although nothing is built there (the camp's own things).
        // hubs: the points of the quarters, joined by the main ways.
        public void Apply(BaseLayout layout, IReadOnlyList<RectInt> around = null, IReadOnlyList<Vector2> hubs = null)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            Plan = CampPaths.Plan(layout.Width, layout.Depth, Things(layout), null, around, hubs);
            Field = CampPathShape.BuildField(Plan, shape);
            Show(chunks, "Paths", material, CampPathShape.Triangulate(Field, shape));
            if (rimMaterial != null)
                Show(rims, "Path Rims", rimMaterial, CampPathShape.Triangulate(CampPathShape.Widen(Field, RimWidth), rimShape));

            LastMilliseconds = watch.Elapsed.TotalMilliseconds;
        }

        void Show(Dictionary<Vector2Int, MeshFilter> chunks, string layerName, Material material, Dictionary<Vector2Int, CampPathShape.ChunkMesh> meshes)
        {
            foreach (KeyValuePair<Vector2Int, MeshFilter> pair in chunks)
                if (!meshes.ContainsKey(pair.Key))
                    pair.Value.GetComponent<MeshRenderer>().enabled = false;

            foreach (KeyValuePair<Vector2Int, CampPathShape.ChunkMesh> pair in meshes)
            {
                if (!chunks.TryGetValue(pair.Key, out MeshFilter filter))
                {
                    var go = new GameObject($"{layerName} {pair.Key.x},{pair.Key.y}");
                    go.transform.SetParent(parent, false);
                    filter = go.AddComponent<MeshFilter>();
                    var renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = material;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                    renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    chunks[pair.Key] = filter;
                }

                CampPathShape.ChunkMesh data = pair.Value;
                Mesh mesh = filter.sharedMesh;
                if (mesh == null)
                {
                    mesh = new Mesh { name = filter.name };
                    mesh.MarkDynamic();
                    filter.sharedMesh = mesh;
                }

                mesh.Clear();
                mesh.indexFormat = data.Vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetVertices(data.Vertices);
                mesh.SetUVs(0, data.Uvs);
                var up = new List<Vector3>(data.Vertices.Count);
                for (int i = 0; i < data.Vertices.Count; i++)
                    up.Add(Vector3.up);
                mesh.SetNormals(up);
                mesh.SetTriangles(data.Triangles, 0, true);
                filter.GetComponent<MeshRenderer>().enabled = data.Triangles.Count > 0;
            }
        }

        public void Destroy()
        {
            foreach (Dictionary<Vector2Int, MeshFilter> layer in new[] { chunks, rims })
            {
                foreach (MeshFilter filter in layer.Values)
                {
                    if (filter == null)
                        continue;
                    Dispose(filter.sharedMesh);
                    Dispose(filter.gameObject);
                }
                layer.Clear();
            }
        }

        static void Dispose(Object target)
        {
            if (target == null)
                return;
            if (Application.isPlaying)
                Object.Destroy(target);
            else
                Object.DestroyImmediate(target);
        }
    }
}
