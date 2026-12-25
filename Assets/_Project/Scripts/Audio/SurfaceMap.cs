using System.Collections.Generic;
using Dustline.Raid;
using Dustline.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Audio
{
    public enum Surface
    {
        Unknown,
        Grass,
        Dirt,
        Gravel,
        Concrete,
        Wood,
        Metal,
        Sand,
        Snow
    }

    // What the ground under a point is made of, for footsteps, bullet impacts and shell casings.
    // Order of evidence:
    //   1. inside a building (BuildingCutaway footprint): wood floor, concrete for garages, shops, schools and the like
    //   2. the collider straight below / the one that was hit: its PhysicMaterial name, then its object name (COL_ ...),
    //      then the material of its renderer
    //   3. the flat ground meshes of the map ("Ground Road ...", "Ground Path ...", gardens): a coarse 1 m grid,
    //      rasterised once per scene from their triangles (the roads and paths have no colliders of their own)
    //   4. the map default: grass outdoors
    // Names decide through Classify, a pure function the tests check.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class SurfaceMap
    {
        const float Cell = 1f;
        static readonly RaycastHit[] downHits = new RaycastHit[6];

        static Scene builtForScene;
        static bool built;
        static readonly List<BuildingCutaway> buildings = new List<BuildingCutaway>();
        static byte[] grid;
        static int gridW, gridH;
        static Vector2 gridOrigin;
        static Surface fallback = Surface.Grass;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            built = false;
            grid = null;
            buildings.Clear();
        }

        // ----- pure rules -----

        // Surface from any name (material, object, physic material). Unknown if no word matches.
        public static Surface Classify(string name)
        {
            if (string.IsNullOrEmpty(name))
                return Surface.Unknown;

            string n = name.ToLowerInvariant();
            if (Has(n, "water", "pond", "trail"))
                return Surface.Dirt;
            if (Has(n, "carpet", "rug"))
                return Surface.Wood;
            if (Has(n, "metal", "steel", "iron", "grate", "container", "rail", "car", "truck", "bus", "barrel", "dumpster"))
                return Surface.Metal;
            if (Has(n, "wood", "plank", "sleeper", "deck", "parquet", "timber", "crate", "pallet", "table", "fence", "porch", "trunk", "tree", "log", "bench"))
                return Surface.Wood;
            if (Has(n, "gravel", "pebble", "ballast", "rubble"))
                return Surface.Gravel;
            if (Has(n, "sand", "beach", "dune", "desert"))
                return Surface.Sand;
            if (Has(n, "asphalt", "road", "street", "paving", "pavement", "curb", "kerb", "concrete", "sidewalk", "plaza",
                    "parking", "schoolyard", "tile", "stone", "brick", "cement", "slab", "floor_concrete", "garage"))
                return Surface.Concrete;
            if (Has(n, "dirt", "path", "verge", "mud", "soil", "field", "farm", "track", "allotment", "earth"))
                return Surface.Dirt;
            if (Has(n, "grass", "lawn", "garden", "meadow", "hay", "park", "hedge", "bush"))
                return Surface.Grass;
            if (Has(n, "floor", "interior", "room"))
                return Surface.Wood;
            return Surface.Unknown;
        }

        // Floor material of a building from its name: hard floors for the working buildings, boards for homes.
        public static Surface BuildingFloor(string buildingName)
        {
            string n = (buildingName ?? string.Empty).ToLowerInvariant();
            return Has(n, "garage", "shop", "market", "school", "store", "factory", "warehouse", "station", "depot", "hall", "gas")
                ? Surface.Concrete
                : Surface.Wood;
        }

        static bool Has(string n, params string[] words)
        {
            foreach (string w in words)
                if (n.Contains(w))
                    return true;
            return false;
        }

        // ----- queries -----

        // Ground under a walking character.
        public static Surface At(Vector3 position)
        {
            EnsureBuilt();

            // on an upper floor what lies under the feet decides, not the building's ground floor
            bool upstairs = Storeys.Active && Storeys.FloorOf(position.y) > 0;
            for (int i = 0; i < buildings.Count && !upstairs; i++)
                if (buildings[i] != null && buildings[i].Contains(position))
                    return BuildingFloor(buildings[i].name);
            // the houses with an upper floor among the meadows (Valeria) have boards on both floors
            if (Storeys.Active && fallback == Surface.Grass && StoreyBuilding.At(position) != null)
                return Surface.Wood;

            int count = Physics.RaycastNonAlloc(position + Vector3.up * 0.6f, Vector3.down, downHits, 1.6f, ~0, QueryTriggerInteraction.Ignore);
            Collider best = null;
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider c = downHits[i].collider;
                if (c == null || c.GetComponentInParent<Combat.Health>() != null)
                    continue;
                if (downHits[i].distance < nearest)
                {
                    nearest = downHits[i].distance;
                    best = c;
                }
            }

            Surface fromCollider = best != null ? OfCollider(best, true) : Surface.Unknown;
            if (fromCollider != Surface.Unknown)
                return fromCollider;

            Surface fromGrid = GridAt(position);
            return fromGrid != Surface.Unknown ? fromGrid : fallback;
        }

        // Surface of a collider a bullet hit. Big ground slabs fall back to the ground grid at the point.
        public static Surface OfHit(Collider collider, Vector3 point)
        {
            EnsureBuilt();
            Surface s = collider != null ? OfCollider(collider, false) : Surface.Unknown;
            if (s != Surface.Unknown)
                return s;
            if (point.y < 0.4f)
            {
                Surface g = GridAt(point);
                return g != Surface.Unknown ? g : fallback;
            }

            return Surface.Concrete; // walls and props without a telling name: something hard
        }

        static Surface OfCollider(Collider c, bool ground)
        {
            if (c.sharedMaterial != null)
            {
                Surface s = Classify(c.sharedMaterial.name);
                if (s != Surface.Unknown)
                    return s;
            }

            string name = c.name;
            // the floors of buildings with storeys: concrete below, steel galleries above
            if (Storeys.Active && name.StartsWith("Deck_") && fallback != Surface.Gravel)
                return name.Contains("Concrete") || Storeys.FloorOf(c.bounds.max.y) == 0 && !name.Contains("Ramp") ? Surface.Concrete : Surface.Metal;
            // the map's base slab and generic ground colliders say nothing: let the grid decide
            if (ground && (name.StartsWith("Ground") || name.Contains("Placeholder") || name == "Floor" || name.Contains("Bounds")))
                return Surface.Unknown;

            Surface byName = Classify(name.StartsWith("COL_") ? name.Substring(4) : name);
            if (byName != Surface.Unknown)
                return byName;

            Renderer r = c.GetComponent<Renderer>();
            if (r == null && c.transform.parent != null)
                r = c.transform.parent.GetComponent<Renderer>();
            if (r != null && r.sharedMaterial != null)
                return Classify(r.sharedMaterial.name);
            return Surface.Unknown;
        }

        static Surface GridAt(Vector3 p)
        {
            if (grid == null)
                return Surface.Unknown;
            int x = Mathf.FloorToInt((p.x - gridOrigin.x) / Cell);
            int z = Mathf.FloorToInt((p.z - gridOrigin.y) / Cell);
            if (x < 0 || z < 0 || x >= gridW || z >= gridH)
                return Surface.Unknown;
            return (Surface)grid[z * gridW + x];
        }

        // ----- build once per scene -----

        public static void Invalidate() => built = false;

        static void EnsureBuilt()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (built && builtForScene == scene)
                return;
            built = true;
            builtForScene = scene;

            buildings.Clear();
            buildings.AddRange(Object.FindObjectsByType<BuildingCutaway>(FindObjectsSortMode.None));
            bool snow = scene.name.Contains("Forest");
            fallback = scene.name.Contains("Base") ? Surface.Dirt : snow ? Surface.Snow : scene.name.Contains("Quarry") || scene.name.Contains("Mine") ? Surface.Gravel
                : Storeys.Active && scene.name != Core.SceneNames.Raid ? Surface.Concrete : Surface.Grass;
            BuildGrid(snow);
        }

        // Rasterises the flat "Ground ..." meshes into a grid. Later (higher priority) layers overwrite: garden < field <
        // path < curb < road, the order the builders stack them in.
        static void BuildGrid(bool snow)
        {
            grid = null;
            var sources = new List<(MeshFilter filter, Surface surface, int priority)>();
            Bounds all = default;
            bool any = false;
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!r.name.StartsWith("Ground") || r.bounds.max.y > 0.5f)
                    continue;
                MeshFilter f = r.GetComponent<MeshFilter>();
                if (f == null || f.sharedMesh == null)
                    continue;
                Surface s = r.sharedMaterial != null ? Classify(r.sharedMaterial.name) : Surface.Unknown;
                if (s == Surface.Unknown)
                    s = Classify(r.name.Substring(6));
                // in Blackpine every way is trodden snow, only the lake is hard
                if (snow)
                    s = r.name.Contains("Ice") || r.name.Contains("Frost") ? Surface.Concrete : Surface.Snow;
                if (s == Surface.Unknown)
                    continue;
                int priority = r.name == "Ground" ? 0 : r.name.Contains("Road") ? 4 : r.name.Contains("Curb") || r.name.Contains("Verge") ? 3 : r.name.Contains("Path") ? 2 : 1;
                sources.Add((f, s, priority));
                if (any) all.Encapsulate(r.bounds);
                else { all = r.bounds; any = true; }
            }

            if (!any)
                return;

            gridOrigin = new Vector2(all.min.x - 1f, all.min.z - 1f);
            gridW = Mathf.Min(1024, Mathf.CeilToInt((all.size.x + 2f) / Cell));
            gridH = Mathf.Min(1024, Mathf.CeilToInt((all.size.z + 2f) / Cell));
            grid = new byte[gridW * gridH];
            for (int i = 1; i < sources.Count; i++) // stable insertion sort: same priority keeps scene order
            {
                var item = sources[i];
                int j = i - 1;
                while (j >= 0 && sources[j].priority > item.priority)
                {
                    sources[j + 1] = sources[j];
                    j--;
                }

                sources[j + 1] = item;
            }

            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var (filter, surface, _) in sources)
            {
                Mesh mesh = filter.sharedMesh;
                if (!mesh.isReadable)
                {
                    FillRect(filter.GetComponent<Renderer>().bounds, surface);
                    continue;
                }

                mesh.GetVertices(vertices);
                Matrix4x4 m = filter.transform.localToWorldMatrix;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    mesh.GetTriangles(triangles, sub);
                    for (int t = 0; t + 2 < triangles.Count; t += 3)
                        FillTriangle(m.MultiplyPoint3x4(vertices[triangles[t]]), m.MultiplyPoint3x4(vertices[triangles[t + 1]]),
                            m.MultiplyPoint3x4(vertices[triangles[t + 2]]), surface);
                }
            }
        }

        static void FillRect(Bounds b, Surface s)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt((b.min.x - gridOrigin.x) / Cell));
            int x1 = Mathf.Min(gridW - 1, Mathf.FloorToInt((b.max.x - gridOrigin.x) / Cell));
            int z0 = Mathf.Max(0, Mathf.FloorToInt((b.min.z - gridOrigin.y) / Cell));
            int z1 = Mathf.Min(gridH - 1, Mathf.FloorToInt((b.max.z - gridOrigin.y) / Cell));
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    grid[z * gridW + x] = (byte)s;
        }

        static void FillTriangle(Vector3 a, Vector3 b, Vector3 c, Surface s)
        {
            Vector2 pa = new Vector2(a.x, a.z), pb = new Vector2(b.x, b.z), pc = new Vector2(c.x, c.z);
            float minX = Mathf.Min(pa.x, Mathf.Min(pb.x, pc.x)), maxX = Mathf.Max(pa.x, Mathf.Max(pb.x, pc.x));
            float minZ = Mathf.Min(pa.y, Mathf.Min(pb.y, pc.y)), maxZ = Mathf.Max(pa.y, Mathf.Max(pb.y, pc.y));
            int x0 = Mathf.Max(0, Mathf.FloorToInt((minX - gridOrigin.x) / Cell));
            int x1 = Mathf.Min(gridW - 1, Mathf.FloorToInt((maxX - gridOrigin.x) / Cell));
            int z0 = Mathf.Max(0, Mathf.FloorToInt((minZ - gridOrigin.y) / Cell));
            int z1 = Mathf.Min(gridH - 1, Mathf.FloorToInt((maxZ - gridOrigin.y) / Cell));
            for (int z = z0; z <= z1; z++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector2(gridOrigin.x + (x + 0.5f) * Cell, gridOrigin.y + (z + 0.5f) * Cell);
                    if (InTriangle(p, pa, pb, pc))
                        grid[z * gridW + x] = (byte)s;
                }
            }
        }

        static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0;
            bool pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }
    }
}
