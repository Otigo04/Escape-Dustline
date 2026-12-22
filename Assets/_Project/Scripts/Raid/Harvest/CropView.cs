using System.Collections.Generic;
using Dustline.Profile;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Raid
{
    // Draws the crop: plants stand on a jittered grid, sorted into squares of 4 m. Each frame the squares in view go into
    // one list per plant and out with GPU instancing, so the whole field is a handful of draw calls. The state of a
    // plant's cell decides between crop and stubble; height, embers and ash come from the grid's mask texture.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class CropView
    {
        public const float Chunk = 4f;
        // on the whole screen, whatever its shape
        public const int MaxTriangles = 60000;
        const int Batch = 500;
        const int Stubble = 3, Kinds = 4;
        const int MostPerKind = 4000;
        const float UploadEvery = 0.1f;
        const int MostBodies = 8;

        static readonly int MaskId = Shader.PropertyToID("_HarvestMask"), AreaId = Shader.PropertyToID("_HarvestMaskArea");
        static readonly int WindId = Shader.PropertyToID("_HarvestWind"), PhaseId = Shader.PropertyToID("_HarvestPhase");
        static readonly int HeroId = Shader.PropertyToID("_HarvestHero"), CameraId = Shader.PropertyToID("_HarvestToCamera");
        static readonly int BodiesId = Shader.PropertyToID("_HarvestBodies"), CountsId = Shader.PropertyToID("_HarvestCounts");
        static readonly int SkyId = Shader.PropertyToID("_HarvestSky"), EquatorId = Shader.PropertyToID("_HarvestEquator");
        static readonly int FillId = Shader.PropertyToID("_HarvestFill"), TorchId = Shader.PropertyToID("_HarvestTorch");
        static readonly int TorchDirId = Shader.PropertyToID("_HarvestTorchDir");
        // NightFill's color
        static readonly Color Moon = new Color(0.62f, 0.7f, 1f);

        struct Square
        {
            public Bounds Box;
            public int Start, Count;
            public int Triangles;
        }

        struct Plant
        {
            public int Square, Cell, Kind, Order;
            public Matrix4x4 Place;
        }

        readonly CropGrid grid;
        readonly Square[] squares;
        readonly Matrix4x4[] places;
        readonly int[] cells;
        readonly byte[] kinds;
        readonly int[] inView;
        readonly Matrix4x4[][] lists = new Matrix4x4[Kinds][];
        readonly int[] counts = new int[Kinds];
        readonly Mesh[] meshes = new Mesh[Kinds];
        readonly int[] triangles = new int[Kinds];
        readonly List<Mesh> made = new List<Mesh>();
        readonly Material material;
        readonly bool ownMaterial;
        readonly Texture2D mask;
        readonly Plane[] planes = new Plane[6];
        readonly Vector4[] bodies = new Vector4[MostBodies];
        int bodyCount;
        float nextUpload;
        float phase;
        RenderParams render;

        // For the performance check: what the last frame drew.
        public int DrawnPlants { get; private set; }
        public int DrawnTriangles { get; private set; }

        // Player: ducking of the crop before him and dimming around him, both 0..1.
        public Vector3 Hero { get; set; }
        public float Duck { get; set; }
        public float Dim { get; set; }

        // Meters between two plants.
        public static float Spacing(Crop kind) => kind == Crop.Corn ? 1.2f : kind == Crop.Sunflower ? 0.95f : 0.85f;

        public CropView(CropGrid crop, HarvestLayout.Field[] fields, HarvestContent content, int seed)
        {
            grid = crop;
            for (int k = 0; k < Kinds; k++)
            {
                Mesh mesh = content == null ? null : k == Stubble ? content.stubble : content.MeshOf((Crop)k);
                if (mesh == null)
                {
                    mesh = k == Stubble ? CropMeshes.Stubble() : CropMeshes.Clump((Crop)k);
                    made.Add(mesh);
                }
                meshes[k] = mesh;
                triangles[k] = (int)mesh.GetIndexCount(0) / 3;
            }

            material = content != null ? content.crop : null;
            if (material == null || material.shader == null || !material.shader.isSupported)
            {
                Shader shader = Shader.Find("Dustline/HarvestCrop");
                if (shader == null || !shader.isSupported)
                    shader = Shader.Find("Universal Render Pipeline/Lit");
                material = null;
                if (shader != null)
                {
                    material = new Material(shader) { name = "Harvest Crop (runtime)", enableInstancing = true };
                    ownMaterial = true;
                }
            }

            mask = new Texture2D(grid.Size, grid.Size, TextureFormat.RGBA32, false, true)
            {
                name = "Harvest Mask", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            Upload();

            List<Plant> plants = Sow(fields, seed);
            places = new Matrix4x4[plants.Count];
            cells = new int[plants.Count];
            kinds = new byte[plants.Count];
            var found = new List<Square>();
            for (int i = 0; i < plants.Count; i++)
            {
                Plant plant = plants[i];
                places[i] = plant.Place;
                cells[i] = plant.Cell;
                kinds[i] = (byte)plant.Kind;
                Vector3 at = plant.Place.GetColumn(3);
                float height = CropMeshes.Height((Crop)plant.Kind) * 1.15f;
                // a plant that lies flat in the storm reaches out a little further than it stands
                var box = new Bounds(at + Vector3.up * height * 0.5f, new Vector3(1.8f, height, 1.8f));
                if (i == 0 || plants[i - 1].Square != plant.Square)
                    found.Add(new Square { Box = box, Start = i });
                Square square = found[found.Count - 1];
                square.Box.Encapsulate(box);
                square.Count++;
                square.Triangles += triangles[plant.Kind];
                found[found.Count - 1] = square;
            }
            squares = found.ToArray();
            inView = new int[squares.Length];
            for (int k = 0; k < Kinds; k++)
                lists[k] = new Matrix4x4[MostPerKind];

            if (material != null)
                render = new RenderParams(material)
                {
                    receiveShadows = true, shadowCastingMode = ShadowCastingMode.Off, lightProbeUsage = LightProbeUsage.Off,
                    renderingLayerMask = 1u | NightFill.FillLayer
                };
        }

        public int PlantCount => places.Length;

        List<Plant> Sow(HarvestLayout.Field[] fields, int seed)
        {
            var random = new System.Random(seed);
            var plants = new List<Plant>(12000);
            float Any() => (float)random.NextDouble();
            int across = Mathf.CeilToInt(grid.Size * CropGrid.Cell / Chunk);
            float half = grid.Size * CropGrid.Cell * 0.5f;
            foreach (HarvestLayout.Field field in fields)
            {
                float step = Spacing(field.Crop);
                for (float z = field.Area.yMin + step * 0.5f; z < field.Area.yMax; z += step)
                    for (float x = field.Area.xMin + step * 0.5f; x < field.Area.xMax; x += step)
                    {
                        float px = x + (Any() - 0.5f) * step * 0.6f, pz = z + (Any() - 0.5f) * step * 0.6f;
                        float yaw = Any() * 360f, size = 0.9f + Any() * 0.22f;
                        int order = random.Next();
                        int cell = grid.IndexAt(px, pz);
                        if (cell < 0 || grid[cell] != CropState.Tall || grid.KindOf(cell) != field.Crop)
                            continue;
                        plants.Add(new Plant
                        {
                            Square = (int)((pz + half) / Chunk) * across + (int)((px + half) / Chunk), Cell = cell, Kind = (int)field.Crop, Order = order,
                            Place = Matrix4x4.TRS(new Vector3(px, 0f, pz), Quaternion.Euler(0f, yaw, 0f), Vector3.one * size)
                        });
                    }
            }
            // mixed inside a square, so leaving some out thins it evenly
            plants.Sort((a, b) => a.Square != b.Square ? a.Square.CompareTo(b.Square) : a.Order.CompareTo(b.Order));
            return plants;
        }

        public void ClearBodies() => bodyCount = 0;

        public void AddBody(Vector3 at, float radius, float push)
        {
            if (bodyCount < MostBodies)
                bodies[bodyCount++] = new Vector4(at.x, at.z, radius, push);
        }

        void Upload()
        {
            grid.Dirty = false;
            nextUpload = Time.time + UploadEvery;
            mask.SetPixelData(grid.Mask, 0);
            mask.Apply(false);
        }

        // Once per frame, after the camera moved.
        public void Draw(Camera camera)
        {
            if (material == null || camera == null)
                return;
            if (grid.Dirty && Time.time >= nextUpload)
                Upload();
            SetGlobals(camera);

            // what is in view, and how much of it fits
            GeometryUtility.CalculateFrustumPlanes(camera, planes);
            int seen = 0, wanted = 0;
            Bounds all = default;
            for (int i = 0; i < squares.Length; i++)
            {
                if (!GeometryUtility.TestPlanesAABB(planes, squares[i].Box))
                    continue;
                if (seen == 0)
                    all = squares[i].Box;
                else
                    all.Encapsulate(squares[i].Box);
                inView[seen++] = i;
                wanted += squares[i].Triangles;
            }
            for (int k = 0; k < Kinds; k++)
                counts[k] = 0;
            DrawnPlants = DrawnTriangles = 0;
            if (seen == 0)
                return;

            // sixteenths of the plants
            bool low = GraphicsApplier.Level == GraphicsLevel.Low;
            int share = low ? 8 : 16;
            int most = low ? MaxTriangles / 2 : MaxTriangles;
            if (wanted / 16f * share > most)
                share = Mathf.Max(1, Mathf.FloorToInt(16f * most / wanted));
            for (int n = 0; n < seen; n++)
            {
                Square square = squares[inView[n]];
                for (int i = 0; i < square.Count; i++)
                {
                    if ((i & 15) * 5 % 16 >= share)
                        continue;
                    int plant = square.Start + i;
                    CropState state = grid[cells[plant]];
                    int kind = state == CropState.Tall || state == CropState.Burning ? kinds[plant] : Stubble;
                    if (counts[kind] < MostPerKind)
                        lists[kind][counts[kind]++] = places[plant];
                }
            }

            render.worldBounds = all;
            for (int k = 0; k < Kinds; k++)
            {
                DrawnPlants += counts[k];
                DrawnTriangles += counts[k] * triangles[k];
                if (SystemInfo.supportsInstancing)
                    for (int start = 0; start < counts[k]; start += Batch)
                        Graphics.RenderMeshInstanced(render, meshes[k], 0, lists[k], Mathf.Min(Batch, counts[k] - start), start);
                else
                    // very old devices: every fourth plant on its own
                    for (int i = 0; i < counts[k]; i += 4)
                        Graphics.RenderMesh(render, meshes[k], 0, lists[k][i]);
            }
        }

        void SetGlobals(Camera camera)
        {
            float half = grid.Size * CropGrid.Cell * 0.5f;
            float strength = Wheat.WindStrength;
            // 200 pi: a whole number of turns for the wave (1) and the tremble (1.9)
            phase = Mathf.Repeat(phase + Time.deltaTime * Mathf.LerpUnclamped(1.1f, 4.4f, strength), Mathf.PI * 200f);
            Shader.SetGlobalTexture(MaskId, mask);
            Shader.SetGlobalVector(AreaId, new Vector4(0.5f / half, half, 0f, 0f));
            Vector2 wind = Wheat.WindDirection;
            Shader.SetGlobalVector(WindId, new Vector4(wind.x, wind.y, strength, Mathf.Lerp(0.3f, 0.5f, strength)));
            Shader.SetGlobalVector(PhaseId, new Vector4(phase, Mathf.Repeat(Time.time * 11f, Mathf.PI * 2f), 0f, 0f));

            Vector3 back = -camera.transform.forward;
            back.y = 0f;
            back = back.sqrMagnitude > 0.0001f ? back.normalized : Vector3.zero;
            Shader.SetGlobalVector(HeroId, new Vector4(Hero.x, Hero.z, Duck, Dim));
            Shader.SetGlobalVector(CameraId, new Vector4(back.x, back.z, 0.45f, 0f));
            Shader.SetGlobalVectorArray(BodiesId, bodies);
            Shader.SetGlobalVector(CountsId, new Vector4(bodyCount, 0f, 0f, 0f));

            Shader.SetGlobalVector(SkyId, RenderSettings.ambientSkyColor.linear);
            Shader.SetGlobalVector(EquatorId, RenderSettings.ambientEquatorColor.linear);
            Shader.SetGlobalVector(FillId, Moon.linear * NightFill.IntensityAt(DayNightCycle.CurrentDarkness));
            PlayerFlashlight torch = PlayerFlashlight.Instance;
            bool on = torch != null && torch.On;
            Transform holder = on ? torch.transform : null;
            Vector3 at = on ? holder.TransformPoint(0f, 1.4f, 0.3f) : Vector3.zero;
            Vector3 way = on ? holder.rotation * new Vector3(0f, -0.259f, 0.966f) : Vector3.forward;
            Shader.SetGlobalVector(TorchId, new Vector4(at.x, at.y, at.z, on ? 1f : 0f));
            Shader.SetGlobalVector(TorchDirId, new Vector4(way.x, way.y, way.z, PlayerFlashlight.Range));
        }

        public void Release()
        {
            Object.Destroy(mask);
            foreach (Mesh mesh in made)
                Object.Destroy(mesh);
            if (ownMaterial)
                Object.Destroy(material);
        }
    }
}
