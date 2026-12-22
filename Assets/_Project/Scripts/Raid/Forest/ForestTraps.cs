using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Player;
using UnityEngine;
using UnityEngine.AI;
using WarnMark = Dustline.Enemies.GroundMark;
using TrapKind = Dustline.Raid.ForestLayout.TrapKind;

namespace Dustline.Raid
{
    // The traps of Blackpine Forest: bear traps and nets hold, a log on ropes throws whoever is under it. Everybody can step
    // into them, only who goes about his day there knows them. A shot or an explosion sets them off without harm.
    // Those of the map are used up once, the Poacher throws new ones. Made and driven by ForestDirector.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class ForestTraps : MonoBehaviour
    {
        const int ThrownMost = 8;
        const float SeenWithin = 7f;
        const float BlastRadius = 3.5f, BlastEvery = 0.2f, BlastHeard = 25f;
        static readonly Color Seen = new Color(1f, 0.62f, 0.2f), Coming = new Color(1f, 0.29f, 0.21f);

        sealed class Trap
        {
            public TrapKind Kind;
            public TrapTimer Timer;
            public Transform Root, Left, Right, Net, Log;
            public Vector3 At;
            public Vector2 Side, Ahead;
            public WarnMark Mark;
            public float NetTop;
            // since it was let go; negative: not yet
            public float Moving = -1f;
            public bool ByPlayer;

            public Vector2 Local(Vector3 p)
            {
                var d = new Vector2(p.x - At.x, p.z - At.z);
                return new Vector2(Vector2.Dot(d, Side), Vector2.Dot(d, Ahead));
            }
        }

        static ForestTraps current;
        public static ForestTraps Current => current;

        Trap[] traps = new Trap[0];
        PlayerWeapon weapon;
        DodgeAbility dodge;
        bool shot;
        float nextBlast, heard;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;

        public static ForestTraps Create(Transform parent)
        {
            var go = new GameObject("Forest Traps");
            go.transform.SetParent(parent, false);
            var made = go.AddComponent<ForestTraps>();
            made.Build();
            return made;
        }

        void Awake() => current = this;

        void OnDestroy()
        {
            if (current == this)
                current = null;
            if (weapon != null)
                weapon.Fired -= OnFired;
            foreach (Trap trap in traps)
                trap.Mark?.Destroy();
        }

        // ---------- the models ----------

        void Build()
        {
            traps = new Trap[ForestLayout.Traps.Length + ThrownMost];
            for (int i = 0; i < traps.Length; i++)
            {
                bool laid = i < ForestLayout.Traps.Length;
                TrapKind kind = laid ? ForestLayout.Traps[i].Kind : TrapKind.Bear;
                var trap = new Trap { Kind = kind };
                trap.Root = ForestModels.Make(ModelOf(kind), transform, Vector3.zero, 0f);
                if (trap.Root == null)
                    trap.Root = Plain(kind);
                trap.Left = HazardParts.Find(trap.Root, "Anim_Jaw_L");
                trap.Right = HazardParts.Find(trap.Root, "Anim_Jaw_R");
                trap.Net = HazardParts.Find(trap.Root, "Anim_Net");
                trap.Log = HazardParts.Find(trap.Root, "Anim_Log");
                trap.NetTop = trap.Net != null ? trap.Net.localPosition.y : 0f;
                Put(trap, laid ? ForestLayout.Traps[i].Position : Vector3.zero, laid ? ForestLayout.Traps[i].Yaw : 0f);
                trap.Timer = laid ? TrapTimer.Laid : default;
                trap.Root.gameObject.SetActive(laid);
                traps[i] = trap;
                Pose(trap);
            }
            heard = Time.time;
        }

        static string ModelOf(TrapKind kind) => kind == TrapKind.Bear ? ForestContent.BearTrap : kind == TrapKind.Net ? ForestContent.NetTrap : ForestContent.LogTrap;

        static void Put(Trap trap, Vector3 at, float yaw)
        {
            trap.At = at;
            trap.Root.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            Vector3 side = trap.Root.right, ahead = trap.Root.forward;
            trap.Side = new Vector2(side.x, side.z);
            trap.Ahead = new Vector2(ahead.x, ahead.z);
            trap.Moving = -1f;
            trap.ByPlayer = false;
        }

        // Without the models: boxes with moving parts of the same names.
        Transform Plain(TrapKind kind)
        {
            Transform root = new GameObject("Trap").transform;
            root.SetParent(transform, false);
            Transform Part(string name, float y)
            {
                Transform part = new GameObject(name).transform;
                part.SetParent(root, false);
                part.localPosition = new Vector3(0f, y, 0f);
                return part;
            }
            if (kind == TrapKind.Bear)
            {
                HazardParts.Box(root, "Plate", new Vector3(0f, 0.05f, 0f), new Vector3(0.3f, 0.06f, 0.3f), HazardParts.Rust);
                HazardParts.Box(Part("Anim_Jaw_L", 0.07f), "Jaw", new Vector3(-0.3f, 0f, 0f), new Vector3(0.5f, 0.08f, 0.8f), HazardParts.Dark);
                HazardParts.Box(Part("Anim_Jaw_R", 0.07f), "Jaw", new Vector3(0.3f, 0f, 0f), new Vector3(0.5f, 0.08f, 0.8f), HazardParts.Dark);
                return root;
            }
            var wood = new Color(0.36f, 0.26f, 0.18f);
            float wide = kind == TrapKind.Net ? 1.2f : 2.3f;
            HazardParts.Box(root, "Post", new Vector3(-wide, 1.8f, 0f), new Vector3(0.18f, 3.6f, 0.18f), wood);
            HazardParts.Box(root, "Post", new Vector3(wide, 1.8f, 0f), new Vector3(0.18f, 3.6f, 0.18f), wood);
            if (kind == TrapKind.Net)
                HazardParts.Box(Part("Anim_Net", 2.7f), "Net", Vector3.zero, new Vector3(2.2f, 0.08f, 2.2f), HazardParts.Yellow);
            else
                HazardParts.Box(Part("Anim_Log", 3.55f), "Log", new Vector3(0f, -2.45f, 0f), new Vector3(3.5f, 0.5f, 0.5f), wood);
            return root;
        }

        static void Pose(Trap trap)
        {
            bool shut = trap.Timer.State == TrapState.Sprung;
            float t = trap.Moving;
            switch (trap.Kind)
            {
                case TrapKind.Bear:
                    float jaw = !shut ? 0f : t < 0f ? 80f : 80f * Mathf.Clamp01(t / 0.06f);
                    if (trap.Left != null)
                        trap.Left.localRotation = Quaternion.Euler(0f, 0f, -jaw);
                    if (trap.Right != null)
                        trap.Right.localRotation = Quaternion.Euler(0f, 0f, jaw);
                    break;
                case TrapKind.Net:
                    if (trap.Net != null)
                    {
                        float fallen = !shut ? 0f : Mathf.Clamp01(t / 0.18f);
                        trap.Net.localPosition = new Vector3(trap.Net.localPosition.x, trap.NetTop - 1.9f * fallen * fallen, trap.Net.localPosition.z);
                    }
                    break;
                default:
                    if (trap.Log != null)
                    {
                        // it creaks before it comes
                        float tremble = trap.Timer.State == TrapState.Firing ? Mathf.Sin(Time.time * 60f) * 1.5f : 0f;
                        // the strike is when it hangs straight down, on its way through
                        trap.Log.localRotation = Quaternion.Euler(shut ? TrapRules.LogAngle(t + 0.4f) : 65f + tremble, 0f, 0f);
                    }
                    break;
            }
        }

        // ---------- the game ----------

        // The Poacher throws a bear trap: a ring on the ground for warnSeconds, then it is armed. False: no room, or not this map.
        public static bool Throw(Vector3 at, float warnSeconds)
        {
            if (current == null || !NavMesh.SamplePosition(at, out NavMeshHit hit, 1.5f, NavMesh.AllAreas))
                return false;
            foreach (Trap trap in current.traps)
            {
                if (trap.Timer.State != TrapState.Gone)
                    continue;
                Put(trap, new Vector3(hit.position.x, 0f, hit.position.z), Random.Range(0f, 360f));
                trap.Timer = TrapTimer.Toss(warnSeconds);
                trap.Root.gameObject.SetActive(true);
                Pose(trap);
                ForestSounds.Play("season_flare", trap.At, 0.5f, 1.4f);
                return true;
            }
            return false;
        }

        public void Tick(float dt, Health player)
        {
            if (weapon == null && player.TryGetComponent(out weapon))
                weapon.Fired += OnFired;
            if (dodge == null)
                player.TryGetComponent(out dodge);
            if (shot)
                Shoot(player.transform.position);
            shot = false;
            Blasts();

            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                Health body = bodies[i];
                if (body == null || body.IsDead)
                    continue;
                Vector3 p = body.transform.position;
                foreach (Trap trap in traps)
                {
                    if (trap.Timer.State != TrapState.Armed || Mathf.Abs(p.x - trap.At.x) > 2f || Mathf.Abs(p.z - trap.At.z) > 2f || !TrapRules.SetsOff(trap.Kind, trap.Local(p)))
                        continue;
                    if (body == player ? Rolls : ForestBodies.IsBoss(body) || ForestBodies.KnowsTheWay(body))
                        continue;
                    // whoever chases the player into it was led there
                    trap.ByPlayer = body.TryGetComponent(out RangedEnemy enemy) ? enemy.IsEngaged && enemy.TargetIsPlayer : body != player;
                    trap.Timer.Trigger(trap.Kind);
                    if (trap.Kind != TrapKind.Bear)
                        ForestSounds.Play("trap_creak", trap.At, 0.8f, 1.3f);
                }
            }

            foreach (Trap trap in traps)
            {
                TrapState before = trap.Timer.State;
                if (before == TrapState.Gone)
                    continue;
                if (trap.Timer.Tick(dt))
                    Strike(trap, player);
                if (trap.Moving >= 0f)
                    trap.Moving += dt;
                if (trap.Timer.State == TrapState.Firing || trap.Moving >= 0f && trap.Moving < 6f)
                    Pose(trap);
                if (trap.Timer.State == TrapState.Gone)
                    trap.Root.gameObject.SetActive(false);
                Show(trap, player.transform.position);
            }
        }

        bool Rolls => dodge != null && dodge.IsDodging;

        // Close by it has a ring: a phone is small and the snow is bright.
        void Show(Trap trap, Vector3 player)
        {
            TrapState state = trap.Timer.State;
            bool near = state == TrapState.Arming || (state == TrapState.Armed || state == TrapState.Firing) && (trap.At - player).sqrMagnitude < SeenWithin * SeenWithin;
            if (!near)
            {
                trap.Mark?.Hide();
                return;
            }
            trap.Mark ??= WarnMark.Disc(trap.Kind == TrapKind.Bear && trap.Timer.Thrown ? Coming : Seen);
            float full = state == TrapState.Arming ? 1f - Mathf.Clamp01(trap.Timer.Left) : state == TrapState.Firing ? 1f : 0.12f;
            trap.Mark.ShowDisc(trap.At + Vector3.up * 0.04f, trap.Kind == TrapKind.Bear ? 0.75f : trap.Kind == TrapKind.Net ? 1.2f : 1.7f, full);
        }

        void Strike(Trap trap, Health player)
        {
            trap.Moving = 0f;
            ForestSounds.Play(trap.Kind == TrapKind.Bear ? "trap_snap" : trap.Kind == TrapKind.Net ? "trap_net" : "trap_log", trap.At);
            ForestPuffs.Burst(trap.At, 0.9f, ForestPuffs.Snow, 8, 1.2f);
            NoiseBus.Emit(trap.At, 12f);
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || ForestBodies.IsBoss(body) || body == player && Rolls || !TrapRules.Strikes(trap.Kind, trap.Local(body.transform.position)))
                    continue;
                float damage = TrapRules.Damage(trap.Kind), hold = TrapRules.Hold(trap.Kind);
                Vector3 at = body.transform.position;
                if (damage > 0f && !ForestBodies.Hurt(body, damage, gameObject, trap.ByPlayer || body.Team == Team.Enemy))
                    continue;
                if (body == player)
                    CombatFx.Shake(0.35f);
                if (body == null || body.IsDead)
                    continue;
                if (hold > 0f)
                {
                    if (ForestBodies.Hold(body.transform, at, hold) && body.Team == Team.Enemy)
                        KnockbackReceiver.Stun(body.gameObject, hold);
                }
                else
                    KnockbackReceiver.Throw(body.gameObject, trap.Root.forward * 10f);
            }
        }

        // ---------- set off from afar ----------

        void OnFired() => shot = true;

        void Shoot(Vector3 from)
        {
            Vector3 aim = weapon.AimDirection;
            var way = new Vector2(aim.x, aim.z).normalized;
            float range = weapon.Weapon != null ? weapon.Weapon.Range : 12f;
            foreach (Trap trap in traps)
                // a log hangs too high, its ropes are thin
                if (trap.Kind != TrapKind.Log && TrapRules.Hit(new Vector2(from.x, from.z), way, range, new Vector2(trap.At.x, trap.At.z)))
                    Disarm(trap);
        }

        void Blasts()
        {
            if (Time.time < nextBlast)
                return;
            nextBlast = Time.time + BlastEvery;
            foreach (Trap trap in traps)
                if ((trap.Timer.State == TrapState.Armed || trap.Timer.State == TrapState.Arming) && NoiseBus.Heard(trap.At, heard, out Vector3 bang) &&
                    (bang - trap.At).sqrMagnitude < BlastRadius * BlastRadius && NoiseBus.Heard(bang + new Vector3(BlastHeard, 0f, 0f), heard, out Vector3 same) && (same - bang).sqrMagnitude < 0.01f)
                    Disarm(trap);
            heard = Time.time;
        }

        static void Disarm(Trap trap)
        {
            if (!trap.Timer.Disarm())
                return;
            trap.Moving = 0f;
            ForestSounds.Play(trap.Kind == TrapKind.Net ? "trap_net" : "trap_snap", trap.At, 0.7f);
            ForestPuffs.Burst(trap.At, 0.5f, ForestPuffs.Snow, 5);
        }
    }
}
