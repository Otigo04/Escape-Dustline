using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Hub
{
    // The tufts of grass and pebbles on the camp ground. They are only data: per map chunk and kind one mesh is combined
    // from the items that are not covered by a building (a few draw calls instead of one per tuft).
    public class CampClutter
    {
        public struct Item
        {
            public Vector3 Position;
            public float Yaw;
            public Vector3 Scale;
            public bool Stone;
            public Vector2Int Cell;
        }

        class Chunk
        {
            public readonly List<int> Items = new List<int>();
            public MeshFilter[] Filters = new MeshFilter[2];
            public MeshRenderer[] Renderers = new MeshRenderer[2];
            public int Visible = -1;
        }

        readonly List<Item> items;
        readonly Dictionary<Vector2Int, Chunk> chunks = new Dictionary<Vector2Int, Chunk>();
        readonly bool[] covered;
        readonly Transform parent;
        readonly Mesh[] meshes;
        readonly Material[] materials;

        public int Count => items.Count;

        public int VisibleCount { get; private set; }

        public int RendererCount
        {
            get
            {
                int count = 0;
                foreach (Chunk chunk in chunks.Values)
                    foreach (MeshRenderer renderer in chunk.Renderers)
                        if (renderer != null && renderer.enabled)
                            count++;
                return count;
            }
        }

        // x, z, yaw, size from one random sequence, every fourth item is a stone. Two of three tufts are drawn toward the edge
        // of the camp, where the painted ground turns into meadow; the trodden middle stays mostly bare.
        public static List<Item> Scatter(int count, float width, float depth, System.Random random)
        {
            var list = new List<Item>(count);
            for (int i = 0; i < count; i++)
            {
                float x = (float)random.NextDouble() * width;
                float z = (float)random.NextDouble() * depth;
                bool stone = i % 4 == 0;
                float pull = (float)random.NextDouble();
                if (!stone && i % 3 != 0)
                {
                    // shortest way to an edge, most of it
                    bool alongX = Mathf.Min(x, width - x) < Mathf.Min(z, depth - z);
                    if (alongX)
                        x = Mathf.Lerp(x, x < width * 0.5f ? 0f : width - 0.01f, pull);
                    else
                        z = Mathf.Lerp(z, z < depth * 0.5f ? 0f : depth - 0.01f, pull);
                }

                float yaw = (float)random.NextDouble() * 360f;
                float s = 0.6f + (float)random.NextDouble() * 0.8f;
                list.Add(new Item
                {
                    Position = new Vector3(x, stone ? 0.02f : 0f, z),
                    Yaw = yaw,
                    Scale = stone ? new Vector3(0.3f, 0.14f, 0.24f) * s : Vector3.one * s,
                    Stone = stone,
                    Cell = new Vector2Int((int)x, (int)z)
                });
            }

            return list;
        }

        public CampClutter(Transform parent, List<Item> items, Mesh tuft, Mesh pebble, Material grass, Material stone, float chunkSize = 16f)
        {
            this.parent = parent;
            this.items = items;
            meshes = new[] { tuft, pebble };
            materials = new[] { grass, stone };
            covered = new bool[items.Count];

            for (int i = 0; i < items.Count; i++)
            {
                var key = new Vector2Int(Mathf.FloorToInt(items[i].Position.x / chunkSize), Mathf.FloorToInt(items[i].Position.z / chunkSize));
                if (!chunks.TryGetValue(key, out Chunk chunk))
                    chunks[key] = chunk = new Chunk();
                chunk.Items.Add(i);
            }
        }

        // Hides whatever lies under the given footprints, and the grass (not the pebbles) where trodden says the ground is
        // a path. Rebuilds only the chunks whose items changed.
        public void Apply(IReadOnlyList<RectInt> occupied, System.Func<Vector3, bool> trodden = null)
        {
            VisibleCount = 0;
            foreach (KeyValuePair<Vector2Int, Chunk> pair in chunks)
            {
                Chunk chunk = pair.Value;
                bool changed = chunk.Visible < 0;
                int visible = 0;
                foreach (int index in chunk.Items)
                {
                    bool isCovered = false;
                    foreach (RectInt rect in occupied)
                        isCovered |= rect.Contains(items[index].Cell);
                    if (!isCovered && trodden != null && !items[index].Stone)
                        isCovered = trodden(items[index].Position);

                    if (isCovered != covered[index])
                        changed = true;
                    covered[index] = isCovered;
                    if (!isCovered)
                        visible++;
                }

                VisibleCount += visible;
                if (changed || visible != chunk.Visible)
                    Rebuild(pair.Key, chunk, visible);
            }
        }

        public bool IsCovered(int index) => covered[index];

        public void Destroy()
        {
            foreach (Chunk chunk in chunks.Values)
                for (int kind = 0; kind < 2; kind++)
                    if (chunk.Filters[kind] != null)
                    {
                        Dispose(chunk.Filters[kind].sharedMesh);
                        Dispose(chunk.Filters[kind].gameObject);
                    }
        }

        void Rebuild(Vector2Int key, Chunk chunk, int visible)
        {
            chunk.Visible = visible;
            for (int kind = 0; kind < 2; kind++)
            {
                var combine = new List<CombineInstance>();
                foreach (int index in chunk.Items)
                {
                    Item item = items[index];
                    if (covered[index] || item.Stone != (kind == 1))
                        continue;

                    Matrix4x4 world = Matrix4x4.TRS(item.Position, Quaternion.Euler(0f, item.Yaw, 0f), item.Scale);
                    combine.Add(new CombineInstance { mesh = meshes[kind], transform = parent.worldToLocalMatrix * world });
                }

                if (chunk.Filters[kind] == null)
                {
                    if (combine.Count == 0)
                        continue;

                    var go = new GameObject(kind == 1 ? $"Pebbles {key.x},{key.y}" : $"Tufts {key.x},{key.y}");
                    go.transform.SetParent(parent, false);
                    chunk.Filters[kind] = go.AddComponent<MeshFilter>();
                    chunk.Renderers[kind] = go.AddComponent<MeshRenderer>();
                    chunk.Renderers[kind].sharedMaterial = materials[kind];
                    chunk.Renderers[kind].shadowCastingMode = ShadowCastingMode.Off;
                }

                Mesh old = chunk.Filters[kind].sharedMesh;
                chunk.Renderers[kind].enabled = combine.Count > 0;
                if (combine.Count == 0)
                    continue;

                var mesh = new Mesh { name = chunk.Filters[kind].name };
                mesh.CombineMeshes(combine.ToArray(), true, true, false);
                mesh.UploadMeshData(true);
                chunk.Filters[kind].sharedMesh = mesh;
                Dispose(old);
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
