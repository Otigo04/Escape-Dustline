using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Loot;
using Dustline.Profile;
using UnityEngine;
using WarnMark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // The driverless combine: starts at the side of the Golden Sea that is away from the player, mows a lane through it and
    // loses crates on the way. Its header kills whoever stands in the red lane before it. It can be blown up; at the other
    // side it stops and stays.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class CombineRun : MonoBehaviour, IKillCreditRelay
    {
        public const float WarnSeconds = 5f;
        public const float Speed = 3.2f * Dustline.World.Pace.Walk;
        public const float CutWidth = 5f;
        public const float MaxHealth = 700f;
        const float HeaderDamage = 400f;
        // the header before the middle of the machine
        const float HeaderFrom = 2.4f, HeaderTo = 4.6f, HeaderHalf = CutWidth * 0.5f, BodyHalf = 1.9f;
        const float DangerLength = 7f;
        // over the tips of the wheat, or nobody would see it
        const float MarkHeight = 1.55f;
        const float FromX = -29f, ToX = 29f;
        // between the old wreck and the crop circle, and behind the scarecrows
        static readonly float[] Lanes = { -5.5f, 32f };
        static readonly float[] LootAt = { 0.35f, 0.72f };

        static readonly Collider[] found = new Collider[24];

        EventLoot loot;
        Health health;
        HazardZone striker;
        Transform reel, wheelL, wheelR, wheelRearL, wheelRearR;
        readonly List<Renderer> lamps = new List<Renderer>();
        Light beam;
        WarnMark mark;
        Vector3 from, way;
        float length, driven;
        float started, tickClock, nextSound;
        int dropped;
        bool driving, wrecked;

        public bool CreditsPlayer { get; private set; }
        public Health Creditor { get; private set; }
        public bool Driving => driving;
        public Vector3 Middle => from + way * (length * 0.5f);

        public static float Seconds => WarnSeconds + (ToX - FromX) / Speed + 1f;

        public static CombineRun Create(EventLoot eventLoot, Vector3 player, int seed)
        {
            float lane = PickLane(seed);
            bool fromWest = player.x > 0f;
            var way = new Vector3(fromWest ? 1f : -1f, 0f, 0f);
            var go = new GameObject("Runaway Combine");
            go.transform.SetPositionAndRotation(new Vector3(fromWest ? FromX : ToX, 0f, lane), Quaternion.LookRotation(way));
            var run = go.AddComponent<CombineRun>();
            run.loot = eventLoot;
            run.from = go.transform.position;
            run.way = way;
            run.length = ToX - FromX;
            run.Build();
            return run;
        }

        // The lane with the least standing in it.
        static float PickLane(int seed)
        {
            int start = new System.Random(seed).Next(Lanes.Length);
            float best = Lanes[start];
            int least = int.MaxValue;
            for (int i = 0; i < Lanes.Length; i++)
            {
                float lane = Lanes[(start + i) % Lanes.Length];
                int count = Physics.OverlapBoxNonAlloc(new Vector3(0f, 1.3f, lane), new Vector3((ToX - FromX) * 0.5f + 4f, 0.9f, HeaderHalf), found, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                int things = 0;
                for (int k = 0; k < count; k++)
                    if (found[k].GetComponentInParent<Health>() == null)
                        things++;
                if (things >= least)
                    continue;
                least = things;
                best = lane;
            }
            return best;
        }

        void Build()
        {
            started = Time.time;
            HarvestContent content = HarvestContent.Load();
            if (content != null && content.combine != null)
            {
                Transform model = Instantiate(content.combine, transform).transform;
                model.localPosition = Vector3.zero;
                HazardParts.DropColliders(model);
                foreach (Renderer part in model.GetComponentsInChildren<Renderer>(true))
                {
                    part.renderingLayerMask |= NightFill.FillLayer;
                    if (part.name.StartsWith("COL_", System.StringComparison.Ordinal))
                        part.enabled = false;
                }
                reel = HazardParts.Find(model, "Anim_Reel");
                wheelL = HazardParts.Find(model, "Anim_WheelL");
                wheelR = HazardParts.Find(model, "Anim_WheelR");
                wheelRearL = HazardParts.Find(model, "Anim_WheelRearL");
                wheelRearR = HazardParts.Find(model, "Anim_WheelRearR");
            }
            else
            {
                Color paint = new Color(0.31f, 0.5f, 0.59f);
                HazardParts.Box(transform, "Body", new Vector3(0f, 1.9f, -0.8f), new Vector3(2.8f, 2.2f, 5.4f), paint);
                HazardParts.Box(transform, "Cab", new Vector3(0f, 3.4f, 1f), new Vector3(1.8f, 1.2f, 1.6f), HazardParts.Dark);
                HazardParts.Box(transform, "Header", new Vector3(0f, 0.5f, 3f), new Vector3(5.2f, 0.7f, 1.2f), HazardParts.Rust);
                reel = HazardParts.Box(transform, "Reel", new Vector3(0f, 0.9f, 3.7f), new Vector3(5f, 0.8f, 0.8f), HazardParts.Red).transform;
                wheelL = HazardParts.Box(transform, "Wheel L", new Vector3(-1.6f, 0.8f, 0.8f), new Vector3(0.5f, 1.3f, 1.3f), HazardParts.Dark).transform;
                wheelR = HazardParts.Box(transform, "Wheel R", new Vector3(1.6f, 0.8f, 0.8f), new Vector3(0.5f, 1.3f, 1.3f), HazardParts.Dark).transform;
            }
            Color shine = new Color(1f, 0.93f, 0.7f);
            lamps.Add(HazardParts.Box(transform, "Lamp L", new Vector3(-0.8f, 2.6f, 2f), new Vector3(0.3f, 0.2f, 0.12f), shine, true));
            lamps.Add(HazardParts.Box(transform, "Lamp R", new Vector3(0.8f, 2.6f, 2f), new Vector3(0.3f, 0.2f, 0.12f), shine, true));
            if (GraphicsApplier.Knobs.EffectLights != EffectLights.None)
            {
                beam = new GameObject("Headlight").AddComponent<Light>();
                beam.transform.SetParent(transform, false);
                beam.transform.localPosition = new Vector3(0f, 2.8f, 2.2f);
                beam.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
                beam.type = LightType.Spot;
                beam.range = 14f;
                beam.spotAngle = 65f;
                beam.intensity = 10f;
                beam.color = shine;
                beam.shadows = LightShadows.None;
            }

            var box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 1.7f, -0.6f);
            box.size = new Vector3(3f, 3.2f, 5.6f);
            var mass = gameObject.AddComponent<Rigidbody>();
            mass.isKinematic = true;

            health = gameObject.AddComponent<Health>();
            health.Configure(Team.Enemy, MaxHealth);
            health.Damaged += OnDamaged;
            health.Died += OnDied;
            gameObject.AddComponent<EnemyHealthBar>().Height = 4.6f;

            var hand = new GameObject("Header");
            hand.transform.SetParent(transform, false);
            striker = hand.AddComponent<HazardZone>();
            mark = WarnMark.Lane(AbilityFx.Danger);
            driving = true;
        }

        void OnDestroy() => mark?.Destroy();

        void OnDamaged(Health source, DamageInfo info)
        {
            CreditsPlayer = KillCredit.IsPlayerKill(info);
            Creditor = KillCredit.Killer(info);
        }

        void Update()
        {
            if (!driving)
                return;
            RaidManager manager = RaidManager.Instance;
            if (manager != null && manager.State != RaidState.Running)
            {
                mark.Hide();
                return;
            }

            float t = Time.time - started;
            if (Time.time >= nextSound)
            {
                nextSound = Time.time + 1.4f;
                Audio.Sfx.Play(t < WarnSeconds ? "combine_start" : "combine_engine", transform.position);
            }
            if (t < WarnSeconds)
            {
                // the whole lane it is going to take
                mark.ShowLane(from + Vector3.up * MarkHeight, way, CutWidth, length + HeaderTo, t / WarnSeconds);
                Spin(t / WarnSeconds);
                return;
            }

            float step = Mathf.Min(Speed * Time.deltaTime, length - driven);
            driven += step;
            Vector3 before = transform.position;
            transform.position = from + way * driven;
            Spin(1f);
            Wheat.CutStrip(before + way * (HeaderTo - CutWidth * 0.5f), transform.position + way * (HeaderTo - CutWidth * 0.5f), CutWidth);
            float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 14f);
            mark.ShowLane(transform.position + way * HeaderFrom + Vector3.up * MarkHeight, way, CutWidth, DangerLength, pulse);

            int ticks = HazardMath.Ticks(ref tickClock, Time.deltaTime);
            if (ticks > 0)
                Mow();
            if (dropped < LootAt.Length && driven >= length * LootAt[dropped])
                DropCrate();
            if (driven >= length)
                Park();
        }

        void Spin(float pace)
        {
            float turn = 260f * pace * Time.deltaTime;
            if (reel != null)
                reel.Rotate(transform.right, turn, Space.World);
            if (Time.time - started < WarnSeconds)
                return;
            Roll(wheelL, turn * 0.6f);
            Roll(wheelR, turn * 0.6f);
            Roll(wheelRearL, turn * 0.6f);
            Roll(wheelRearR, turn * 0.6f);
        }

        void Roll(Transform wheel, float degrees)
        {
            if (wheel != null)
                wheel.Rotate(transform.right, degrees, Space.World);
        }

        // Before the header: dead. Beside the wheels: pushed out of the way.
        void Mow()
        {
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body == health || body.IsDead || body.transform.position.y > 2.6f)
                    continue;
                Vector3 local = body.transform.position - transform.position;
                float ahead = Vector3.Dot(local, way), side = Vector3.Dot(local, transform.right);
                if (ahead > HeaderFrom && ahead < HeaderTo && Mathf.Abs(side) < HeaderHalf)
                    striker.Strike(body, HeaderDamage);
                else if (ahead > -3.8f && ahead <= HeaderFrom && Mathf.Abs(side) < BodyHalf)
                    KnockbackReceiver.Throw(body.gameObject, transform.right * (side < 0f ? -7f : 7f));
            }
        }

        void DropCrate()
        {
            dropped++;
            Vector3 at = transform.position - way * 6f;
            if (loot.Make(EventLoot.Crate, at, Quaternion.LookRotation(-way), null) == null)
                return;
            CombatFx.DodgeStarted(at + Vector3.up * 0.1f, way);
            Audio.Sfx.Play("crate_drop", at);
        }

        void Park()
        {
            driving = false;
            mark.Hide();
            LampsOff();
            Audio.Sfx.Play("combine_stop", transform.position);
        }

        void LampsOff()
        {
            foreach (Renderer lamp in lamps)
                lamp.enabled = false;
            if (beam != null)
                beam.enabled = false;
        }

        void OnDied(Health source)
        {
            if (wrecked)
                return;
            wrecked = true;
            driving = false;
            mark.Hide();
            LampsOff();
            Vector3 at = transform.position;
            Blast.Explode(at, 70f, 5f, gameObject, health);
            CombatFx.BigExplosion(at + Vector3.up * 0.4f, 5f, true);
            // the blast flattens a ring around it, what stands beyond catches fire
            Wheat.Ignite(at + new Vector3(Wheat.WindDirection.x, 0f, Wheat.WindDirection.y) * 4.5f, 1.5f, 24);
            loot.Make(EventLoot.Weapons, at - way * 5f, Quaternion.LookRotation(-way), null);

            // burned out: dark, and it smokes
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", new Color(0.13f, 0.11f, 0.1f));
            foreach (Renderer part in GetComponentsInChildren<Renderer>())
                if (!(part is ParticleSystemRenderer))
                    part.SetPropertyBlock(block);
            FxAssets fx = FxAssets.Load();
            if (fx != null)
                AmbientParticles.Create(transform, "Wreck Smoke", at + Vector3.up * 2.6f, 5f, 3f, 1.7f, 1.4f, new Color(0.12f, 0.11f, 0.1f, 0.5f), new Vector3(1.6f, 0.3f, 2.4f), fx.smoke, Wheat.WindDirection * 0.8f);
        }
    }
}
