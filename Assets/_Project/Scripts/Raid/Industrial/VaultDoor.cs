using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // The door of the vault in the Foreman's tower. Shut until he is dead or the power fails; it shuts again when the
    // power is back, but never on somebody inside: from in there it always opens. Not part of the NavMesh.
    public sealed class VaultDoor : MonoBehaviour
    {
        // the gap in the east wall of the vault, and the room behind it (layout: foreman_tower)
        public static readonly Vector3 Place = new Vector3(92.8f, 0f, 88.5f);
        public static readonly Rect Room = new Rect(86.4f, 84.4f, 6.4f, 5.6f);
        const float Slide = 2.85f;

        [SerializeField] Rect room = Room;
        [SerializeField] Vector3 slideTo = new Vector3(0f, 0f, -Slide);

        Transform door;
        Vector3 shutAt;
        BoxCollider body;
        Renderer lamp;
        Renderer openLamp;
        float open;
        bool wantOpen;
        bool foremanDown;
        float nextCheck, nextHint;
        RaidManager watched;

        public bool IsOpen => wantOpen;
        public bool ForemanDown => foremanDown;

        // For the scene builder; without it the door stands where the layout has it.
        public void Setup(Vector3 position, Rect vault, Vector3 slide)
        {
            transform.position = position;
            room = vault;
            slideTo = slide;
        }

        void Start()
        {
            // the box is the door for everybody, the model only its look
            var frame = new GameObject("Vault Frame").transform;
            frame.SetParent(transform, false);
            frame.SetPositionAndRotation(transform.position, Quaternion.identity);
            door = new GameObject("Door").transform;
            door.SetParent(frame, false);
            body = door.gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, 1.5f, 0f);
            body.size = new Vector3(0.35f, 3f, 3f);

            // a model below this object, or one of that name next to it
            Renderer own = null;
            foreach (Transform child in transform)
                if (child != frame && own == null)
                    own = child.GetComponentInChildren<Renderer>(true);
            Transform model = own != null ? own.transform : HazardParts.InScene("Vault_Door", transform.position, 6f);
            while (own != null && model.parent != transform)
                model = model.parent;
            if (model != null && model != transform)
            {
                HazardParts.DropColliders(model);
                model.SetParent(door, true);
            }
            else
            {
                HazardParts.Box(door, "Plate", new Vector3(0f, 1.5f, 0f), new Vector3(0.3f, 3f, 3f), HazardParts.Steel);
                HazardParts.Box(door, "Wheel", new Vector3(0.2f, 1.5f, 0f), new Vector3(0.12f, 0.9f, 0.9f), HazardParts.Yellow);
                foreach (float y in new[] { 0.35f, 2.65f })
                    HazardParts.Box(door, "Band", new Vector3(0.17f, y, 0f), new Vector3(0.06f, 0.25f, 2.9f), HazardParts.Dark);
            }
            shutAt = door.position;

            lamp = HazardParts.Box(frame, "Vault Lamp Shut", new Vector3(0.35f, 3.2f, 0f), new Vector3(0.16f, 0.2f, 0.7f), new Color(1f, 0.16f, 0.1f), true);
            openLamp = HazardParts.Box(frame, "Vault Lamp Open", new Vector3(0.35f, 3.2f, 0f), new Vector3(0.16f, 0.2f, 0.7f), new Color(0.35f, 1f, 0.4f), true);
            openLamp.enabled = false;

            // a map without him keeps no secrets; when he is only away this time, it takes a power failure
            foremanDown = FindAnyObjectByType<ForemanBoss>(FindObjectsInactive.Include) == null && !BossPresence.IsAway(BossKind.Foreman);
            Watch();
        }

        void Watch()
        {
            watched = RaidManager.Instance;
            if (watched != null)
                watched.EnemyDied += OnEnemyDied;
        }

        void OnDestroy()
        {
            if (watched != null)
                watched.EnemyDied -= OnEnemyDied;
        }

        void OnEnemyDied(RangedEnemy enemy, bool byPlayer)
        {
            if (enemy != null && enemy.TryGetComponent(out ForemanBoss _))
                foremanDown = true;
        }

        void Update()
        {
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + 0.2f;
                Check();
            }

            float target = wantOpen ? 1f : 0f;
            if (Mathf.Approximately(open, target))
                return;
            open = Mathf.MoveTowards(open, target, Time.deltaTime / 1.4f);
            door.position = shutAt + slideTo * Mathf.SmoothStep(0f, 1f, open);
        }

        void Check()
        {
            Health player = RaidManager.Instance != null ? RaidManager.Instance.Player : null;
            Vector3 p = player != null ? player.transform.position : Vector3.positiveInfinity;
            bool level = player != null && World.Storeys.Same(transform.position.y + 1.1f, p.y);
            // the threshold belongs to the room, so the door does not shut on somebody walking through
            bool inside = level && (room.Contains(new Vector2(p.x, p.z)) || Flat(p - transform.position) < 1.9f && wantOpen);
            bool now = HazardMath.VaultOpen(foremanDown, PowerGrid.On, inside);
            if (now != wantOpen)
            {
                wantOpen = now;
                lamp.enabled = !now;
                openLamp.enabled = now;
                Audio.Sfx.Play("vault_door", transform.position);
            }

            if (!wantOpen && level && Flat(p - transform.position) < 3f && Time.time >= nextHint)
            {
                nextHint = Time.time + 12f;
                BarkBubbles.Show(transform, 2f, "LOCKED: THE FOREMAN OR A POWER FAILURE", HazardParts.Yellow, false);
            }
        }

        static float Flat(Vector3 d) => new Vector2(d.x, d.z).magnitude;
    }
}
