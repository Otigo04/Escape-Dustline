using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Characters;
using Dustline.Profile;
using UnityEngine;

namespace Dustline.Hub
{
    // What makes the camp feel lived in: the quarters with their dressing (CampDressing), a camp fire with smoke and
    // flickering light, dust in the air, tufts of grass and stones on the empty ground, and people who move in and wander about as the camp grows.
    public class CampLife : MonoBehaviour
    {
        const int MaxSettlers = 6;
        const float SettlerSpeed = 1.3f;
        const int Tufts = 260;

        class Settler
        {
            public Transform Root;
            public CharacterVisual Visual;
            public Vector3 Target;
            public float WaitUntil;
            public CapsuleCollider Body;
            // how long the player has been walking against them, and how long somebody has been in the way
            public float Pushed, Held;
        }

        // Where the fire effects are modelled; the whole group moves to the fire that burns.
        static readonly Vector3 FireSpot = new Vector3(22f, 0f, 17f);
        // Where people gather at the fire place of the market, from its middle.
        static readonly Vector3 GatherOffset = new Vector3(-0.1f, 0f, 2.3f);
        // In front of the home tent, where nothing can be built.
        static readonly Vector3 SafeSpot = new Vector3(20f, 0f, 16f);

        BaseLayout layout;
        CampQuarterPlaces quarters;
        GameObject model;
        CosmeticCatalog cosmetics;
        Material particleMaterial, grassMaterial, stoneMaterial, pathMaterial, pathEdgeMaterial;
        Light fireLight;
        readonly List<Settler> settlers = new List<Settler>();
        HubNpc[] staff = new HubNpc[0];
        float nextStaff;
        CampClutter clutter;
        CampPathView paths;
        CampDressing dressing;

        // The trodden paths between the buildings (null without the clutter material).
        public CampPathView Paths => paths;
        // Nobody walks into him, and they make room for him.
        public Dustline.Player.PlayerController Player { get; set; }
        // The camp's own places (null without the model).
        public CampDressing Dressing => dressing;
        System.Random random = new System.Random(11);

        public void Init(BaseLayout baseLayout, CampQuarterPlaces quarterPlaces, GameObject characterModel, CosmeticCatalog catalog)
        {
            layout = baseLayout;
            quarters = quarterPlaces;
            model = characterModel;
            cosmetics = catalog;

            var particle = Resources.Load<Material>("Fx/CampParticle");
            var lit = Resources.Load<Material>("Fx/Clutter");
            if (particle != null)
                particleMaterial = new Material(particle);
            if (lit != null)
            {
                grassMaterial = new Material(lit) { color = new Color(0.38f, 0.45f, 0.19f) };
                stoneMaterial = new Material(lit) { color = new Color(0.55f, 0.52f, 0.46f) };
            }

            BuildDressing();
            dressing?.Remember(flags, trophies);
            if (lit != null)
                BuildPaths(lit);
            if (particleMaterial != null)
                BuildFire();
            if (grassMaterial != null)
                BuildClutter();

            layout.Changed += Refresh;
            quarters.Changed += Refresh;
            Refresh();
        }

        void OnDestroy()
        {
            if (layout != null)
                layout.Changed -= Refresh;
            if (quarters != null)
                quarters.Changed -= Refresh;
            dressing?.Destroy();
            clutter?.Destroy();
            if (clutterMeshes != null)
                foreach (Mesh mesh in clutterMeshes)
                    Destroy(mesh);
            paths?.Destroy();
            Destroy(pathMaterial);
            Destroy(pathEdgeMaterial);
            Destroy(particleMaterial);
            Destroy(grassMaterial);
            Destroy(stoneMaterial);
        }

        int Buildings
        {
            get
            {
                int count = 0;
                foreach (PlacedObject placed in layout.Objects)
                    if (HubPlaceInfo.ForBuilding(placed.definitionId) != HubPlace.None)
                        count++;
                return count;
            }
        }

        List<string> flags = new List<string>();
        List<string> trophies = new List<string>();

        // Story flags and trophies change what stands in the camp. Cheap when nothing is new, so it can be asked often.
        public void Remember(ICollection<string> storyFlags, IReadOnlyCollection<string> trophiesHome)
        {
            if (storyFlags.Count == flags.Count && trophiesHome.Count == trophies.Count)
                return;
            flags = new List<string>(storyFlags);
            trophies = new List<string>(trophiesHome);
            dressing?.Remember(flags, trophies);
            if (layout != null)
                Refresh();
        }

        // Clutter disappears under whatever is built on it, and every building brings somebody along.
        void Refresh()
        {
            var occupied = new List<RectInt>();
            foreach (PlacedObject placed in layout.Objects)
                occupied.Add(layout.GetBounds(placed));

            // the camp's own things make room for what is built, the paths lead around the rest
            if (dressing != null)
            {
                dressing.Apply(CampRoom.Taken(layout));
                occupied.AddRange(dressing.Blocked);
            }

            // paths first: grass does not grow where people walk
            paths?.Apply(layout, dressing?.Blocked, dressing?.Hubs);
            CampPathShape.Field field = paths?.Field;
            clutter?.Apply(occupied, field == null ? null : p => field.Sample(p.x, p.z) > -0.2f || Paved(p));

            // nobody stays walled in: whoever stands where something was built moves in front of the tent
            foreach (Settler s in settlers)
                foreach (RectInt rect in occupied)
                    if (rect.Contains(new Vector2Int((int)s.Root.position.x, (int)s.Root.position.z)))
                        s.Root.position = s.Target = Free(SafeSpot, s);

            PlaceFires();

            int wanted = Mathf.Min(MaxSettlers, Buildings);
            while (settlers.Count < wanted && model != null)
                AddSettler();
        }

        // No grass on the ground of a quarter.
        bool Paved(Vector3 p)
        {
            if (dressing != null)
                foreach (CampQuarters.Quarter quarter in CampQuarters.All)
                    if (CampQuarters.GroundDepth(quarter, quarters.At(quarter.Id), new Vector2(p.x, p.z)) > 0.3f)
                        return true;
            return false;
        }

        // The fire burns at the player's own camp fire, without one at the fire place of the market. The coal drum of the
        // workyard has its own small one.
        void PlaceFires()
        {
            if (fireRoot == null)
                return;

            PlacedObject campfire = null;
            foreach (PlacedObject placed in layout.Objects)
                if (placed.definitionId == "campfire")
                    campfire = placed;
            bool market = TryFindPiece(QuarterId.Market, "Fire", out Vector3 fire);
            fireRoot.gameObject.SetActive(campfire != null || market);
            if (campfire != null)
            {
                Vector2 center = layout.GetBounds(campfire).center;
                fire = new Vector3(center.x, 0f, center.y);
            }
            fireRoot.position = fire - FireSpot;

            bool yard = TryFindPiece(QuarterId.Workyard, "Brazier", out Vector3 coal);
            coalRoot.gameObject.SetActive(yard);
            coalRoot.position = coal;
        }

        // Where a piece of the dressing stands (also while its quarter is dragged). False if it had to go.
        bool TryFindPiece(QuarterId quarter, string pieceModel, out Vector3 position)
        {
            position = Vector3.zero;
            if (dressing == null || !dressing.Plan.IsVisible(quarter, pieceModel))
                return false;
            foreach (CampQuarters.Piece piece in CampQuarters.Of(quarter).Pieces)
                if (piece.Model == pieceModel)
                    position = dressing.RootOf(quarter) + new Vector3(piece.At.x, 0f, piece.At.y);
            return true;
        }

        // ----- Moving a quarter -----

        public void PreviewQuarter(QuarterId id, Vector2Int anchor, bool fits)
        {
            dressing?.Preview(id, anchor, fits);
            PlaceFires();
        }

        public void EndQuarterPreview(QuarterId id, bool selected)
        {
            dressing?.EndPreview(id, selected);
            PlaceFires();
        }

        // ----- The camp's own places -----

        void BuildDressing()
        {
            var prefab = Resources.Load<GameObject>(CampDressing.Resource);
            if (prefab == null)
                return;

            var parent = new GameObject("Camp Dressing").transform;
            parent.SetParent(transform, false);
            dressing = new CampDressing(parent, prefab, quarters, Dustline.UI.GameFont.Legacy);
        }

        // ----- Paths -----

        // Painted trodden earth, a shade lighter than the ground of the camp, with a darker worn rim. Without the painted
        // materials a flat pale color.
        void BuildPaths(Material lit)
        {
            var painted = Resources.Load<Material>("Camp/CampPath");
            var rim = Resources.Load<Material>("Camp/CampPathEdge");
            pathMaterial = painted != null ? new Material(painted) : new Material(lit) { name = "Camp Paths", color = new Color(0.74f, 0.6f, 0.45f), mainTexture = null };
            if (rim != null)
                pathEdgeMaterial = new Material(rim);

            var parent = new GameObject("Paths").transform;
            parent.SetParent(transform, false);
            paths = new CampPathView(parent, pathMaterial, pathEdgeMaterial);
        }

        // ----- Fire and air -----

        Transform fireRoot, coalRoot;

        void BuildFire()
        {
            fireRoot = new GameObject("Fire").transform;
            fireRoot.SetParent(transform, false);
            Particles("Flames", FireSpot + Vector3.up * 0.25f, 18f, 0.7f, 0.9f, 0.45f, new Color(1f, 0.55f, 0.12f, 0.9f), new Vector3(0.45f, 0.1f, 0.45f));
            Particles("Sparks", FireSpot + Vector3.up * 0.5f, 6f, 1.6f, 1.5f, 0.08f, new Color(1f, 0.8f, 0.3f, 1f), new Vector3(0.4f, 0.1f, 0.4f));
            Particles("Smoke", FireSpot + Vector3.up * 1.1f, 5f, 5f, 0.8f, 0.9f, new Color(0.55f, 0.53f, 0.5f, 0.28f), new Vector3(0.3f, 0.1f, 0.3f));
            Particles("Dust", new Vector3(layout.Width * 0.5f, 1.6f, layout.Depth * 0.5f), 14f, 7f, 0.12f, 0.09f, new Color(1f, 0.9f, 0.65f, 0.5f),
                new Vector3(layout.Width, 2.5f, layout.Depth));

            var go = new GameObject("Fire Light");
            go.transform.SetParent(transform, false);
            go.transform.SetParent(fireRoot, false);
            go.transform.position = FireSpot + Vector3.up * 1.2f;
            fireLight = go.AddComponent<Light>();
            fireLight.type = LightType.Point;
            fireLight.color = new Color(1f, 0.62f, 0.25f);
            fireLight.range = 9f;
            fireLight.intensity = 3f;

            coalRoot = new GameObject("Coal Fire").transform;
            coalRoot.SetParent(transform, false);
            Dustline.Fx.AmbientParticles.Create(coalRoot, "Coal Flames", Vector3.up * 0.8f, 7f, 0.5f, 0.5f, 0.26f, new Color(1f, 0.5f, 0.12f, 0.8f), new Vector3(0.3f, 0.05f, 0.3f), particleMaterial);
            Dustline.Fx.AmbientParticles.Create(coalRoot, "Coal Smoke", Vector3.up * 1.3f, 4f, 5f, 0.7f, 0.7f, new Color(0.4f, 0.39f, 0.38f, 0.3f), new Vector3(0.2f, 0.1f, 0.2f), particleMaterial);
        }

        void Particles(string particleName, Vector3 position, float rate, float life, float speed, float size, Color color, Vector3 box) =>
            Dustline.Fx.AmbientParticles.Create(fireRoot, particleName, position, rate, life, speed, size, color, box, particleMaterial);

        // ----- Ground clutter -----

        Mesh[] clutterMeshes;

        void BuildClutter()
        {
            Mesh tuft = TuftMesh();
            Mesh pebble = StoneMesh();
            clutterMeshes = new[] { tuft, pebble };

            var parent = new GameObject("Clutter").transform;
            parent.SetParent(transform, false);
            // one mesh per map chunk and kind instead of one object per tuft (see CampClutter)
            clutter = new CampClutter(parent, CampClutter.Scatter(Tufts, layout.Width, layout.Depth, random), tuft, pebble, grassMaterial, stoneMaterial);
        }

        // A few upright blades, seen from both sides.
        static Mesh TuftMesh()
        {
            var points = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i < 9; i++)
            {
                // golden angle: no two blades in line; the outer ones hang over, the inner ones stand
                float a = i * 2.4f, out_ = 0.03f + 0.012f * i;
                var side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 foot = side * out_;
                var across = new Vector3(-side.z, 0f, side.x) * 0.028f;
                float height = 0.36f - 0.02f * i + 0.05f * (i % 3);
                Vector3 bend = foot + side * (0.03f + out_ * 0.6f) + Vector3.up * height * 0.62f;
                int n = points.Count;
                points.Add(foot - across);
                points.Add(foot + across);
                points.Add(bend - across * 0.7f);
                points.Add(bend + across * 0.7f);
                points.Add(foot + side * (0.08f + out_ * 1.6f) + Vector3.up * height);
                foreach (int[] t in new[] { new[] { 0, 1, 3 }, new[] { 0, 3, 2 }, new[] { 2, 3, 4 } })
                    triangles.AddRange(new[] { n + t[0], n + t[1], n + t[2], n + t[0], n + t[2], n + t[1] });
            }

            var mesh = new Mesh();
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            var up = new Vector3[points.Count];
            for (int i = 0; i < up.Length; i++)
                up[i] = Vector3.up;
            mesh.normals = up;
            return mesh;
        }

        // A rough stone with flat faces, about 1 m wide (scaled down by the scatter).
        static Mesh StoneMesh()
        {
            const int around = 7;
            var ring = new[] { (-0.35f, 0.44f), (0.12f, 0.5f), (0.4f, 0.3f) };
            var corners = new Vector3[ring.Length, around];
            for (int r = 0; r < ring.Length; r++)
                for (int i = 0; i < around; i++)
                {
                    float a = (i + 0.4f * r) * Mathf.PI * 2f / around, radius = ring[r].Item2 * (0.86f + 0.28f * Mathf.Repeat(i * 0.618f + r * 0.37f, 1f));
                    corners[r, i] = new Vector3(Mathf.Cos(a) * radius, ring[r].Item1, Mathf.Sin(a) * radius);
                }

            var points = new List<Vector3>();
            void Face(Vector3 a, Vector3 b, Vector3 c)
            {
                // outside is away from the middle
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f)
                    (b, c) = (c, b);
                points.Add(a);
                points.Add(b);
                points.Add(c);
            }

            var top = new Vector3(0.05f, 0.5f, -0.03f);
            for (int i = 0; i < around; i++)
            {
                int j = (i + 1) % around;
                for (int r = 0; r < ring.Length - 1; r++)
                {
                    Face(corners[r, i], corners[r + 1, i], corners[r + 1, j]);
                    Face(corners[r, i], corners[r + 1, j], corners[r, j]);
                }
                Face(corners[ring.Length - 1, i], top, corners[ring.Length - 1, j]);
            }

            var triangles = new int[points.Count];
            for (int i = 0; i < triangles.Length; i++)
                triangles[i] = i;
            var mesh = new Mesh { name = "Stone" };
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        // ----- Settlers -----

        static readonly string[] Hair = { "hair_short", "hair_long", "hair_bun", "hair_buzz", "hair_mohawk" };
        static readonly string[] Tops = { "top_basic", "top_green", "top_blue", "top_red", "top_black" };
        static readonly string[] Pants = { "pants_basic", "pants_brown", "pants_black", "pants_camo" };
        static readonly string[] Hats = { "", "", "hat_cap", "hat_beanie", "hat_cowboy" };

        string Any(string[] options) => options[random.Next(options.Length)];

        void AddSettler()
        {
            var go = new GameObject("Settler");
            go.transform.SetParent(transform, false);
            // the first one sits by the fire, later ones arrive from the gate
            Vector2Int market = quarters.At(QuarterId.Market);
            Vector3 gather = new Vector3(market.x, 0f, market.y) + GatherOffset;
            go.transform.position = Free(settlers.Count == 0 ? (Taken(gather) ? SafeSpot : gather) : new Vector3(16f + (float)random.NextDouble() * 2f - 1f, 0f, 26f), null);

            CharacterVisual visual = CharacterVisual.Create(model, go.transform);
            visual.Apply(new Appearance
            {
                skinTone = random.Next(4),
                hairColor = random.Next(6),
                hair = Any(Hair),
                hat = Any(Hats),
                top = Any(Tops),
                pants = Any(Pants),
                backpack = string.Empty
            }, cosmetics);

            var body = go.AddComponent<CapsuleCollider>();
            body.height = 1.75f;
            body.radius = SettlerManners.BodyRadius;
            body.center = new Vector3(0f, 0.88f, 0f);

            settlers.Add(new Settler { Body = body, Root = go.transform, Visual = visual, Target = go.transform.position, WaitUntil = Time.time + 1f });
        }

        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        // A place around this one where nobody stands.
        Vector3 Free(Vector3 spot, Settler own)
        {
            Vector2 p = SettlerManners.FreeSpot(Flat(spot), at => !Taken(new Vector3(at.x, 0f, at.y)) && !Meets(own, at + Vector2.one * 100f, at));
            return new Vector3(p.x, spot.y, p.y);
        }

        // Would a step from here to there end in the player, a trader or another settler?
        bool Meets(Settler own, Vector2 from, Vector2 to)
        {
            if (Player != null && SettlerManners.Blocks(from, to, Flat(Player.transform.position), SettlerManners.FromPlayer))
                return true;
            foreach (Settler other in settlers)
                if (other != own && SettlerManners.Blocks(from, to, Flat(other.Root.position), SettlerManners.FromEachOther))
                    return true;
            foreach (HubNpc person in staff)
                if (person != null && SettlerManners.Blocks(from, to, Flat(person.transform.position), SettlerManners.FromEachOther))
                    return true;
            return false;
        }

        // Whoever stands in the player's way steps aside. If there is no room at all he walks through them, he is never shut in.
        void MakeRoom(Settler s)
        {
            if (Player == null)
                return;
            Vector2 at = Flat(s.Root.position), player = Flat(Player.transform.position), walking = Flat(Player.MoveDirection);
            if (!SettlerManners.Pushed(at, player, walking))
            {
                s.Pushed = 0f;
                if (!s.Body.enabled && Vector2.Distance(at, player) > SettlerManners.FromPlayer)
                    s.Body.enabled = true;
                return;
            }
            s.Pushed += Time.deltaTime;
            if (s.Pushed < SettlerManners.Patience)
                return;
            s.Pushed = 0f;
            StepAside(s, at, player, walking);
        }

        void StepAside(Settler s, Vector2 at, Vector2 player, Vector2 walking)
        {
            Vector3 from = s.Root.position;
            if (SettlerManners.Aside(at, player, walking, p => Walkable(from, new Vector3(p.x, 0f, p.y)) && !Meets(s, at, p), out Vector2 place))
            {
                s.Target = new Vector3(place.x, from.y, place.y);
                s.WaitUntil = 0f;
            }
            else
            {
                s.Body.enabled = false;
            }
        }

        // Is something built at this spot, or does a piece of the camp stand there?
        bool Taken(Vector3 spot)
        {
            var cell = new Vector2Int((int)spot.x, (int)spot.z);
            foreach (PlacedObject placed in layout.Objects)
                if (layout.GetBounds(placed).Contains(cell))
                    return true;
            return dressing != null && dressing.Blocks(cell);
        }

        bool Walkable(Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            int steps = Mathf.CeilToInt(way.magnitude / 0.5f);
            for (int i = 1; i <= steps; i++)
            {
                Vector3 p = from + way * (i / (float)steps);
                if (p.x < 1f || p.z < 1f || p.x > layout.Width - 1f || p.z > layout.Depth - 1f)
                    return false;

                var cell = new Vector2Int((int)p.x, (int)p.z);
                if (Taken(p))
                    return false;
                foreach (RectInt obstacle in layout.Obstacles)
                    if (obstacle.Contains(cell) && i > 2)
                        return false;
            }

            return true;
        }

        void LateUpdate()
        {
            if (dressing != null && Camera.main != null)
                dressing.FaceCamera(Camera.main.transform.rotation);
        }

        void Update()
        {
            if (fireLight != null)
                fireLight.intensity = 2.6f + Mathf.PerlinNoise(Time.time * 7f, 0.3f) * 1.4f;

            if (Time.time >= nextStaff)
            {
                nextStaff = Time.time + 3f;
                staff = FindObjectsByType<HubNpc>(FindObjectsSortMode.None);
            }

            foreach (Settler s in settlers)
            {
                MakeRoom(s);
                Vector3 way = s.Target - s.Root.position;
                way.y = 0f;
                bool walking = way.magnitude > 0.15f && Time.time >= s.WaitUntil;
                if (walking)
                {
                    Vector3 step = way.normalized * Mathf.Min(way.magnitude, SettlerSpeed * Time.deltaTime);
                    if (Meets(s, Flat(s.Root.position), Flat(s.Root.position + step)))
                    {
                        // somebody is there: wait for a moment, then go elsewhere
                        walking = false;
                        s.Held += Time.deltaTime;
                        if (s.Held > 0.8f)
                        {
                            s.Held = 0f;
                            s.Target = s.Root.position;
                        }
                    }
                    else
                    {
                        s.Held = 0f;
                        s.Root.position += step;
                    }
                    s.Root.rotation = Quaternion.RotateTowards(s.Root.rotation, Quaternion.LookRotation(way), 360f * Time.deltaTime);
                }
                else if (way.magnitude <= 0.15f)
                {
                    // rest a moment, then look for the next place that can be reached in a straight line
                    s.WaitUntil = Time.time + 2f + (float)random.NextDouble() * 5f;
                    Vector3 next = s.Root.position + new Vector3((float)random.NextDouble() * 14f - 7f, 0f, (float)random.NextDouble() * 14f - 7f);
                    if (Walkable(s.Root.position, next))
                        s.Target = next;
                }

                // the walk animation costs real CPU (skinning graph): only what is on screen is animated
                if (CampCulling.InView(s.Root.position))
                    s.Visual.Tick(Time.deltaTime, walking ? 0.35f : 0f, false, false);
            }
        }
    }
}
