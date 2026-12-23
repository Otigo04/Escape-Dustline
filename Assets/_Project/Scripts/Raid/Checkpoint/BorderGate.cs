using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // The main gate. Hangs in the ceiling of the passage and comes down in an alarm. It crushes nobody: it waits at head
    // height and pushes whoever stands below to the nearer side. The other ways through the wall know nothing of it.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class BorderGate : MonoBehaviour
    {
        // where it comes down: the slot of Wall_Gatehouse at the western mouth of the passage
        public const float X = CheckpointPlan.WallWest + 0.6f;
        const float Width = 10.4f, Thick = 0.6f, Clearance = 1.05f, PushSpeed = 3.4f;

        static BorderGate current;
        public static BorderGate Current => current;

        readonly GateMotion motion = new GateMotion();
        Transform leaf;
        Vector3 leafScale;
        BoxCollider body;
        NavMeshObstacle obstacle;
        float heldOpen;
        bool moving;

        // Down and solid: nobody gets through.
        public bool Shut => motion.Blocks;
        // Broken open by the tank, for the rest of the raid.
        public bool Broken { get; private set; }
        public float Down => motion.Down;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;

        public static BorderGate Create(Transform parent)
        {
            Transform root = QuarryModels.Empty("Border Gate", parent, new Vector3(X, 0f, 0f), 90f);
            var made = root.gameObject.AddComponent<BorderGate>();
            made.Build();
            return made;
        }

        void Awake() => current = this;

        void OnDestroy()
        {
            if (current == this)
                current = null;
        }

        void Build()
        {
            Transform model = CheckpointModels.Make(CheckpointContent.Gate, transform, transform.position, 90f);
            leaf = HazardParts.Find(model, "Anim_Gate");
            if (leaf == null)
            {
                // hangs from its upper edge, like the model
                leaf = QuarryModels.Empty("Anim_Gate", transform, transform.position + Vector3.up * GateMotion.Height, 90f);
                HazardParts.Box(leaf, "Plate", new Vector3(0f, GateMotion.Height * -0.5f, 0f), new Vector3(Width, GateMotion.Height, 0.3f), CheckpointModels.Petrol);
                for (int i = 0; i < 5; i++)
                    HazardParts.Box(leaf, "Rib", new Vector3(-4f + i * 2f, GateMotion.Height * -0.5f, 0f), new Vector3(0.18f, GateMotion.Height, 0.46f), CheckpointModels.Steel);
                HazardParts.Box(leaf, "Edge", new Vector3(0f, 0.16f - GateMotion.Height, 0f), new Vector3(Width, 0.3f, 0.5f), QuarryModels.Yellow);
            }
            leafScale = leaf.localScale;
            body = gameObject.AddComponent<BoxCollider>();
            body.center = Vector3.up * (GateMotion.Height * 0.5f);
            body.size = new Vector3(Width, GateMotion.Height, Thick);
            obstacle = QuarryModels.Block(transform, body.center, body.size);
            body.enabled = obstacle.enabled = false;
            Lay();
        }

        // It rolls down out of the ceiling: there is an office above, so it cannot simply hang there in one piece. Its pivot
        // is the upper edge. Up there is nothing of it to be seen.
        void Lay()
        {
            leaf.gameObject.SetActive(motion.Down > 0.01f);
            Vector3 scale = leafScale;
            scale.y *= Mathf.Max(0.01f, motion.Down);
            leaf.localScale = scale;
        }

        // ---------- for the events ----------

        // Up, and up it stays for this long, whatever the alarm says.
        public void ForceOpen(float seconds) => heldOpen = Mathf.Max(heldOpen, seconds);

        // Something heavy goes through it: open for the rest of the raid, whether it was down or not.
        public void Ram()
        {
            if (Broken)
                return;
            Broken = true;
            bool down = motion.Down > 0.3f;
            body.enabled = obstacle.enabled = false;
            if (!down)
                return;
            Vector3 at = transform.position + Vector3.up * 1.6f;
            for (int i = -1; i <= 1; i++)
                CombatFx.Shatter(at + Vector3.forward * (i * 3f), DestructibleKind.Wood, CheckpointModels.Petrol, 1.6f);
            CombatFx.Shake(0.7f * QuarryModels.Near(at, 40f));
            BorderSounds.Play(BorderSounds.GateHit, at, 1f, 0.7f);
            while (motion.Down > 0f)
                motion.Tick(0.1f, false, false);
            Lay();
        }

        // ---------- driven by BorderPaths ----------

        public void Tick(float dt, bool alarm)
        {
            heldOpen = Mathf.Max(0f, heldOpen - dt);
            if (Broken)
                return;
            bool wants = alarm && heldOpen <= 0f;
            float before = motion.Down;
            if (!wants && before <= 0f)
            {
                moving = false;
                return;
            }
            bool hit = motion.Tick(dt, wants, wants && !motion.Blocks && Clear(dt));
            if (body.enabled != motion.Blocks)
                body.enabled = obstacle.enabled = motion.Blocks;
            if (hit)
            {
                BorderSounds.Play(BorderSounds.GateHit, transform.position);
                CombatFx.Shake(0.55f * QuarryModels.Near(transform.position, 28f));
                for (int i = -2; i <= 2; i++)
                    QuarryPuffs.Burst(transform.position + Vector3.forward * (i * 2f), 0.6f, CheckpointModels.Dust, 4);
            }
            bool moves = !Mathf.Approximately(before, motion.Down);
            if (moves && !moving)
                BorderSounds.Play(wants ? BorderSounds.GateFall : BorderSounds.GateRise, transform.position);
            // it hangs still over somebody: no new rumble for every step he takes
            moving = moves || wants && motion.Down < 1f;
            if (moves)
                Lay();
        }

        // Pushes whoever stands below to the nearer side. True while somebody is there.
        bool Clear(float dt)
        {
            bool any = false;
            var bodies = Health.Active;
            for (int i = 0; i < bodies.Count; i++)
            {
                Health someone = bodies[i];
                if (someone == null || someone.IsDead || !World.Storeys.Same(QuarryModels.Feet(someone), 0f))
                    continue;
                Vector3 p = someone.transform.position;
                float off = p.x - X;
                if (Mathf.Abs(off) > Clearance || Mathf.Abs(p.z) > Width * 0.5f + 0.3f)
                    continue;
                any = true;
                if (motion.Down > 0.1f && someone.TryGetComponent(out CharacterController walker) && walker.enabled)
                    walker.Move(new Vector3((off < 0f ? -1f : 1f) * PushSpeed * dt, -0.5f * dt, 0f));
            }
            return any;
        }
    }
}
