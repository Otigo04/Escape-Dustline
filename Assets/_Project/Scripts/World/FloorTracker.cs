using System.Collections.Generic;
using Dustline.CameraRig;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Player;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.World
{
    // Sits once in the scene of a map with upper floors. Switches the storey rules on while the scene runs (Storeys),
    // knows the player's storey, lets the buildings open up around him (StoreyBuilding), hides who and what stands on a
    // storey that is not shown, and darkens enemies on another storey: to be seen, but not to be hit.
    // Runs before everything else, so the rules hold from the first Awake.
    [DefaultExecutionOrder(-500)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class FloorTracker : MonoBehaviour
    {
        const float ViewSeconds = 0.08f;
        const float OtherStoreyBrightness = 0.55f;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        enum Seen { Normal, Dimmed, Hidden }

        sealed class Actor
        {
            public Seen Seen;
            // of a dimmed one
            public Renderer[] Renderers;
            public Canvas[] Canvases;
            public int Round;
        }

        readonly Dictionary<GameObject, Actor> actors = new Dictionary<GameObject, Actor>();
        readonly List<GameObject> gone = new List<GameObject>();
        MaterialPropertyBlock block;
        Transform player;
        Camera cam;
        OcclusionFader fader;
        float nextView;
        int round;
        bool registered;
        ExtractionZone[] exits;

        public static FloorTracker Current { get; private set; }

        // The player's storey: 0, 1 or 2, with some slack on stairs.
        public int Floor { get; private set; }
        public event System.Action<int> FloorChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Current = null;
            things.Clear();
        }

        // Things put on an upper storey after the buildings woke up (a bedroll, a table): they hide with their floor.
        static readonly List<GameObject> things = new List<GameObject>();
        public static void Keep(GameObject thing) => things.Add(thing);

        [SerializeField] int maxFloor = Storeys.UsualMaxFloor;

        // Called by the builder of a map with more than three storeys.
        public void Setup(int highestFloor) => maxFloor = highestFloor;

        void OnEnable()
        {
            Current = this;
            if (!registered)
                Storeys.Register(maxFloor);
            registered = true;
        }

        void OnDisable()
        {
            if (registered)
                Storeys.Unregister();
            registered = false;
            if (Current == this)
                Current = null;
            foreach (KeyValuePair<GameObject, Actor> pair in actors)
                if (pair.Key != null)
                    Show(pair.Key, pair.Value, Seen.Normal);
            actors.Clear();
        }

        void Start()
        {
            if (FindAnyObjectByType<EnemySleep>() == null)
                gameObject.AddComponent<EnemySleep>();
        }

        void LateUpdate()
        {
            if (player == null && !FindPlayer())
                return;

            int floor = StoreyMath.NextFloor(Floor, Storeys.Feet(player));
            bool changed = floor != Floor;
            if (changed)
            {
                Floor = floor;
                FloorChanged?.Invoke(floor);
            }

            if (!changed && Time.time < nextView)
                return;
            nextView = Time.time + ViewSeconds;

            if (cam == null || fader == null)
            {
                cam = Camera.main;
                fader = cam != null ? cam.GetComponent<OcclusionFader>() : null;
            }

            IReadOnlyList<StoreyBuilding> buildings = StoreyBuilding.All;
            for (int i = 0; i < buildings.Count; i++)
                buildings[i].View(player.position, Floor, cam, fader);
            ViewActors();
        }

        bool FindPlayer()
        {
            RaidManager manager = RaidManager.Instance;
            if (manager != null && manager.Player != null)
                player = manager.Player.transform;
            else
            {
                PlayerController controller = FindAnyObjectByType<PlayerController>();
                player = controller != null ? controller.transform : null;
            }

            return player != null;
        }

        // ----- who and what stands on the storeys -----

        void ViewActors()
        {
            round++;
            float feet = Storeys.Feet(player);
            for (int i = 0; i < RangedEnemy.Active.Count; i++)
            {
                RangedEnemy enemy = RangedEnemy.Active[i];
                float own = Storeys.Feet(enemy.transform);
                View(enemy.gameObject, own, !Storeys.Same(own, feet));
            }

            for (int i = 0; i < LootContainer.Active.Count; i++)
            {
                LootContainer container = LootContainer.Active[i];
                View(container.gameObject, container.GroundHeight, false);
            }

            for (int i = 0; i < LootPickup.Active.Count; i++)
                View(LootPickup.Active[i].gameObject, LootPickup.Active[i].transform.position.y, false);
            for (int i = 0; i < Destructible.Active.Count; i++)
                View(Destructible.Active[i].gameObject, Destructible.Active[i].transform.position.y, false);

            for (int i = things.Count - 1; i >= 0; i--)
                if (things[i] == null)
                    things.RemoveAt(i);
                else
                    View(things[i], things[i].transform.position.y, false);

            // an exit on a roof goes with the roof, or its ring hangs in the air beside whoever stands below
            exits ??= FindObjectsByType<ExtractionZone>();
            foreach (ExtractionZone exit in exits)
                if (exit != null)
                    View(exit.gameObject, exit.transform.position.y, false);

            // destroyed, or no longer in any list
            gone.Clear();
            foreach (KeyValuePair<GameObject, Actor> pair in actors)
                if (pair.Key == null || pair.Value.Round != round)
                    gone.Add(pair.Key);
            foreach (GameObject go in gone)
            {
                if (go != null)
                    Show(go, actors[go], Seen.Normal);
                else
                    Unseen.Show(go);
                actors.Remove(go);
            }
        }

        void View(GameObject go, float feet, bool otherStorey)
        {
            Vector3 at = go.transform.position;
            StoreyBuilding building = StoreyBuilding.At(at);
            // a map with storeys has houses without them as well (Valeria): what stands in those hides the same way
            bool hidden = building != null && building.IsFloorHidden(at, Storeys.FloorOf(feet)) || fader != null && fader.HidesInside(go);
            Seen want = hidden ? Seen.Hidden : otherStorey ? Seen.Dimmed : Seen.Normal;
            if (!actors.TryGetValue(go, out Actor actor))
            {
                if (want == Seen.Normal)
                    return;
                actors[go] = actor = new Actor();
            }

            actor.Round = round;
            if (actor.Seen != want)
                Show(go, actor, want);
            else if (want == Seen.Hidden)
                Unseen.Hide(go);
        }

        void Show(GameObject go, Actor actor, Seen want)
        {
            // back to normal first: the renderers may have changed since
            if (actor.Seen == Seen.Hidden)
                Unseen.Show(go);
            else if (actor.Seen == Seen.Dimmed)
            {
                foreach (Renderer r in actor.Renderers)
                    if (r != null)
                        Tint(r, false);
                foreach (Canvas c in actor.Canvases)
                    if (c != null)
                        c.enabled = true;
            }

            actor.Seen = want;
            if (want == Seen.Normal)
                return;

            if (want == Seen.Hidden)
            {
                Unseen.Hide(go);
                return;
            }
            actor.Renderers = go.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer r in actor.Renderers)
                Tint(r, true);
            actor.Canvases = go.GetComponentsInChildren<Canvas>(true);
            foreach (Canvas c in actor.Canvases)
                c.enabled = false;
        }

        // One block per material slot: the hit flash works with the block of the whole renderer and does not clear these.
        void Tint(Renderer r, bool dark)
        {
            block ??= new MaterialPropertyBlock();
            Material[] materials = r.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null || !materials[i].HasProperty(BaseColorId))
                    continue;
                if (!dark)
                {
                    r.SetPropertyBlock(null, i);
                    continue;
                }

                Color c = materials[i].GetColor(BaseColorId);
                block.Clear();
                block.SetColor(BaseColorId, new Color(c.r * OtherStoreyBrightness, c.g * OtherStoreyBrightness, c.b * OtherStoreyBrightness, c.a));
                r.SetPropertyBlock(block, i);
            }
        }
    }
}
