using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Raid
{
    // One dangerous place: its shape and storey, its beat (HazardMath.For), the damage it does and its warning
    // (HazardVisual). Steam, belts, the press and the train add their own component to the same object, which it creates
    // itself when the scene builder did not. Damage of a zone counts as the player's only when the player set it off.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class HazardZone : MonoBehaviour, IKillCreditRelay
    {
        // the middle of a standing body above its floor
        const float BodyMiddle = 1.1f;
        const float WakeDistance = 32f;
        const float HintDistance = 4.5f;

        // hints already shown in this raid, one bit per kind
        static int hinted;

        [SerializeField] string id = "";
        [SerializeField] IndustrialLayout.HazardKind kind;
        [SerializeField] Rect area;
        [SerializeField] float radius;
        [SerializeField] int floor;
        [SerializeField] bool configured;

        HazardSpec spec;
        HazardVisual visual;
        float offset;
        float triggerStart = float.NegativeInfinity, warnEnd = float.NegativeInfinity, hotEnd = float.NegativeInfinity;
        float tickClock;
        float playerInside;
        float nextNear;
        bool near;
        bool powered = true;
        float perSecond;

        public string Id => id;
        public IndustrialLayout.HazardKind Kind => kind;
        public Rect Area => area;
        public float Radius => radius;
        public int Floor => floor;
        public float GroundY => floor * IndustrialLayout.StoreyHeight;
        public HazardSpec Spec => spec;
        public HazardPhase Phase { get; private set; }
        public bool Hot => Phase == HazardPhase.Hot;
        public bool Powered => powered;
        // the player is close enough to see it: sounds, particles and moving parts may run
        public bool Near => near;
        // set by the lever of the press
        public bool CreditsPlayer { get; set; }
        // fires with the new phase
        public event System.Action<HazardPhase> PhaseChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => hinted = 0;

        internal static void ForgetHints() => hinted = 0;

        public void Setup(IndustrialLayout.Hazard data)
        {
            id = data.Id;
            kind = data.Kind;
            area = data.Area;
            radius = data.Radius;
            floor = data.Floor;
            configured = true;
            transform.SetPositionAndRotation(new Vector3(area.center.x, GroundY, area.center.y), Quaternion.identity);
            ApplySpec();
        }

        // The damage per second of this one zone (the gas leak is stronger than a puddle).
        public void Override(float damagePerSecond) => perSecond = damagePerSecond;

        // A cloud that grows.
        public void Resize(float newRadius)
        {
            Vector2 centre = area.center;
            radius = newRadius;
            area = new Rect(centre.x - newRadius, centre.y - newRadius, newRadius * 2f, newRadius * 2f);
            if (visual != null)
                visual.Resize(area, radius);
        }

        void ApplySpec()
        {
            spec = HazardMath.For(kind);
            perSecond = spec.PerSecond;
        }

        void Awake() => ApplySpec();

        void Start()
        {
            if (!configured)
            {
                enabled = false;
                return;
            }

            // neighbours do not beat in step
            offset = Mathf.Repeat(area.center.x * 0.37f + area.center.y * 0.73f, Mathf.Max(1f, spec.Period));
            if (kind == IndustrialLayout.HazardKind.Steam && GetComponent<SteamVent>() == null)
                gameObject.AddComponent<SteamVent>();
            else if (kind == IndustrialLayout.HazardKind.Conveyor && GetComponent<ConveyorBelt>() == null)
                gameObject.AddComponent<ConveyorBelt>();
            else if (kind == IndustrialLayout.HazardKind.Press && GetComponent<CarPress>() == null)
                gameObject.AddComponent<CarPress>();
            else if (kind == IndustrialLayout.HazardKind.Train && GetComponent<FreightTrain>() == null)
                gameObject.AddComponent<FreightTrain>();

            visual = gameObject.AddComponent<HazardVisual>();
            visual.Setup(kind, area, radius, GroundY);
        }

        void OnEnable()
        {
            PowerGrid.Changed += OnPower;
            powered = PowerGrid.On || !NeedsPower;
        }

        void OnDisable() => PowerGrid.Changed -= OnPower;

        bool NeedsPower => kind == IndustrialLayout.HazardKind.Transformer || kind == IndustrialLayout.HazardKind.Conveyor;

        void OnPower(bool on)
        {
            if (NeedsPower)
                SetPowered(on);
        }

        public void SetPowered(bool on) => powered = on;

        // Sets it off: warns, then it is hot. While it already runs it only stays hot for longer.
        public void Trigger(float warn, float hot)
        {
            float now = Time.time;
            if (now < warnEnd)
                return;
            if (now < hotEnd)
            {
                hotEnd = Mathf.Max(hotEnd, now + hot);
                return;
            }
            triggerStart = now;
            warnEnd = now + warn;
            hotEnd = warnEnd + hot;
        }

        HazardPhase PhaseNow()
        {
            if (!powered)
                return HazardPhase.Idle;
            float now = Time.time;
            if (now < hotEnd)
                return now < warnEnd ? HazardPhase.Warn : HazardPhase.Hot;
            return spec.Triggered ? HazardPhase.Idle : HazardMath.Phase(now + offset, spec.Warn, spec.On, spec.Period);
        }

        // 0..1 through the warning, for the glow that builds up.
        float WarnProgress()
        {
            float now = Time.time;
            if (now < warnEnd)
                return Mathf.InverseLerp(triggerStart, warnEnd, now);
            return spec.Warn > 0f && spec.Period > 0f ? Mathf.Clamp01(Mathf.Repeat(now + offset, spec.Period) / spec.Warn) : 1f;
        }

        void Update()
        {
            RaidManager manager = RaidManager.Instance;
            Health player = manager != null && manager.State == RaidState.Running ? manager.Player : null;

            if (Time.time >= nextNear)
            {
                nextNear = Time.time + 0.4f;
                float distance = player != null ? HazardMath.Distance(area, radius, player.transform.position) : float.MaxValue;
                near = distance < WakeDistance;
                if (distance < HintDistance && SameFloor(player.transform.position))
                    Hint();
            }

            HazardPhase phase = PhaseNow();
            if (phase != Phase)
            {
                Phase = phase;
                if (phase == HazardPhase.Hot)
                    tickClock = 0f;
                if (near)
                    PhaseSound(phase);
                PhaseChanged?.Invoke(phase);
            }

            if (visual != null)
                visual.Show(near, phase, phase == HazardPhase.Warn ? WarnProgress() : 1f, powered);

            playerInside = player != null && !player.IsDead && Contains(player.transform.position) ? playerInside + Time.deltaTime : 0f;
            if (phase == HazardPhase.Hot && perSecond > 0f && manager != null && manager.State == RaidState.Running)
            {
                int ticks = HazardMath.Ticks(ref tickClock, Time.deltaTime);
                if (ticks > 0)
                    Burn(ticks * HazardMath.Tick, player);
            }
        }

        void Burn(float seconds, Health player)
        {
            var bodies = Health.Active;
            // backwards: a body that falls may leave the list
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || !Contains(body.transform.position))
                    continue;
                float exposure = body == player ? HazardMath.Exposure(kind, playerInside) : 1f;
                if (exposure <= 0f || (kind == IndustrialLayout.HazardKind.Gas && WearsGasMask(body)))
                    continue;
                Strike(body, HazardMath.Damage(perSecond, seconds, body.Team, spec.Permanent) * exposure);
            }
        }

        // One hit on a body, whatever side it is on. A hazard never takes the last bit of a boss: his fall has to be the
        // player's kill, or his quest and trophy would be lost.
        public bool Strike(Health body, float amount)
        {
            if (body == null || body.IsDead || amount <= 0f)
                return false;
            if (!CreditsPlayer && body.Current < amount * 3f && body.TryGetComponent(out RangedEnemy enemy) &&
                enemy.Definition != null && enemy.Definition.Rank == EnemyRank.Boss)
                return false;
            Team side = body.Team == Team.Enemy ? Team.Player : Team.Enemy;
            return body.TakeDamage(new DamageInfo(amount, side, body.transform.position, gameObject));
        }

        public bool Contains(Vector3 body) => HazardMath.Inside(area, radius, body) && SameFloor(body);

        bool SameFloor(Vector3 body) => Storeys.Same(GroundY + BodyMiddle, body.y);

        static bool WearsGasMask(Health body) =>
            body.TryGetComponent(out RangedEnemy enemy) && enemy.Definition != null && enemy.Definition.DisplayName == "Gasser";

        // The first time the player comes near a kind of hazard, a short word over it says what it is.
        void Hint()
        {
            string text = HintText(kind);
            int bit = 1 << (int)kind;
            if (text == null || (hinted & bit) != 0)
                return;
            hinted |= bit;
            BarkBubbles.Show(transform, 1.4f, text, HazardVisual.WarnColor(kind), true);
        }

        static string HintText(IndustrialLayout.HazardKind kind)
        {
            switch (kind)
            {
                case IndustrialLayout.HazardKind.SlagChannel: return "SLAG CHANNEL";
                case IndustrialLayout.HazardKind.FurnaceHeat: return "FURNACE HEAT";
                case IndustrialLayout.HazardKind.CastingLine: return "HOT CASTING";
                case IndustrialLayout.HazardKind.Transformer: return "HIGH VOLTAGE";
                case IndustrialLayout.HazardKind.Steam: return "STEAM";
                case IndustrialLayout.HazardKind.Gas: return "TOXIC GAS";
                case IndustrialLayout.HazardKind.Fire: return "BURNING OIL";
                default: return null;
            }
        }

        void PhaseSound(HazardPhase phase)
        {
            if (phase == HazardPhase.Idle)
                return;
            bool warn = phase == HazardPhase.Warn;
            switch (kind)
            {
                case IndustrialLayout.HazardKind.SlagChannel: Audio.Sfx.Play(warn ? "furnace_bell" : "slag_flow", transform.position); break;
                case IndustrialLayout.HazardKind.CastingLine: Audio.Sfx.Play(warn ? "metal_drip" : "slag_flow", transform.position, 0.7f); break;
                case IndustrialLayout.HazardKind.Transformer: Audio.Sfx.Play(warn ? "electric_crackle" : "electric_zap", transform.position); break;
                case IndustrialLayout.HazardKind.Steam: Audio.Sfx.Play(warn ? "steam_hiss" : "steam_burst", transform.position); break;
                case IndustrialLayout.HazardKind.Press: Audio.Sfx.Play(warn ? "press_horn" : "press_slam", transform.position); break;
            }
        }
    }
}
