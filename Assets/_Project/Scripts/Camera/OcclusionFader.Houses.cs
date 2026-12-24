using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Raid;
using Dustline.World;
using UnityEngine;

namespace Dustline.CameraRig
{
    // Buildings the player walks behind. They used to turn see-through as a whole, which showed him who and what was in
    // there. Now a building keeps its walls and gets a round hole around the player: in the hole the shell is faint and the
    // rooms are not drawn at all. Whoever stands in the building shows in the hole only if the player could really see him,
    // through a door or a window. Standing in the building is another matter, see BuildingCutaway and StoreyBuilding.
    public partial class OcclusionFader
    {
        public const float HoleRadius = 2.5f;
        const float HouseRange = 45f;
        const float HoleSpeed = 5f;
        const float SightSeconds = 0.1f;
        static readonly int HoleId = Shader.PropertyToID("_Hole");
        static readonly int GlowId = Shader.PropertyToID("_Glow");
        static readonly int UnlitId = Shader.PropertyToID("_Unlit");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int ScreenHoleId = Shader.PropertyToID("_DustlineHole");

        sealed class HousePart
        {
            public Renderer Renderer;
            public bool Inside;
            // a door leaf stays as it is in the hole: it shows where the entrance is
            public bool Door;
            public Bounds Bounds;
            public Material[] Solid;
        }

        sealed class House
        {
            public BuildingCutaway Cutaway;
            public StoreyBuilding Storeys;
            public Bounds Bounds;
            public readonly List<HousePart> Parts = new List<HousePart>();
            public bool PlayerInside;
            public float Open;
            public float LastBlocking = float.NegativeInfinity;
            // found when the building first gives way (OcclusionFader.Entrances)
            public List<Doorway> Doorways;

            public bool Alive => Cutaway != null || Storeys != null;
            public bool Contains(Vector3 point) => Cutaway != null ? Cutaway.Contains(point) : Storeys != null && Storeys.Contains(point);
        }

        sealed class Unseen
        {
            public Renderer[] Renderers;
            public Canvas[] Canvases;
        }

        readonly List<House> houses = new List<House>();
        readonly Dictionary<Renderer, House> houseOf = new Dictionary<Renderer, House>();
        readonly HashSet<Component> knownHouses = new HashSet<Component>();
        readonly Dictionary<Material, Material> holed = new Dictionary<Material, Material>();
        readonly Dictionary<GameObject, Unseen> unseen = new Dictionary<GameObject, Unseen>();
        readonly List<GameObject> seenAgain = new List<GameObject>();
        readonly RaycastHit[] sight = new RaycastHit[24];
        float nextSight;

        void FindHouses()
        {
            foreach (BuildingCutaway c in FindObjectsByType<BuildingCutaway>(FindObjectsInactive.Exclude))
                if (knownHouses.Add(c))
                    AddHouse(new House { Cutaway = c }, c.transform);
            IReadOnlyList<StoreyBuilding> all = StoreyBuilding.All;
            for (int i = 0; i < all.Count; i++)
                if (!all[i].IsOpenStructure && knownHouses.Add(all[i]))
                    AddHouse(new House { Storeys = all[i] }, all[i].transform);
        }

        void AddHouse(House house, Transform root)
        {
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name.StartsWith("COL_") || r.GetComponentInParent<Combat.Health>() != null || r.GetComponentInParent<LootContainer>() != null ||
                    r.GetComponentInParent<LootPickup>() != null || r.GetComponentInParent<Combat.Destructible>() != null || r.GetComponent<TextMesh>() != null)
                    continue;
                var part = new HousePart { Renderer = r, Inside = !IsShell(r, house), Door = r.GetComponentInParent<SwingDoor>() != null, Bounds = r.bounds };
                if (house.Parts.Count == 0)
                    house.Bounds = part.Bounds;
                else
                    house.Bounds.Encapsulate(part.Bounds);
                house.Parts.Add(part);
                houseOf[r] = house;
            }

            if (house.Parts.Count > 0)
                houses.Add(house);
        }

        static bool IsShell(Renderer r, House house)
        {
            if (house.Cutaway != null)
                return r != house.Cutaway.Room && !r.transform.IsChildOfNamed("Interior", house.Cutaway.transform);
            for (Transform t = r.transform; t != null && t != house.Storeys.transform; t = t.parent)
                if (IsShellName(t.name))
                    return true;
            return false;
        }

        // walls, roof and the glow in the windows of a building with storeys
        public static bool IsShellName(string part) =>
            StoreyBuilding.WallNumber(part) >= 0 || part == "Roof" || part == "Deck" || part.StartsWith("Window Lights") || part.StartsWith("Light_Window") || IsRoof(part);

        void UpdateHouses(Vector3 right)
        {
            Vector3 centre = target.position + Vector3.up * 0.2f;
            Vector3 up = cam.transform.up;
            Vector3 back = -cam.transform.forward;
            Vector3 middle = cam.WorldToViewportPoint(centre);
            float height = cam.orthographic ? cam.orthographicSize * 2f : 2f * middle.z * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            Shader.SetGlobalVector(ScreenHoleId, new Vector4(middle.x, middle.y, HoleRadius / Mathf.Max(0.1f, height), 0f));

            bool anyOpen = false;
            House around = null;
            foreach (House house in houses)
            {
                if (!house.Alive)
                    continue;
                bool near = house.Bounds.SqrDistance(target.position) < HouseRange * HouseRange;
                if (!near && house.Open <= 0f)
                    continue;

                house.PlayerInside = house.Contains(target.position);
                if (house.PlayerInside)
                {
                    around = house;
                    // from here on the cutaway decides
                    Close(house);
                    continue;
                }

                if (near && Covers(house, centre + Vector3.up * 0.7f, back, right))
                    house.LastBlocking = Time.time;
                bool wanted = Time.time - house.LastBlocking <= ReleaseDelay;
                house.Open = Mathf.MoveTowards(house.Open, wanted ? 1f : 0f, HoleSpeed * Time.unscaledDeltaTime);
                if (house.Open <= 0f)
                {
                    Close(house);
                    continue;
                }

                anyOpen = true;
                around ??= house;
                foreach (HousePart part in house.Parts)
                {
                    if (part.Renderer == null || part.Door)
                        continue;
                    bool inHole = InHole(part.Bounds, centre, right, up) && !IsHeld(part.Renderer);
                    if (inHole && part.Solid == null)
                        OpenPart(part);
                    else if (!inHole && part.Solid != null)
                        ClosePart(part);
                    if (part.Solid != null)
                    {
                        block ??= new MaterialPropertyBlock();
                        part.Renderer.GetPropertyBlock(block);
                        block.SetFloat(FadeId, house.Open);
                        block.SetFloat(HoleId, part.Inside ? 2f : 1f);
                        part.Renderer.SetPropertyBlock(block);
                    }
                }
            }

            ShowEntrances(around);

            if (Storeys.Active)
                return;
            // on maps with storeys the FloorTracker does this together with its own rules
            if (Time.time < nextSight && anyOpen == (unseen.Count > 0))
                return;
            nextSight = Time.time + SightSeconds;
            if (!anyOpen && unseen.Count == 0)
                return;
            ViewInside();
        }

        // Stands the building between the camera and the player?
        static bool Covers(House house, Vector3 player, Vector3 toCamera, Vector3 right)
        {
            if (house.Cutaway != null)
            {
                BuildingCutaway c = house.Cutaway;
                Quaternion turn = Quaternion.Euler(0f, -c.Yaw, 0f);
                var box = new Bounds(new Vector3(0f, house.Bounds.max.y * 0.5f, 0f), new Vector3(c.Size.x, house.Bounds.max.y, c.Size.y));
                var from = new Vector3(c.Center.x, 0f, c.Center.z);
                for (int i = -1; i <= 1; i++)
                    if (box.IntersectRay(new Ray(turn * (player + right * (i * 0.35f) - from), turn * toCamera)))
                        return true;
                return false;
            }

            foreach (HousePart part in house.Parts)
                if (!part.Inside)
                    for (int i = -1; i <= 1; i++)
                        if (part.Bounds.IntersectRay(new Ray(player + right * (i * 0.35f), toCamera)))
                            return true;
            return false;
        }

        // Does the part reach into the hole, as seen by the camera?
        public static bool InHole(Bounds b, Vector3 centre, Vector3 right, Vector3 up)
        {
            Vector3 way = b.center - centre;
            float x = Mathf.Max(0f, Mathf.Abs(Vector3.Dot(way, right)) - Reach(b.extents, right));
            float y = Mathf.Max(0f, Mathf.Abs(Vector3.Dot(way, up)) - Reach(b.extents, up));
            return x * x + y * y < HoleRadius * HoleRadius * 1.1f;
        }

        static float Reach(Vector3 extents, Vector3 axis) =>
            extents.x * Mathf.Abs(axis.x) + extents.y * Mathf.Abs(axis.y) + extents.z * Mathf.Abs(axis.z);

        void OpenPart(HousePart part)
        {
            part.Solid = part.Renderer.sharedMaterials;
            var swapped = new Material[part.Solid.Length];
            for (int i = 0; i < swapped.Length; i++)
                swapped[i] = HoledOf(part.Solid[i]);
            part.Renderer.sharedMaterials = swapped;
        }

        static void ClosePart(HousePart part)
        {
            if (part.Solid == null)
                return;
            if (part.Renderer != null)
            {
                part.Renderer.sharedMaterials = part.Solid;
                part.Renderer.SetPropertyBlock(null);
            }
            part.Solid = null;
        }

        static void Close(House house)
        {
            house.Open = 0f;
            foreach (HousePart part in house.Parts)
                ClosePart(part);
        }

        void CloseHouses()
        {
            HideEntrances();
            foreach (House house in houses)
                Close(house);
            foreach (var pair in unseen)
                Show(pair.Value);
            unseen.Clear();
        }

        // Somebody else takes over these renderers: they get their own materials back first.
        void GiveBack(List<Renderer> renderers)
        {
            foreach (Renderer r in renderers)
                if (r != null && houseOf.TryGetValue(r, out House house))
                    foreach (HousePart part in house.Parts)
                        if (part.Renderer == r)
                            ClosePart(part);
        }

        Material HoledOf(Material source)
        {
            if (source == null)
                return ghostTemplate;
            if (holed.TryGetValue(source, out Material m))
                return m;
            m = new Material(GhostOf(source)) { name = source.name + " (hole)" };
            if (source.HasProperty(BaseMapId))
            {
                m.SetTextureScale(BaseMapId, source.GetTextureScale(BaseMapId));
                m.SetTextureOffset(BaseMapId, source.GetTextureOffset(BaseMapId));
            }
            if (source.HasProperty(EmissionId) && source.IsKeywordEnabled("_EMISSION"))
                m.SetColor(GlowId, source.GetColor(EmissionId));
            m.SetFloat(UnlitId, source.shader.name.EndsWith("Unlit") ? 1f : 0f);
            return holed[source] = m;
        }

        // ----- who and what is in there -----

        // True while this stands in a building the player looks at from outside, with a hole in it, and he has no line to it.
        public bool HidesInside(GameObject go)
        {
            if (target == null || go == null)
                return false;
            Vector3 at = go.transform.position;
            foreach (House house in houses)
                if (house.Open > 0f && house.Alive && !house.PlayerInside && house.Contains(at))
                    return !CanSee(go, at);
            return false;
        }

        bool CanSee(GameObject go, Vector3 at)
        {
            Vector3 eye = target.position + Vector3.up * 0.5f;
            // a character's position is its middle, a container stands on the ground
            Vector3 to = go.GetComponent<CharacterController>() != null ? at + Vector3.up * 0.5f : at + Vector3.up * 0.4f;
            Vector3 way = to - eye;
            int count = Physics.RaycastNonAlloc(eye, way.normalized, sight, way.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Transform hit = sight[i].transform;
                if (hit.IsChildOf(go.transform) || hit.IsChildOf(target) || sight[i].collider is CharacterController)
                    continue;
                return false;
            }

            return true;
        }

        void ViewInside()
        {
            for (int i = 0; i < RangedEnemy.Active.Count; i++)
                View(RangedEnemy.Active[i].gameObject);
            for (int i = 0; i < LootContainer.Active.Count; i++)
                View(LootContainer.Active[i].gameObject);
            for (int i = 0; i < LootPickup.Active.Count; i++)
                View(LootPickup.Active[i].gameObject);

            seenAgain.Clear();
            foreach (var pair in unseen)
                if (pair.Key == null || !HidesInside(pair.Key))
                    seenAgain.Add(pair.Key);
            foreach (GameObject go in seenAgain)
            {
                Show(unseen[go]);
                unseen.Remove(go);
            }
        }

        void View(GameObject go)
        {
            if (unseen.ContainsKey(go) || !HidesInside(go))
                return;
            var u = new Unseen { Renderers = go.GetComponentsInChildren<Renderer>(true), Canvases = go.GetComponentsInChildren<Canvas>() };
            foreach (Renderer r in u.Renderers)
                r.forceRenderingOff = true;
            foreach (Canvas c in u.Canvases)
                c.enabled = false;
            unseen[go] = u;
        }

        static void Show(Unseen u)
        {
            foreach (Renderer r in u.Renderers)
                if (r != null)
                    r.forceRenderingOff = false;
            foreach (Canvas c in u.Canvases)
                if (c != null)
                    c.enabled = true;
        }
    }

    static class TransformNames
    {
        // is it below something with this name, up to the root?
        public static bool IsChildOfNamed(this Transform t, string name, Transform root)
        {
            for (; t != null && t != root; t = t.parent)
                if (t.name == name)
                    return true;
            return false;
        }
    }
}
