using System;
using Dustline.BaseBuilding;
using Dustline.BaseBuilding.View;
using Dustline.Characters;
using Dustline.Player;
using Dustline.Profile;
using Dustline.Save;
using UnityEngine;
using UnityEngine.InputSystem;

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

        public static HubController Current { get; private set; }

        public HubMode Mode { get; private set; } = HubMode.Explore;

        // The place the player stands at, or null.
        public HubInteractable Nearest => nearest;
        public PlayerController Player => player;

        public event Action ModeChanged;
        public event Action NearestChanged;

        // Fires when the player taps a building, stall or character in the world (not UI).
        public event Action<HubInteractable> Tapped;

        // Returns true if the screen position is over UI. Set by the hub screen.
        public Func<Vector2, bool> IsOverUi { get; set; }

        void Awake() => Current = this;

        void OnDestroy()
        {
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
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            CreatePlayer();
            BuildStructures();
            BuildBorder();
            SetMode(HubMode.Explore);
        }

        // ----- Building the hub -----

        void CreatePlayer()
        {
            var go = new GameObject("Player");
            go.SetActive(false);
            go.transform.position = HubLayout.SpawnPoint;

            var controller = go.AddComponent<CharacterController>();
            controller.height = 1.7f;
            controller.radius = 0.32f;
            controller.center = new Vector3(0f, 0.85f, 0f);
            controller.stepOffset = 0.3f;

            player = go.AddComponent<PlayerController>();
            go.AddComponent<PlayerAvatar>().Configure(config.CharacterModel);
            go.SetActive(true);
        }

        void BuildStructures()
        {
            var parent = new GameObject("Hub Structures").transform;
            parent.SetParent(transform, false);

            foreach (HubLayout.Structure structure in HubLayout.Structures)
            {
                GameObject model = config.StructureModel(structure.ModelKey);
                if (model == null)
                    continue;

                GameObject instance = Instantiate(model, parent);
                instance.name = HubPlaceInfo.Title(structure.Place);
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

                HubInteractable.Attach(instance, structure.Place, interact);
            }

            foreach (HubLayout.Npc npc in HubLayout.Npcs)
            {
                foreach (HubLayout.Structure structure in HubLayout.Structures)
                {
                    if (structure.Place != npc.Place)
                        continue;

                    var position = new Vector3(structure.Center.x + npc.Offset.x, 0f, structure.Center.y + npc.Offset.y);
                    HubNpc.Create(npc, position, config.CharacterModel, cosmetics, player.transform, font).transform.SetParent(parent, true);
                }
            }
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
            for (float x = 1f; x < w; x += 2f)
                Fence(parent, new Vector3(x, 0f, d), 90f);
            for (float z = 1f; z < d; z += 2f)
                Fence(parent, new Vector3(w, 0f, z), 0f);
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

            player.InputEnabled = explore;
            player.ExternalInput = Vector2.zero;
            placement.enabled = !explore;
            if (explore)
                placement.Deselect();

            world.SetBuildAidsVisible(!explore);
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

            SetNearest(HubInteractable.Nearest(player.transform.position, InteractRange));
            CheckTap();
        }

        // A tap on something usable raises Tapped, so the screen can open it or say to walk closer.
        void CheckTap()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame || Camera.main == null)
                return;

            Vector2 position = pointer.position.ReadValue();
            if (IsOverUi != null && IsOverUi(position))
                return;

            Ray ray = Camera.main.ScreenPointToRay(position);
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
                {
                    Tapped?.Invoke(target);
                    return;
                }
            }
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
