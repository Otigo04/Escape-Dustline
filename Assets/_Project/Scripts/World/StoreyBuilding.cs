using System.Collections.Generic;
using Dustline.CameraRig;
using UnityEngine;

namespace Dustline.World
{
    // A building with storeys. Its children are named L0, L1, L2 and Roof; the outer walls of a storey sit below it in
    // Wall_N, Wall_E, Wall_S and Wall_W. FloorTracker calls View a few times a second:
    // - the player is inside on storey n: the roof and everything above n is gone, and the walls of n on the camera side
    //   are cut down to a low plinth
    // - the player is outside and the building covers him: it stays whole, the OcclusionFader opens a hole around him
    // - else the whole building shows
    // Inside, a partition ("Inner...") between him and the camera is cut down like an outer wall. The stair to the roof
    // ("Stair...") turns see-through while he is still below it, and its hut on the roof goes when it covers him.
    // An open building (the pipe bridge) has no walls to cut; from below only its supports are left.
    // Containers, loot, breakable props and enemies are not parts of the building, FloorTracker hides those.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class StoreyBuilding : MonoBehaviour
    {
        public const float FieldSize = 8f;
        public const float PlinthHeight = 0.8f;
        const float Margin = 0.2f;
        // furniture up to this height over the floor never covers the player, it stays solid while he is inside
        const float LowPart = 2.5f;
        // bigger than this is a merged field with the floor in it, not one piece of furniture
        const float FieldArea = 40f;
        // further away than this the building cannot be in the picture together with the player
        const float NearPlayer = 34f;
        const float UnblockDelay = 0.25f;
        // up to this height over its storey the player still counts as below the next stair
        const float StairSlack = 0.3f;

        static readonly List<StoreyBuilding> all = new List<StoreyBuilding>();
        static readonly Vector3[] outward = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
        static readonly Renderer[] none = new Renderer[0];

        [SerializeField] Rect footprint;
        [SerializeField, Min(1)] int storeys = 1;
        [SerializeField] bool open;

        enum Look { Normal, Hidden, Cut, Keep, Ghost }

        sealed class Part
        {
            public Renderer Renderer;
            public Renderer[] One;
            public int Floor;
            public bool Roof;
            // index into outward, -1 = not an outer wall
            public int Wall;
            public bool AlongX, Inner, Stair;
            public int Field;
            public Bounds Bounds;
            public bool Solid;
            public Look Look;
            public GameObject Plinth;
            public bool PlinthTried;
        }

        List<Part> parts;
        float[] blockedUntil;
        int columns, rows;
        int viewedFrom;
        bool touched;
        OcclusionFader fader;

        public static IReadOnlyList<StoreyBuilding> All => all;
        public int Storeys => storeys;
        public Rect Footprint => footprint;
        public bool IsOpenStructure => open;
        // the player stands in it, on any storey
        public bool PlayerInside { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => all.Clear();

        public void Setup(Rect newFootprint, int newStoreys, bool isOpen)
        {
            footprint = newFootprint;
            storeys = Mathf.Max(1, newStoreys);
            open = isOpen;
            parts = null;
        }

        public bool Contains(Vector3 point) => StoreyMath.Contains(footprint, Margin, point);

        // The building at a point, or null.
        public static StoreyBuilding At(Vector3 point)
        {
            for (int i = 0; i < all.Count; i++)
                if (all[i].Contains(point))
                    return all[i];
            return null;
        }

        // Is this storey switched off above this point right now? What stands there must not show either.
        public bool IsFloorHidden(Vector3 point, int floor) =>
            blockedUntil != null && StoreyMath.Hidden(floor, false, viewedFrom, PlayerInside, Time.time < blockedUntil[FieldOf(point)]);

        void OnEnable() => all.Add(this);

        void OnDisable()
        {
            all.Remove(this);
            ShowAll();
        }

        // Before the camera's fader collects its renderers (Start): every part fades on its own, not the whole building.
        void Awake() => Collect();

        void Collect()
        {
            columns = Mathf.Max(1, Mathf.CeilToInt(footprint.width / FieldSize));
            rows = Mathf.Max(1, Mathf.CeilToInt(footprint.height / FieldSize));
            blockedUntil = new float[columns * rows];
            parts = new List<Part>();
            foreach (Transform level in transform)
            {
                bool roof = level.name == "Roof";
                int floor = roof ? storeys : FloorNumber(level.name);
                if (floor < 0)
                    continue;
                foreach (MeshRenderer r in level.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (IsActor(r.transform, level))
                        continue;
                    if (!r.TryGetComponent(out FadeGroup _))
                        r.gameObject.AddComponent<FadeGroup>();
                    Bounds b = r.bounds;
                    float top = b.max.y - floor * World.Storeys.Height;
                    int wall = roof ? -1 : WallSide(r.transform, level);
                    bool stair = r.name.StartsWith("Stair");
                    parts.Add(new Part
                    {
                        Renderer = r,
                        One = new Renderer[] { r },
                        Floor = floor,
                        Roof = roof,
                        Wall = wall,
                        AlongX = wall >= 0 ? wall % 2 == 0 : b.size.x > b.size.z,
                        Inner = wall < 0 && r.name.StartsWith("Inner"),
                        Stair = stair,
                        Field = FieldOf(b.center),
                        Bounds = b,
                        Solid = stair || top <= LowPart || b.size.x * b.size.z > FieldArea
                    });
                }
            }
        }

        // "L1" -> 1, anything else -1
        public static int FloorNumber(string levelName) =>
            levelName.Length == 2 && levelName[0] == 'L' && levelName[1] >= '0' && levelName[1] <= '9' ? levelName[1] - '0' : -1;

        // "Wall_S" (also "Wall_S 2" or "Wall_S_2") -> 2; "Wall_Pipe" is no outer wall. Order N, E, S, W.
        public static int WallNumber(string partName)
        {
            if (partName.Length < 6 || !partName.StartsWith("Wall_") || (partName.Length > 6 && char.IsLetter(partName[6])))
                return -1;
            return "NESW".IndexOf(partName[5]);
        }

        static int WallSide(Transform t, Transform level)
        {
            for (; t != null && t != level; t = t.parent)
            {
                int side = WallNumber(t.name);
                if (side >= 0)
                    return side;
            }

            return -1;
        }

        static bool IsActor(Transform t, Transform level)
        {
            for (; t != null && t != level; t = t.parent)
                if (t.TryGetComponent(out Combat.Health _) || t.TryGetComponent(out Loot.LootContainer _) ||
                    t.TryGetComponent(out Loot.LootPickup _) || t.TryGetComponent(out Combat.Destructible _))
                    return true;
            return false;
        }

        int FieldOf(Vector3 point)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt((point.x - footprint.xMin) / FieldSize), 0, columns - 1);
            int z = Mathf.Clamp(Mathf.FloorToInt((point.z - footprint.yMin) / FieldSize), 0, rows - 1);
            return z * columns + x;
        }

        // Shows the building as it has to look for a player here, on this storey.
        public void View(Vector3 player, int playerFloor, Camera cam, OcclusionFader cameraFader)
        {
            if (cam == null || cameraFader == null)
                return;
            if (parts == null)
                Collect();

            bool near = StoreyMath.Contains(footprint, NearPlayer, player);
            if (!near && !touched)
                return;

            fader = cameraFader;
            viewedFrom = playerFloor;
            PlayerInside = Contains(player);
            Vector3 toCamera = -cam.transform.forward;
            // only an open structure still loses its upper storeys from outside: it has no rooms to look into
            if (near && !PlayerInside && open)
                FindBlocked(player, playerFloor, toCamera, cam.transform.right);

            Vector3 flat = new Vector3(toCamera.x, 0f, toCamera.z).normalized;
            touched = false;
            foreach (Part part in parts)
            {
                if (part.Renderer == null)
                    continue;
                Look want = LookOf(part, player, playerFloor, toCamera, flat);
                if (want != part.Look)
                    Set(part, want);
                touched |= want != Look.Normal;
            }
        }

        Look LookOf(Part part, Vector3 player, int playerFloor, Vector3 toCamera, Vector3 flat)
        {
            bool blocking = !PlayerInside && Time.time < blockedUntil[part.Field];
            if (StoreyMath.Hidden(part.Floor, part.Roof, playerFloor, PlayerInside, blocking))
                return Look.Hidden;
            if (!PlayerInside || part.Floor != playerFloor)
                return Look.Normal;
            if (part.Wall >= 0)
                return !open && Vector3.Dot(outward[part.Wall], flat) > 0.3f ? Look.Cut : Look.Keep;
            if (part.Inner)
                return StoreyMath.WallInFront(part.Bounds.center, part.AlongX, player, flat, part.Look == Look.Cut) ? Look.Cut : Look.Normal;
            if (part.Stair && Covers(part, player, toCamera))
            {
                if (part.Floor == storeys - 1)
                    return Look.Hidden;
                if (player.y - World.Storeys.CentreHeight < part.Floor * World.Storeys.Height + StairSlack)
                    return Look.Ghost;
            }
            return part.Solid ? Look.Keep : Look.Normal;
        }

        // Stands this part between the camera and the player? With some slack before it comes back.
        static bool Covers(Part part, Vector3 player, Vector3 toCamera)
        {
            Bounds b = part.Bounds;
            b.Expand(part.Look == Look.Hidden || part.Look == Look.Ghost ? 0.9f : 0.3f);
            return b.IntersectRay(new Ray(player, toCamera));
        }

        // The fields whose roof or upper storeys stand between the camera and the player.
        void FindBlocked(Vector3 player, int playerFloor, Vector3 toCamera, Vector3 right)
        {
            Vector3 centre = player + Vector3.up * 0.9f;
            foreach (Part part in parts)
            {
                if (!StoreyMath.Hidden(part.Floor, part.Roof, playerFloor, false, true) || Time.time + UnblockDelay * 0.5f < blockedUntil[part.Field])
                    continue;
                Bounds b = part.Bounds;
                b.Expand(0.3f);
                for (int i = -1; i <= 1; i++)
                    if (b.IntersectRay(new Ray(centre + right * (i * 0.35f), toCamera)))
                    {
                        blockedUntil[part.Field] = Time.time + UnblockDelay;
                        break;
                    }
            }

            // A roof in one piece goes as a whole, so everything on it goes too: not only what stands in the field of its middle.
            foreach (Part part in parts)
            {
                float until = blockedUntil[part.Field];
                if (Time.time >= until || !StoreyMath.Hidden(part.Floor, part.Roof, playerFloor, false, true) || part.Bounds.size.x * part.Bounds.size.z <= FieldArea)
                    continue;
                for (int z = 0; z < rows; z++)
                    for (int x = 0; x < columns; x++)
                    {
                        float atX = footprint.xMin + (x + 0.5f) * FieldSize, atZ = footprint.yMin + (z + 0.5f) * FieldSize;
                        if (atX > part.Bounds.min.x && atX < part.Bounds.max.x && atZ > part.Bounds.min.z && atZ < part.Bounds.max.z)
                            blockedUntil[z * columns + x] = Mathf.Max(blockedUntil[z * columns + x], until);
                    }
            }
        }

        void Set(Part part, Look look)
        {
            if (part.Look != Look.Normal)
                fader.Release(part);
            part.Look = look;
            if (look == Look.Cut && !part.PlinthTried)
                BuildPlinth(part);
            if (part.Plinth != null)
                part.Plinth.SetActive(look == Look.Cut);

            switch (look)
            {
                case Look.Hidden:
                    fader.Hold(part, part.One, none, none);
                    break;
                case Look.Cut when part.Plinth != null:
                    fader.Hold(part, part.One, none, none);
                    break;
                // a mesh that cannot be read stays as a ghost
                case Look.Cut:
                    fader.Hold(part, none, part.One, none);
                    break;
                case Look.Ghost:
                    fader.Hold(part, none, part.One, none);
                    break;
                case Look.Keep:
                    fader.Hold(part, none, none, part.One);
                    break;
            }
        }

        void BuildPlinth(Part part)
        {
            part.PlinthTried = true;
            if (!part.Renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null || !filter.sharedMesh.isReadable)
                return;
            float height = part.Floor * World.Storeys.Height + PlinthHeight;
            Mesh mesh = WallCut.Below(filter.sharedMesh, filter.transform.localToWorldMatrix, height, part.AlongX);

            // "Chunk": the camera's fader leaves it alone
            var go = new GameObject("Chunk Plinth");
            go.layer = part.Renderer.gameObject.layer;
            go.transform.SetParent(transform, true);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = fader.SolidMaterials(part.Renderer);
            // the night light of the world reaches it as it does the wall (NightFill)
            renderer.renderingLayerMask = part.Renderer.renderingLayerMask;
            part.Plinth = go;
        }

        void ShowAll()
        {
            PlayerInside = false;
            touched = false;
            if (parts == null)
                return;
            foreach (Part part in parts)
            {
                if (part.Look != Look.Normal && fader != null)
                    fader.Release(part);
                part.Look = Look.Normal;
                if (part.Plinth != null)
                    part.Plinth.SetActive(false);
            }
        }

        void OnDestroy()
        {
            if (parts == null)
                return;
            foreach (Part part in parts)
                if (part.Plinth != null)
                    Destroy(part.Plinth.GetComponent<MeshFilter>().sharedMesh);
        }
    }

    // Cuts a wall mesh off at a height and closes the top, in world space. Used for the plinth of a cut wall.
    public static class WallCut
    {
        struct Corner
        {
            public Vector3 P, N;
            public Vector2 Uv;
            public Color C;
        }

        // A piece of the cut along the wall: from A to B, between the depths Low and High. First it is one line of an outline
        // from (A, Low) to (B, High), in any direction, after Merge a rectangle.
        struct Span
        {
            public float A, B, Low, High;
            // stands this many caps above the bottom one, so two at one height do not flicker
            public int Step;
            public Vector2 Uv;
            public Color C;
        }

        // alongX: the wall runs along x (a north or south wall), else along z.
        public static Mesh Below(Mesh source, Matrix4x4 toWorld, float height, bool alongX)
        {
            Vector3[] vertices = source.vertices;
            Vector3[] normals = source.normals;
            Vector2[] uvs = source.uv;
            Color[] colors = source.colors;
            var outP = new List<Vector3>();
            var outN = new List<Vector3>();
            var outUv = new List<Vector2>();
            var outC = new List<Color>();
            var submeshes = new List<List<int>>();
            var polygon = new Corner[3];
            var cut = new List<Corner>(4);
            var spans = new List<Span>();

            Corner At(int i) => new Corner
            {
                P = toWorld.MultiplyPoint3x4(vertices[i]),
                N = normals.Length > i ? toWorld.MultiplyVector(normals[i]).normalized : Vector3.up,
                Uv = uvs.Length > i ? uvs[i] : Vector2.zero,
                C = colors.Length > i ? colors[i] : Color.white
            };

            void Add(Corner c)
            {
                outP.Add(c.P);
                outN.Add(c.N);
                outUv.Add(c.Uv);
                outC.Add(c.C);
            }

            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                int[] triangles = source.GetTriangles(sub);
                var result = new List<int>();
                spans.Clear();
                for (int t = 0; t + 2 < triangles.Length; t += 3)
                {
                    for (int k = 0; k < 3; k++)
                        polygon[k] = At(triangles[t + k]);

                    cut.Clear();
                    int crossings = 0;
                    Corner first = default, second = default;
                    for (int k = 0; k < 3; k++)
                    {
                        Corner a = polygon[k], b = polygon[(k + 1) % 3];
                        bool aIn = a.P.y <= height, bIn = b.P.y <= height;
                        if (aIn)
                            cut.Add(a);
                        if (aIn == bIn)
                            continue;
                        float s = (height - a.P.y) / (b.P.y - a.P.y);
                        var m = new Corner
                        {
                            P = Vector3.Lerp(a.P, b.P, s), N = Vector3.Lerp(a.N, b.N, s).normalized, Uv = Vector2.Lerp(a.Uv, b.Uv, s), C = Color.Lerp(a.C, b.C, s)
                        };
                        cut.Add(m);
                        if (crossings++ == 0)
                            first = m;
                        else
                            second = m;
                    }

                    if (cut.Count < 3)
                        continue;
                    int start = outP.Count;
                    foreach (Corner c in cut)
                        Add(c);
                    for (int k = 2; k < cut.Count; k++)
                    {
                        result.Add(start);
                        result.Add(start + k - 1);
                        result.Add(start + k);
                    }

                    if (crossings < 2)
                        continue;
                    float a0 = alongX ? first.P.x : first.P.z, a1 = alongX ? second.P.x : second.P.z;
                    float d0 = alongX ? first.P.z : first.P.x, d1 = alongX ? second.P.z : second.P.x;
                    spans.Add(new Span { A = a0, B = a1, Low = d0, High = d1, Uv = first.Uv, C = first.C });
                }

                foreach (Span s in Merge(spans))
                {
                    int start = outP.Count;
                    for (int k = 0; k < 4; k++)
                    {
                        float along = k < 2 ? s.A : s.B, depth = k == 0 || k == 3 ? s.Low : s.High, top = height + s.Step * CapStep;
                        Add(new Corner
                        {
                            P = alongX ? new Vector3(along, top, depth) : new Vector3(depth, top, along), N = Vector3.up, Uv = s.Uv, C = s.C
                        });
                    }

                    // clockwise from above
                    result.AddRange(alongX
                        ? new[] { start, start + 1, start + 2, start, start + 2, start + 3 }
                        : new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
                }

                submeshes.Add(result);
            }

            var mesh = new Mesh { name = "Plinth" };
            if (outP.Count > 65000)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(outP);
            mesh.SetNormals(outN);
            mesh.SetUVs(0, outUv);
            if (colors.Length > 0)
                mesh.SetColors(outC);
            mesh.subMeshCount = submeshes.Count;
            for (int sub = 0; sub < submeshes.Count; sub++)
                mesh.SetTriangles(submeshes[sub], sub);
            mesh.RecalculateBounds();
            return mesh;
        }

        const float CapStep = 0.002f;

        // Every closed outline becomes one top. The pieces of a wall are boxes, so its rectangle is the top; what belongs to
        // another box (a rail before the wall, a garage set back) gets its own, and a gap (a door) stays open.
        static List<Span> Merge(List<Span> lines)
        {
            var group = new int[lines.Count];
            for (int i = 0; i < group.Length; i++)
                group[i] = i;
            int Root(int i)
            {
                while (group[i] != i)
                    i = group[i] = group[group[i]];
                return i;
            }

            // lines that share an end belong together
            const float Grid = 0.004f;
            var ends = new Dictionary<(int, int), int>();
            for (int i = 0; i < lines.Count; i++)
                for (int end = 0; end < 2; end++)
                {
                    float a = end == 0 ? lines[i].A : lines[i].B, d = end == 0 ? lines[i].Low : lines[i].High;
                    int x = Mathf.RoundToInt(a / Grid), y = Mathf.RoundToInt(d / Grid);
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                            if (ends.TryGetValue((x + dx, y + dy), out int other))
                                group[Root(i)] = Root(other);
                    ends[(x, y)] = i;
                }

            var caps = new Dictionary<int, Span>();
            var longest = new Dictionary<int, float>();
            for (int i = 0; i < lines.Count; i++)
            {
                Span line = lines[i];
                float length = Mathf.Abs(line.B - line.A);
                int root = Root(i);
                bool known = caps.TryGetValue(root, out Span cap);
                if (!known || length > longest[root])
                {
                    cap.Uv = line.Uv;
                    cap.C = line.C;
                    longest[root] = length;
                }

                float a = Mathf.Min(line.A, line.B), b = Mathf.Max(line.A, line.B), low = Mathf.Min(line.Low, line.High), high = Mathf.Max(line.Low, line.High);
                cap.A = known ? Mathf.Min(cap.A, a) : a;
                cap.B = known ? Mathf.Max(cap.B, b) : b;
                cap.Low = known ? Mathf.Min(cap.Low, low) : low;
                cap.High = known ? Mathf.Max(cap.High, high) : high;
                caps[root] = cap;
            }

            var merged = new List<Span>(caps.Values);
            merged.RemoveAll(s => s.B - s.A < 0.02f || s.High - s.Low < 0.02f);
            merged.Sort((s, t) => ((t.B - t.A) * (t.High - t.Low)).CompareTo((s.B - s.A) * (s.High - s.Low)));
            for (int i = 1; i < merged.Count; i++)
            {
                Span s = merged[i];
                for (int k = 0; k < i; k++)
                    if (s.A < merged[k].B && s.B > merged[k].A && s.Low < merged[k].High && s.High > merged[k].Low)
                        s.Step = Mathf.Min(5, Mathf.Max(s.Step, merged[k].Step + 1));
                merged[i] = s;
            }

            return merged;
        }
    }
}
