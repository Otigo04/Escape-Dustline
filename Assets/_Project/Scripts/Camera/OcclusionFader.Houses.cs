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
    // rooms are a plain dark (OcclusionFader.Shades). Whoever stands in a building shows only if the player could really
    // see him, through a door or a window. Standing in the building is another matter, see BuildingCutaway and StoreyBuilding.
    public partial class OcclusionFader
    {
        public const float HoleRadius = 2.5f;
        const float HouseRange = 45f;
        const float HoleSpeed = 5f;
        const float SightSeconds = 0.1f, SightKept = 0.3f;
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
            // as built
            public UnityEngine.Rendering.ShadowCastingMode Shadows;
        }

        sealed class House
        {
            public BuildingCutaway Cutaway;
            public StoreyBuilding Storeys;
            public Bounds Bounds;
            public readonly List<HousePart> Parts = new List<HousePart>();
            public bool PlayerInside;
            public float Open;
            // out of the way as a whole, because the player is in the building behind it (OcclusionFader.Neighbours)
            public bool Aside;
            public Shade Cover;
            public float LastBlocking = float.NegativeInfinity;
            // found when the building first gives way (OcclusionFader.Entrances)
            public List<Doorway> Doorways;
            // the dark in the hole, and the rooms of its floor plan (OcclusionFader.Shades)
            public float Top;
            public Shade Shade;
            public bool ShadeTried, SeesInside;
            public Shade[] RoomShades;
            public bool[] RoomSeen;

            public bool Alive => Cutaway != null || Storeys != null;
            public bool Contains(Vector3 point) => Cutaway != null ? Cutaway.Contains(point) : Storeys != null && Storeys.Contains(point);
        }

        struct Sighting
        {
            public float Next, Until;
        }

        readonly List<House> houses = new List<House>();
        readonly Dictionary<Renderer, House> houseOf = new Dictionary<Renderer, House>();
        readonly HashSet<Transform> houseRoots = new HashSet<Transform>();
        readonly HashSet<Component> knownHouses = new HashSet<Component>();
        readonly Dictionary<Material, Material> holed = new Dictionary<Material, Material>();
        // those within reach, renewed every frame
        readonly List<House> nearHouses = new List<House>();
        readonly Dictionary<GameObject, Sighting> sightings = new Dictionary<GameObject, Sighting>();
        readonly HashSet<GameObject> unseen = new HashSet<GameObject>();
        readonly HashSet<GameObject> stillUnseen = new HashSet<GameObject>();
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
            houseRoots.Add(root);
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name.StartsWith("COL_") || r.GetComponentInParent<StaysSolid>() != null || r.GetComponentInParent<Combat.Health>() != null || r.GetComponentInParent<LootContainer>() != null ||
                    r.GetComponentInParent<LootPickup>() != null || r.GetComponentInParent<Combat.Destructible>() != null || r.GetComponent<TextMesh>() != null)
                    continue;
                var part = new HousePart { Renderer = r, Inside = !IsShell(r, house), Door = r.GetComponentInParent<SwingDoor>() != null, Bounds = r.bounds, Shadows = r.shadowCastingMode };
                if (house.Parts.Count == 0)
                    house.Bounds = part.Bounds;
                else
                    house.Bounds.Encapsulate(part.Bounds);
                house.Parts.Add(part);
                houseOf[r] = house;
            }

            if (house.Parts.Count == 0)
                return;
            house.Top = TopOf(house);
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

            House around = null;
            nearHouses.Clear();
            foreach (House house in houses)
            {
                if (!house.Alive)
                    continue;
                bool near = house.Bounds.SqrDistance(target.position) < HouseRange * HouseRange;
                if (!near && house.Open <= 0f && !house.PlayerInside)
                    continue;

                nearHouses.Add(house);
                bool wasInside = house.PlayerInside;
                house.PlayerInside = house.Contains(target.position);
                if (house.PlayerInside)
                {
                    // two houses can touch: one is enough
                    around ??= house;
                    // from here on the cutaway decides
                    Close(house);
                    UpdateShade(house);
                    continue;
                }
                // he steps out behind it: the hole is there at once, not the whole wall for a moment
                if (wasInside && Covers(house, centre + Vector3.up * 0.7f, back, right))
                    house.Open = 1f;
            }

            StandBack(around);
            foreach (House house in nearHouses)
            {
                if (house.PlayerInside)
                    continue;
                if (house.Aside)
                {
                    UpdateShade(house);
                    continue;
                }
                bool near = house.Bounds.SqrDistance(target.position) < HouseRange * HouseRange;

                if (near && Covers(house, centre + Vector3.up * 0.7f, back, right))
                    house.LastBlocking = Time.time;
                bool wanted = Time.time - house.LastBlocking <= ReleaseDelay;
                house.Open = Mathf.MoveTowards(house.Open, wanted ? 1f : 0f, HoleSpeed * Time.unscaledDeltaTime);
                if (house.Open <= 0f)
                    Close(house);
                UpdateShade(house);
                if (house.Open <= 0f)
                    continue;

                around ??= house;
                foreach (HousePart part in house.Parts)
                {
                    if (part.Renderer == null)
                        continue;
                    if (part.Door)
                    {
                        // before the dark
                        part.Renderer.sortingOrder = SeenOrder;
                        continue;
                    }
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

            if (Time.time < nextSight)
                return;
            nextSight = Time.time + SightSeconds;
            if (nearHouses.Count > 0 || unseen.Count > 0 || raised.Count > 0)
                ViewInside();
            ViewPeople();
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
            part.Solid = SolidMaterials(part.Renderer);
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
            {
                ClosePart(part);
                if (part.Door && part.Renderer != null && part.Renderer.sortingOrder != 0)
                    part.Renderer.sortingOrder = 0;
            }
        }

        void CloseHouses()
        {
            HideEntrances();
            foreach (House house in houses)
                Close(house);
            foreach (Shade s in shades)
                if (s.Root != null)
                    Set(s, 0f, true);
            foreach (GameObject go in unseen)
                Unseen.Show(go);
            unseen.Clear();
            stillRaised.Clear();
            LowerOthers();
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
            solidOf[m] = source;
            return holed[source] = m;
        }

        // ----- who and what is in there -----

        // the building this stands in, below its roof; whoever is on top of it is outside
        House HouseAround(Vector3 at)
        {
            foreach (House house in nearHouses)
                if (house.Alive && house.Contains(at) && at.y < house.Top && at.y > GroundOf(house) - 1.5f)
                    return house;
            return null;
        }

        // True while this stands in a building and the player has no line to it, whether there is a hole in the building or
        // not: a ruin has no roof, and an open door shows more to the camera than to him. In his own building that goes for
        // people, and with a floor plan for everything in the rooms he cannot see into.
        public bool HidesInside(GameObject go)
        {
            if (target == null || go == null || nearHouses.Count == 0)
                return false;
            Vector3 at = go.transform.position;
            House house = HouseAround(at);
            // where the way out is, is no secret
            if (house == null || go.TryGetComponent(out ExtractionZone _))
                return false;
            if (!house.PlayerInside)
                return !Sees(go, at);
            int room = RoomAt(house, at, 0.1f);
            if (room >= 0 && house.RoomSeen != null)
            {
                if (!house.RoomSeen[room])
                    return true;
                if (RoomsOf(house)[room].Contains(target.position))
                    return false;
            }
            return go.TryGetComponent(out CharacterController _) && !Sees(go, at);
        }

        // Looked up ten times a second, and whoever was seen a moment ago still is: nobody flickers behind a window bar.
        bool Sees(GameObject go, Vector3 at)
        {
            sightings.TryGetValue(go, out Sighting s);
            if (Time.time >= s.Next)
            {
                s.Next = Time.time + SightSeconds;
                if (CanSee(go, at))
                    s.Until = Time.time + SightKept;
                sightings[go] = s;
            }
            return Time.time < s.Until;
        }

        bool CanSee(GameObject go, Vector3 at)
        {
            // a character's position is its middle: head, middle, both shoulders. Everything else stands on the ground.
            if (go.TryGetComponent(out CharacterController _))
            {
                Vector3 side = Vector3.Cross(Vector3.up, at - target.position).normalized * 0.3f;
                return LineIsFree(at + Vector3.up * 0.5f, go.transform) || LineIsFree(at, go.transform) ||
                       LineIsFree(at + side + Vector3.up * 0.3f, go.transform) || LineIsFree(at - side + Vector3.up * 0.3f, go.transform);
            }
            return LineIsFree(at + Vector3.up * 0.4f, go.transform) || LineIsFree(at + Vector3.up * 1.1f, go.transform);
        }

        // From the eyes of the player to a point; people are not in the way, nor is the thing itself.
        bool LineIsFree(Vector3 to, Transform self)
        {
            Vector3 eye = target.position + Vector3.up * 0.5f;
            Vector3 way = to - eye;
            int count = Physics.RaycastNonAlloc(eye, way.normalized, sight, way.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Transform hit = sight[i].transform;
                if (self != null && hit.IsChildOf(self) || hit.IsChildOf(target) || sight[i].collider is CharacterController)
                    continue;
                return false;
            }

            return true;
        }

        void ViewInside()
        {
            foreach (House house in nearHouses)
            {
                house.SeesInside = false;
                if (house.PlayerInside && house.RoomSeen != null)
                    LookIntoRooms(house);
            }
            // on maps with storeys the FloorTracker hides, together with its own rules
            bool hide = !Storeys.Active;
            for (int i = 0; i < RangedEnemy.Active.Count; i++)
                View(RangedEnemy.Active[i].gameObject, hide);
            for (int i = 0; i < LootContainer.Active.Count; i++)
                View(LootContainer.Active[i].gameObject, hide);
            for (int i = 0; i < LootPickup.Active.Count; i++)
                View(LootPickup.Active[i].gameObject, hide);
            for (int i = 0; i < Combat.Destructible.Active.Count; i++)
                View(Combat.Destructible.Active[i].gameObject, hide);
            LowerOthers();

            seenAgain.Clear();
            foreach (GameObject go in unseen)
                if (!stillUnseen.Contains(go))
                    seenAgain.Add(go);
            foreach (GameObject go in seenAgain)
            {
                Unseen.Show(go);
                unseen.Remove(go);
            }
            stillUnseen.Clear();
        }

        void View(GameObject go, bool hide)
        {
            House house = HouseAround(go.transform.position);
            if (house == null)
                return;
            if (HidesInside(go))
            {
                if (!hide)
                    return;
                Unseen.Hide(go);
                unseen.Add(go);
                stillUnseen.Add(go);
                return;
            }
            if (!house.PlayerInside && (house.Open > 0f || house.Aside))
            {
                Raise(go);
                house.SeesInside = true;
            }
        }

        void ForgetSightings()
        {
            seenAgain.Clear();
            foreach (var pair in sightings)
                if (pair.Key == null)
                    seenAgain.Add(pair.Key);
            foreach (GameObject go in seenAgain)
                sightings.Remove(go);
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
