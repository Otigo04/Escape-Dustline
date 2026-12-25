using System;
using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.BaseBuilding.View;
using Dustline.Characters;
using Dustline.Player;
using Dustline.Profile;
using Dustline.Save;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Dustline.Hub
{
    public enum HubMode
    {
        Explore,
        Build
    }

    // The walkable hub: puts the player, the fixed structures, the traders and the fence into the Base scene,
    // follows what the player stands next to and switches between walking and building.
    public class HubController : MonoBehaviour
    {
        const float InteractRange = 3.1f;

        [SerializeField] BaseCameraController cameraController;
        Dustline.CameraRig.OcclusionFader occlusion;
        [SerializeField] BasePlacementController placement;
        [SerializeField] BaseWorld world;

        HubConfig config;
        GameState state;
        CosmeticCatalog cosmetics;
        Font font;

        PlayerController player;
        HubInteractable nearest;
        Transform structures;
        CampLife life;
        // the people who moved in with a building, by the building's uid
        readonly Dictionary<int, HubNpc> staff = new Dictionary<int, HubNpc>();

        // Fires when a trader moves into the camp.
        public event Action<HubPlace> Arrived;

        public static HubController Current { get; private set; }

        public HubMode Mode { get; private set; } = HubMode.Explore;

        // The place the player stands at, or null.
        public HubInteractable Nearest => nearest;
        public PlayerController Player => player;
        public DodgeAbility Roll { get; private set; }

        public event Action ModeChanged;
        public event Action NearestChanged;

        // Fires when the player taps a building, stall or character in the world (not UI).
        public event Action<HubInteractable> Tapped;

        // Returns true if the screen position is over UI. Set by the hub screen.
        public Func<Vector2, bool> IsOverUi { get; set; }

        void Awake() => Current = this;

        void OnDestroy()
        {
            if (state != null)
            {
                state.Layout.Changed -= OnLayoutChanged;
                state.Changed -= RememberDeeds;
            }
            if (placement != null && life != null)
            {
                placement.QuarterDragged -= life.PreviewQuarter;
                placement.QuarterShown -= life.EndQuarterPreview;
            }
            if (Current == this)
                Current = null;
        }

        void Start()
        {
            config = Resources.Load<HubConfig>("HubConfig");
            cosmetics = Resources.Load<CosmeticCatalog>("CosmeticCatalog");
            if (config == null)
            {
                Debug.LogError("Resources/HubConfig is missing, the hub cannot be built.", this);
                enabled = false;
                return;
            }

            state = GameSession.Current;
            // a new survivor starts out on the road
            if (!state.TutorialDone)
            {
                // the tutorial raid is always by day, whatever was picked before
                Dustline.Raid.RaidTimeChoice.Current = Dustline.Raid.RaidTime.Day;
                Dustline.Raid.Contract.Take(null);
                Dustline.UI.LoadingScreen.Load(Core.SceneNames.RaidTutorial);
            }
            font = Dustline.UI.GameFont.Legacy;

            CreatePlayer();
            BuildStructures();
            BuildBorder();
            life = gameObject.AddComponent<CampLife>();
            life.Player = player;
            RememberDeeds();
            state.Changed += RememberDeeds;
            life.Init(state.Layout, state.Quarters, config.CharacterModel, cosmetics);
            state.Layout.Changed += OnLayoutChanged;
            placement.QuarterDragged += life.PreviewQuarter;
            placement.QuarterShown += life.EndQuarterPreview;
            SetMode(HubMode.Explore);
            // the signs call to the own traders and quests
            if (Online.VisitSession.Active)
                PlaceHost();
            else
                gameObject.AddComponent<CampSigns>().Init(state, this, font);
        }

        // Whoever owns the camp one visits stands in it and turns to the guest.
        void PlaceHost()
        {
            Vector3 p = player.transform.position;
            var beside = new Vector2Int(Mathf.FloorToInt(p.x) - 2, Mathf.FloorToInt(p.z) + 2);
            Vector2Int cell = FreeCell(beside);
            var data = new HubLayout.Npc { Id = "host", DisplayName = Online.VisitSession.Host.name, Place = HubPlace.Elder };
            HubNpc host = HubNpc.Create(data, new Vector3(cell.x + 0.5f, 0f, cell.y + 0.5f), config.CharacterModel, cosmetics, player.transform);
            host.transform.SetParent(structures, true);
            host.Dress(Online.VisitSession.HostState, cosmetics);
        }

        // ----- Building the hub -----

        void CreatePlayer()
        {
            var go = new GameObject("Player");
            go.SetActive(false);
            // the test switch for a new game sits on the player
            go.AddComponent<Dustline.Core.FreshStartSwitch>();
            go.transform.position = HubLayout.SpawnPoint;

            var controller = go.AddComponent<CharacterController>();
            controller.height = 1.7f;
            controller.radius = 0.32f;
            controller.center = new Vector3(0f, 0.85f, 0f);
            controller.stepOffset = 0.3f;

            player = go.AddComponent<PlayerController>();
            // before the avatar, which looks for it
            Roll = go.AddComponent<DodgeAbility>();
            go.AddComponent<PlayerAvatar>().Configure(config.CharacterModel);
            go.SetActive(true);
        }

        void BuildStructures()
        {
            structures = new GameObject("Hub Structures").transform;
            structures.SetParent(transform, false);
            foreach (HubLayout.Structure structure in HubLayout.Structures)
                Spawn(structure);
            SyncStaff(false);

            // the old camp's ready-made props: a new camp has nothing but the tent
            GameObject decor = GameObject.Find("Hub Decor");
            if (decor != null)
                decor.SetActive(false);
        }

        void RememberDeeds() => life.Remember(state.QuestsSave.flags, state.TrophiesHome);

        void OnLayoutChanged() => SyncStaff(true);

        // The trader and the tailor live where their buildings stand.
        void SyncStaff(bool announce)
        {
            BaseLayout layout = state.Layout;
            var gone = new List<int>();
            foreach (int uid in staff.Keys)
                if (layout.Find(uid) == null)
                    gone.Add(uid);

            foreach (int uid in gone)
            {
                if (staff[uid] != null)
                    Destroy(staff[uid].gameObject);
                staff.Remove(uid);
            }

            foreach (PlacedObject placed in layout.Objects)
            {
                HubPlace place = HubPlaceInfo.ForBuilding(placed.definitionId);
                foreach (HubLayout.Npc npc in HubLayout.Staff)
                {
                    if (npc.Place != place)
                        continue;

                    Vector2 center = layout.GetBounds(placed).center;
                    float yaw = placed.rotation * 90f;
                    Vector3 position = new Vector3(center.x, npc.Floor, center.y) + Quaternion.Euler(0f, yaw, 0f) * new Vector3(npc.Offset.x, 0f, npc.Offset.y);
                    if (!staff.TryGetValue(placed.uid, out HubNpc person))
                    {
                        person = HubNpc.Create(npc, position, config.CharacterModel, cosmetics, player.transform);
                        person.transform.SetParent(structures, true);
                        staff[placed.uid] = person;
                        if (announce)
                            Arrived?.Invoke(place);
                    }

                    person.Stand(position, yaw);
                }
            }
        }

        // Buildings can be put down on top of the player: step out to the nearest free cell.
        void FreeThePlayer()
        {
            BaseLayout layout = state.Layout;
            Vector3 p = player.transform.position;
            var here = new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z));
            if (!Occupied(layout, here))
                return;

            Vector2Int best = FreeCell(here);
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.position = new Vector3(best.x + 0.5f, 0.1f, best.y + 0.5f);
            body.enabled = true;
        }

        // The nearest cell somebody can stand on, with a free one in front of it.
        Vector2Int FreeCell(Vector2Int here)
        {
            BaseLayout layout = state.Layout;
            Vector2Int best = here;
            float bestDistance = float.MaxValue;
            for (int x = 1; x < layout.Width - 1; x++)
                for (int z = 1; z < layout.Depth - 1; z++)
                {
                    var cell = new Vector2Int(x, z);
                    float d = (cell - here).sqrMagnitude;
                    if (d < bestDistance && !Occupied(layout, cell) && !Occupied(layout, cell + Vector2Int.down))
                    {
                        best = cell;
                        bestDistance = d;
                    }
                }
            return best;
        }

        bool Occupied(BaseLayout layout, Vector2Int cell)
        {
            // the camp's own things come back when a building beside them goes
            if (life != null && life.Dressing != null && life.Dressing.Blocks(cell))
                return true;
            foreach (PlacedObject placed in layout.Objects)
                if (layout.GetBounds(placed).Contains(cell))
                    return true;
            return false;
        }

        void Spawn(HubLayout.Structure structure)
        {
            GameObject model = config.StructureModel(structure.ModelKey);
            if (model == null)
                return;

            GameObject instance = Instantiate(model, structures);
            instance.name = structure.ModelKey == "home_tent" ? "Home Tent" : HubPlaceInfo.Title(structure.Place);
            instance.transform.position = new Vector3(structure.Center.x, 0f, structure.Center.y);

            Transform interact = null;
            foreach (Transform t in instance.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Interact")
                    interact = t;

                var filter = t.GetComponent<MeshFilter>();
                if (filter != null && (t.name.StartsWith("Floor") || t.name.StartsWith("Wall") || t.name.StartsWith("Prop")))
                    t.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            }

            CampMerge.Merge(instance.transform, instance.transform, CampMerge.Options.Building);
            float top = 0f;
            foreach (MeshRenderer part in instance.GetComponentsInChildren<MeshRenderer>())
                top = Mathf.Max(top, part.bounds.max.y);
            Vector3 sign = instance.transform.position + Vector3.up * (top + 0.1f);

            // Whoever stands at a fixed structure is the one to talk to (Mara at the home tent): the interaction sits on
            // the character, not on the tent beside her. Before, the tent's door point was the target, so next to Mara
            // the button either did not show up or named the tent ("Camp Elder").
            bool staffed = false;
            foreach (HubLayout.Npc npc in HubLayout.Npcs)
            {
                if (npc.Place != structure.Place)
                    continue;

                var position = new Vector3(structure.Center.x + npc.Offset.x, npc.Floor, structure.Center.y + npc.Offset.y);
                HubNpc person = HubNpc.Create(npc, position, config.CharacterModel, cosmetics, player.transform);
                person.transform.SetParent(structures, true);
                // the sign hangs above the tent all the same
                HubInteractable.Attach(person.gameObject, structure.Place, null).SignOffset = sign - position;
                staffed = true;
            }

            if (!staffed)
                HubInteractable.Attach(instance, structure.Place, interact).SignOffset = sign - instance.transform.position;
        }

        // A fence around the plot, so the player cannot walk out of the hub.
        void BuildBorder()
        {
            BaseLayout layout = state.Layout;
            var parent = new GameObject("Border").transform;
            parent.SetParent(transform, false);

            float w = layout.Width;
            float d = layout.Depth;

            // invisible walls
            AddWall(parent, new Vector3(w * 0.5f, 2f, -0.5f), new Vector3(w + 2f, 4f, 1f));
            AddWall(parent, new Vector3(w * 0.5f, 2f, d + 0.5f), new Vector3(w + 2f, 4f, 1f));
            AddWall(parent, new Vector3(-0.5f, 2f, d * 0.5f), new Vector3(1f, 4f, d + 2f));
            AddWall(parent, new Vector3(w + 0.5f, 2f, d * 0.5f), new Vector3(1f, 4f, d + 2f));

            BuildTrees(parent);

            if (config.Fence == null)
                return;

            // Visible fence: pieces are 2 m long along their z axis. Only the far sides, so the view into the hub stays open.
            // The modelled scenery has the camp gate in the far fence, the road goes out there.
            bool gate = BaseEnvironment.Exists();
            for (float x = 1f; x < w; x += 2f)
                if (!gate || x < HubLayout.GateFrom || x > HubLayout.GateTo)
                    Fence(parent, new Vector3(x, 0f, d), 90f);
            for (float z = 1f; z < d; z += 2f)
                Fence(parent, new Vector3(w, 0f, z), 0f);

            // 32 fence pieces of 8 parts each become a few meshes (chunks along the fence)
            CampMerge.Merge(parent, parent, CampMerge.Options.Scenery(16f));
        }

        // A few trees outside the fence, so the hub does not end in the void.
        void BuildTrees(Transform parent)
        {
            if (config.Tree == null || BaseEnvironment.Exists())
                return;

            float w = state.Layout.Width;
            float d = state.Layout.Depth;
            var random = new System.Random(7);
            for (int i = 0; i < 46; i++)
            {
                // along the far sides and the corners, 3 to 9 m outside
                float t = (float)random.NextDouble();
                float outside = 3f + (float)random.NextDouble() * 6f;
                Vector3 p;
                switch (i % 3)
                {
                    case 0: p = new Vector3(t * (w + 12f) - 6f, 0f, d + outside); break;
                    case 1: p = new Vector3(w + outside, 0f, t * (d + 12f) - 6f); break;
                    default: p = new Vector3(-outside, 0f, t * d); break;
                }

                GameObject tree = Instantiate(config.Tree, parent);
                tree.transform.position = p;
                tree.transform.localScale = Vector3.one * (1.4f + (float)random.NextDouble() * 1.2f);
                tree.transform.rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f) * tree.transform.rotation;
                foreach (Collider c in tree.GetComponentsInChildren<Collider>())
                    Destroy(c);
            }
        }

        void Fence(Transform parent, Vector3 position, float yaw)
        {
            GameObject piece = Instantiate(config.Fence, parent);
            piece.transform.position = position;
            piece.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * piece.transform.rotation;
            foreach (Collider c in piece.GetComponentsInChildren<Collider>())
                Destroy(c);
        }

        static void AddWall(Transform parent, Vector3 center, Vector3 size)
        {
            var go = new GameObject("Wall");
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.AddComponent<BoxCollider>().size = size;
        }

        // ----- Modes -----

        public void SetMode(HubMode mode)
        {
            Mode = mode;
            bool explore = mode == HubMode.Explore;

            // an order the player has not said yes to does not stay
            if (explore && state.Tidy.InPreview)
                state.Tidy.Undo();
            if (explore)
                FreeThePlayer();
            player.InputEnabled = explore;
            player.ExternalInput = Vector2.zero;
            placement.enabled = !explore;
            if (explore)
                placement.Deselect();

            world.SetBuildAidsVisible(!explore);
            if (life != null && life.Dressing != null)
                life.Dressing.SetBuildMode(!explore);
            if (explore)
                cameraController.Follow(player.transform);
            else
                cameraController.Free();

            // walls and roofs in front of the player fade out while walking
            if (occlusion == null)
            {
                occlusion = cameraController.gameObject.AddComponent<Dustline.CameraRig.OcclusionFader>();
                occlusion.Init(player.transform);
            }
            occlusion.enabled = explore;

            if (!explore)
                SetNearest(null);

            ModeChanged?.Invoke();
        }

        // ----- Nearest place -----

        void Update()
        {
            if (Mode != HubMode.Explore || player == null)
                return;

            SetNearest(HubInteractable.Nearest(player.transform.position, player.transform.forward, InteractRange, nearest));
            CheckTap();
        }

        // Press and release outside the UI (the stick zone reports its own taps through TapAt).
        readonly TapGesture worldTap = new TapGesture();

        // A short tap on something usable raises Tapped, so the screen can open it or walk there. Only a tap (quick, no
        // drag) counts, like on the stick, so a finger that slides across the screen does not open anything.
        void CheckTap()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null)
                return;

            Vector2 position = pointer.position.ReadValue();
            // a few pixels on a 1080 screen, like the 24 reference pixels of the stick
            float scale = Screen.height > 0 ? Screen.height / 934f : 1f;
            if (pointer.press.wasPressedThisFrame)
            {
                if (IsOverUi != null && IsOverUi(position))
                    worldTap.Cancel();
                else
                    worldTap.Begin(position / scale, Time.unscaledTime);
            }
            else if (pointer.press.isPressed)
            {
                worldTap.Move(position / scale);
            }
            else if (pointer.press.wasReleasedThisFrame && worldTap.Active && worldTap.End(position / scale, Time.unscaledTime))
            {
                TapAt(worldTap.Start * scale);
            }
        }

        // What a tap at this screen position (origin bottom left) hits in the world; raises Tapped for a building, stall
        // or character. True if it hit one.
        public bool TapAt(Vector2 screenPosition)
        {
            HubInteractable target = PickAt(screenPosition);
            if (target == null)
                return false;

            Tapped?.Invoke(target);
            return true;
        }

        public HubInteractable PickAt(Vector2 screenPosition)
        {
            if (Mode != HubMode.Explore || Camera.main == null)
                return null;

            Ray ray = Camera.main.ScreenPointToRay(screenPosition);
            RaycastHit[] hits = Physics.RaycastAll(ray, 500f);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                HubInteractable target = hit.collider.GetComponentInParent<HubInteractable>();
                if (target == null)
                {
                    HubNpc npc = hit.collider.GetComponentInParent<HubNpc>();
                    if (npc != null)
                        target = Find(npc.Place);
                }

                if (target != null)
                    return target;
            }

            // a person is a thin target for a finger: the one whose body is closest on screen, within a short reach
            return CharacterNear(screenPosition, NpcReach * (Screen.height > 0 ? Screen.height / 934f : 1f));
        }

        // How far from a character a tap may land and still mean them (reference pixels of the camp UI).
        const float NpcReach = 70f;

        static HubInteractable CharacterNear(Vector2 screenPosition, float reach)
        {
            Camera camera = Camera.main;
            HubInteractable best = null;
            float bestDistance = reach;
            foreach (HubNpc npc in FindObjectsByType<HubNpc>(FindObjectsSortMode.None))
            {
                HubInteractable target = npc.GetComponent<HubInteractable>();
                if (target == null)
                    target = Find(npc.Place);
                if (target == null)
                    continue;

                // the body from the feet to the head, as a short line on screen
                Vector3 feet = camera.WorldToScreenPoint(npc.transform.position);
                Vector3 head = camera.WorldToScreenPoint(npc.transform.position + Vector3.up * 1.8f);
                if (feet.z <= 0f || head.z <= 0f)
                    continue;

                float distance = DistanceToSegment(screenPosition, feet, head);
                if (distance < bestDistance)
                {
                    best = target;
                    bestDistance = distance;
                }
            }

            return best;
        }

        public static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return (p - (a + ab * t)).magnitude;
        }

        static HubInteractable Find(HubPlace place)
        {
            foreach (HubInteractable candidate in HubInteractable.All)
                if (candidate.Place == place)
                    return candidate;

            return null;
        }

        void SetNearest(HubInteractable value)
        {
            if (value == nearest)
                return;

            nearest = value;
            NearestChanged?.Invoke();
        }
    }
}
