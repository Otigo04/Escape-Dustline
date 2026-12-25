using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Machine Gunner sets his gun up (a cone shows where), holds the trigger for a while and turns only slowly with the
    // player: walk across, or get behind something. Afterwards the barrel is too hot, he stands there steaming and takes
    // more damage. He has no other weapon.
    public class MachineGunAbility : EnemyAbility, IDamageModifier
    {
        [SerializeField] WeaponDefinition gun;
        [SerializeField, Min(1f)] float range = 13f;
        [SerializeField, Range(5f, 90f)] float cone = 24f;
        [SerializeField, Min(0.1f)] float setUpSeconds = 1.1f;
        [SerializeField, Min(0.1f)] float fireSeconds = 3.2f;
        [SerializeField, Min(0.1f)] float hotSeconds = 2.8f;
        [SerializeField, Min(1f)] float hotFactor = 1.4f;

        const float NoiseEvery = 0.5f;

        SweepState sweep;
        GroundMark mark;
        ParticleSystem steam;
        float nextShot, nextNoise, wave;

        SweepState Sweep => sweep ??= new SweepState(setUpSeconds, fireSeconds, hotSeconds);

        public float DamageFactor(in DamageInfo info) => sweep != null && sweep.Step == SweepStep.Hot ? hotFactor : 1f;

        protected override bool Act(Health target, float distance, bool clearShot, float dt)
        {
            if (gun == null)
                return false;
            if (Sweep.Step == SweepStep.Ready)
            {
                if (distance > range * 0.9f || !clearShot || !AbilityFx.OnScreen(transform.position))
                    return false;
                Busy = true;
                Sweep.Begin();
                mark ??= Keep(GroundMark.Sector(AbilityFx.Danger, cone));
                Flash?.Flash(AbilityFx.Danger, setUpSeconds);
                AbilityFx.Shout(Self, "Keep your head down!", AbilityFx.Danger);
                Audio.Sfx.Play("reload_bolt", transform.position, 1f, 0.7f);
            }

            SweepStep before = Sweep.Step;
            Sweep.Tick(dt);
            switch (Sweep.Step)
            {
                case SweepStep.SetUp:
                    Hold(target.transform.position, 0.5f, dt);
                    mark.ShowSector(AbilityFx.GroundUnder(transform), transform.forward, range, Sweep.Progress);
                    break;
                case SweepStep.Fire:
                    Hold(target.transform.position, RaiderMath.SweepDegreesPerSecond / Mathf.Max(1f, Self.Definition.TurnSpeed), dt);
                    mark.ShowSector(AbilityFx.GroundUnder(transform), transform.forward, range, 1f);
                    Fire();
                    break;
                case SweepStep.Hot:
                    if (before != SweepStep.Hot)
                        Overheat();
                    Self.AbilityMove(Vector3.zero);
                    break;
                default:
                    Busy = false;
                    Cool();
                    break;
            }
            return true;
        }

        void Fire()
        {
            float now = Time.time;
            if (now < nextShot)
                return;
            nextShot = now + Mathf.Max(0.05f, gun.FireInterval);
            if (Self.Hazed())
                return;
            // the shots wander from edge to edge of the cone
            wave += 0.55f;
            Vector3 way = Quaternion.AngleAxis(Mathf.Sin(wave) * cone * 0.42f, Vector3.up) * transform.forward;
            Vector3 origin = Projectile.ClearMuzzle(transform.position, HandPosition + transform.forward * 0.5f);
            Projectile.Spawn(gun, Team.Enemy, origin, way, gameObject, EnemyTiers.For(Self.Tier).Damage, Self.Faction);
            CombatFx.Muzzle(origin, way, Team.Enemy, gun);
            if (now >= nextNoise)
            {
                nextNoise = now + NoiseEvery;
                NoiseBus.Emit(transform.position, NoiseBus.EnemyShot);
            }
        }

        void Overheat()
        {
            mark?.Hide();
            if (steam == null)
            {
                steam = AbilityFx.Puffs("Steam", transform, false, new Color(0.9f, 0.9f, 0.88f, 0.5f), 0.7f, 1f, 9f, 12);
                steam.transform.localPosition = new Vector3(0.1f, 0.6f, 0.6f);
                ParticleSystem.MainModule main = steam.main;
                main.startSpeed = 0.9f;
            }
            steam.Play();
            Audio.Sfx.Play("steam_hiss", transform.position, 0.7f, 1.4f);
        }

        void Cool()
        {
            if (steam != null)
                steam.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        // out of sight in the middle of it: the hot barrel still has to cool, also while nobody looks
        protected override void Interrupt()
        {
            if (sweep == null)
                return;
            bool wasHot = sweep.Step == SweepStep.Hot;
            sweep.Stop();
            if (sweep.Step == SweepStep.Hot && !wasHot && !Body.IsDead)
                Overheat();
            if (Body.IsDead)
                Cool();
        }

        protected override void Update()
        {
            base.Update();
            if (Fighting || sweep == null || sweep.Step != SweepStep.Hot)
                return;
            sweep.Tick(Time.deltaTime);
            if (sweep.Step == SweepStep.Ready)
                Cool();
        }
    }
}
