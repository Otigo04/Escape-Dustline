using System.Collections.Generic;
using Dustline.Audio;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Lampman: Osric Hale, lamp master of Hollow Mine. Every morning he gave out a lamp and a tag, every evening he
    // counted the tags. On the last day forty-one were missing; he went down to fetch them and is still counting. Light
    // bursts of his machine gun, the burning light of the great lamp, rock from the roof, and in between the times in which
    // he reloads or the lamp cools: then one can hurt him. Whatever is solid stops the light. At half his health comes
    // Eternal Death (LampmanBoss.Eternal.cs). What he does and when: LampmanPlan.
    public sealed partial class LampmanBoss : BossBase, IDamageModifier, IInvulnerable
    {
        [SerializeField] WeaponDefinition gun;
        // breaks out of the ground in Eternal Death
        [SerializeField] GameObject stone;
        // times the damage of the gun
        [SerializeField, Min(0f)] float bulletFactor = 1f;
        [SerializeField, Min(0f)] float beamDamage = 34f;
        [SerializeField, Min(0f)] float sweepDamage = 28f;
        [SerializeField, Min(0f)] float shellDamage = 28f;
        [SerializeField, Min(0f)] float slamDamage = 30f;

        // the light runs this high over the ground, so a low crate is no cover and a rock is
        const float LightHeight = 1.1f;
        const float FallSeconds = 0.45f, FallFrom = 14f;

        struct Shell
        {
            public GroundMark Mark;
            public LineRenderer Streak;
            public Vector3 At;
            public float Lands;
            public bool Falling;
        }

        readonly Shell[] shells = new Shell[LampmanMath.Shells];
        LampmanPlan plan;
        LampmanOutfit outfit;
        LampmanBeam beam;
        GroundMark cone, lane, ring, fan;
        LampmanAttack attack;
        Vector3 aim;
        float start, step, nextShot, hurtAgain, nextNoise;
        int shots, salvos, beams, called;
        bool burning, wasLeashed;

        public override BossKind Kind => BossKind.Lampman;
        protected override float[] PhaseAt => LampmanPlan.Phases;
        // his men come when Eternal Death is over: nobody shoots at a player who stands behind a stone
        protected override bool AnnouncesHelp => true;
        // the plan decides how long he breathes
        protected override float Rest => 0f;

        public bool IsQuiet => Busy && LampmanPlan.IsQuiet(attack);
        public bool IsInvulnerable => InEternalDeath;
        public float DamageFactor(in DamageInfo info) => Busy ? LampmanMath.FactorOf(attack) : 1f;

        protected override void Awake()
        {
            base.Awake();
            plan = new LampmanPlan(Random.Range(0, int.MaxValue));
            // without his clothes the fight is the same
            if (!TryGetComponent(out outfit))
                outfit = null;
            // he does not forget somebody behind a rock
            Self.Relentless = true;
            beam = new LampmanBeam(transform);
        }

        protected override bool Fight(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            if (FightEternal(dt))
                return true;
            if (MayAttack)
                Begin(plan.Next(now, distance, clearShot), target);
            if (!Busy)
                return false;

            float age = now - start;
            switch (attack)
            {
                case LampmanAttack.Guns: Guns(target, dt); break;
                case LampmanAttack.Beam: Beam(target, dt); break;
                case LampmanAttack.Sweep: Sweep(target, age, dt); break;
                case LampmanAttack.Barrage: Barrage(target, age, dt); break;
                case LampmanAttack.Slam: Slam(target, age, dt); break;
                default: Quiet(age, dt); break;
            }
            return true;
        }

        void Begin(LampmanAttack next, Health target)
        {
            if (next == LampmanAttack.None)
                return;
            attack = next;
            start = step = Time.time;
            shots = salvos = beams = called = 0;
            hurtAgain = 0f;
            burning = false;
            aim = DirectionTo(target.transform.position);
            switch (next)
            {
                case LampmanAttack.Guns:
                    AttackStarts("NAME AND NUMBER!", AbilityFx.Danger, LampmanMath.GunWarn);
                    Sound("reload_bolt", 0.7f);
                    break;
                case LampmanAttack.Reload:
                    AttackStarts("Wait. Next page.", AbilityFx.Current, 0.3f);
                    Show(BossMove.Stun);
                    Sound("reload_bolt", 0.55f);
                    break;
                case LampmanAttack.Beam:
                    AttackStarts("LET ME SEE YOUR TAG!", AbilityFx.Danger, LampmanMath.BeamWarn);
                    outfit?.Show(LampmanOutfit.Lamp.Red);
                    Show(BossMove.Warn);
                    Sound("charge_beep", 0.6f);
                    break;
                case LampmanAttack.Sweep:
                    AttackStarts("ROLL CALL! NOBODY MOVES!", AbilityFx.Danger, LampmanMath.SweepWarn);
                    outfit?.Show(LampmanOutfit.Lamp.Red);
                    Show(BossMove.Warn);
                    Sound("charge_beep", 0.5f);
                    break;
                case LampmanAttack.Barrage:
                    AttackStarts("THE ROOF COUNTS TOO!", AbilityFx.Heat, LampmanMath.BarrageCall);
                    Show(BossMove.Crane);
                    Sound("rock_crack", 0.7f);
                    break;
                case LampmanAttack.Slam:
                    AttackStarts("STAND IN LINE!", AbilityFx.Danger, LampmanMath.SlamWarn);
                    Show(BossMove.Crane);
                    break;
                case LampmanAttack.Cool:
                    AttackStarts("Too hot... let it breathe...", AbilityFx.Current, 0.3f);
                    outfit?.Show(LampmanOutfit.Lamp.Dark);
                    outfit?.Steam(true);
                    Show(BossMove.Stun);
                    Sound("steam_hiss", 0.8f);
                    break;
            }
        }

        void Through()
        {
            plan.Done(attack, Time.time);
            AttackEnds();
        }

        // ----- the gun -----

        // Three salvos. Before each the cone follows, then it lies still: whoever steps out of it is not hit.
        void Guns(Health target, float dt)
        {
            float age = Time.time - step, warn = salvos == 0 ? LampmanMath.GunWarn : LampmanMath.GunAgain;
            cone ??= Keep(GroundMark.Sector(AbilityFx.Danger, LampmanMath.GunCone));
            if (age < warn - LampmanMath.GunLock)
                aim = DirectionTo(target.transform.position);
            Hold(transform.position + aim, 2f, dt);
            cone.ShowSector(AbilityFx.GroundUnder(transform), aim, LampmanMath.GunRange * 0.8f, age / warn);
            if (age < warn)
                return;
            if (shots == 0)
                Show(BossMove.Shot);
            if (shots < LampmanMath.Shots && age >= warn + shots * LampmanMath.ShotEvery)
            {
                Fire(shots, target);
                shots++;
            }
            if (age < warn + LampmanMath.SalvoSeconds)
                return;
            shots = 0;
            step = Time.time;
            if (++salvos >= LampmanMath.Salvos)
                Through();
        }

        void Fire(int i, Health target)
        {
            if (gun == null)
                return;
            // to and fro inside the cone
            float side = Mathf.PingPong(i * 2f, 5f) / 5f * 2f - 1f;
            Vector3 way = LampmanMath.Turned(aim, side * LampmanMath.GunCone * 0.42f);
            Vector3 off = target.transform.position - transform.position;
            off.y = 0f;
            (Vector3 barrel, Vector3 to) = LampmanMath.GunShot(outfit != null ? outfit.Muzzle : HandPosition, AbilityFx.GroundUnder(transform), way, off.magnitude);
            Vector3 origin = Projectile.ClearMuzzle(transform.position, barrel);
            Projectile.Spawn(gun, Team.Enemy, origin, to, gameObject, bulletFactor, Self.Faction);
            CombatFx.Muzzle(origin, to, Team.Enemy, gun);
            if (Time.time < nextNoise)
                return;
            nextNoise = Time.time + 0.5f;
            NoiseBus.Emit(transform.position, NoiseBus.EnemyShot);
        }

        // ----- quiet -----

        void Quiet(float age, float dt)
        {
            Hold(transform.position, 0f, dt);
            if (age >= LampmanMath.Busy(attack))
                Through();
        }

        // ----- the light -----

        // The line, then the light. It ends at whatever is solid.
        void Beam(Health target, float dt)
        {
            float age = Time.time - step, warn = beams == 0 ? LampmanMath.BeamWarn : LampmanMath.BeamAgain;
            if (!burning && age < warn - LampmanMath.BeamLock)
                aim = DirectionTo(target.transform.position);
            Hold(transform.position + aim, 3f, dt);
            float free = Reach(aim);
            Lane().ShowLane(AbilityFx.GroundUnder(transform), aim, LampmanMath.BeamHalf * 2f, free, age / warn);
            if (age < warn)
            {
                beam.Aim(Lens, End(aim, free), age / warn);
                return;
            }
            if (!burning)
            {
                burning = true;
                hurtAgain = 0f;
                Ignite(0.35f);
            }
            beam.Burn(Lens, End(aim, free), LampmanMath.BeamHalf * 1.7f);
            Scorch(aim, free, LampmanMath.BeamHalf, beamDamage, LampmanMath.BeamStands * 2f);
            if (age < warn + LampmanMath.BeamStands)
                return;
            burning = false;
            beam.Off();
            step = Time.time;
            if (++beams >= LampmanMath.Beams)
                Through();
        }

        // From one side of the player to the other, slower than he walks while he is not far away.
        void Sweep(Health target, float age, float dt)
        {
            float gone = age - LampmanMath.SweepWarn;
            // the direction is fixed from the start: it goes where it was shown
            Vector3 way = LampmanMath.Turned(aim, LampmanMath.SweepAngle(gone));
            Hold(transform.position + way, 3f, dt);
            float free = Reach(way);
            Vector3 ground = AbilityFx.GroundUnder(transform);
            fan ??= Keep(GroundMark.Sector(AbilityFx.Heat, LampmanMath.SweepDegrees));
            Lane().ShowLane(ground, way, LampmanMath.BeamHalf * 2f, free, Mathf.Clamp01(age / LampmanMath.SweepWarn));
            if (gone < 0f)
            {
                fan.ShowSector(ground, aim, 12f, 0f);
                beam.Aim(Lens, End(way, free), age / LampmanMath.SweepWarn);
                return;
            }
            fan.Hide();
            if (!burning)
            {
                burning = true;
                Ignite(0.25f);
            }
            beam.Burn(Lens, End(way, free), LampmanMath.BeamHalf * 1.5f);
            Scorch(way, free, LampmanMath.BeamHalf, sweepDamage, LampmanMath.SweepHurtsAgain);
            if (gone >= LampmanMath.SweepSeconds)
                Through();
        }

        void Ignite(float shake)
        {
            CombatFx.Shake(shake, 0.15f);
            CombatFx.PlaySound(FxSynth.Sound.Explosion, transform.position, 0.6f, 1.7f);
            NoiseBus.Emit(transform.position, NoiseBus.EnemyShot);
        }

        Vector3 Lens => outfit != null ? outfit.Lens : HandPosition;

        Vector3 Eye
        {
            get
            {
                Vector3 p = AbilityFx.GroundUnder(transform);
                p.y += LightHeight;
                return p;
            }
        }

        // How far the light gets before something solid stops it.
        float Reach(Vector3 way) => AbilityFx.FreeWay(Eye, way, LampmanMath.BeamLength, 0.12f);

        Vector3 End(Vector3 way, float free) => Eye + way * free;

        // Burns everybody in the light, his own men too, each one only now and then.
        void Scorch(Vector3 way, float free, float half, float damage, float every)
        {
            if (Time.time < hurtAgain)
                return;
            Vector3 eye = Eye;
            bool hit = false;
            for (int i = Health.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Health.Active.Count)
                    continue;
                Health victim = Health.Active[i];
                if (victim != Body && !victim.IsDead && BossMath.InLane(eye, way, victim.transform.position, free, half) && Burn(victim, eye, damage))
                    hit = true;
            }
            if (hit)
                hurtAgain = Time.time + every;
        }

        bool Burn(Health victim, Vector3 from, float damage)
        {
            if (!Storeys.Same(victim.transform.position.y, from.y))
                return false;
            // a team never hurts itself, so the light counts as the other side; the source says that it was not the player
            Team side = victim.Team == Team.Enemy ? Team.Player : Team.Enemy;
            return victim.TakeDamage(new DamageInfo(damage, side, victim.transform.position, gameObject));
        }

        GroundMark Lane() => lane ??= Keep(GroundMark.Lane(AbilityFx.Danger));

        // ----- from above -----

        void Barrage(Health target, float age, float dt)
        {
            Hold(target.transform.position, 0.5f, dt);
            while (called < LampmanMath.Shells && age >= LampmanMath.BarrageCall + called * LampmanMath.ShellEvery)
            {
                if (called == 0)
                {
                    CombatFx.Shake(0.35f, 0.15f);
                    Sound("rubble_fall", 0.8f);
                }
                Call(called++, target);
            }
            if (age >= LampmanMath.Busy(LampmanAttack.Barrage))
                Through();
        }

        void Call(int i, Health target)
        {
            Vector3 player = AbilityFx.GroundUnder(target.transform);
            Vector3 at = LampmanMath.Shell(i, player, Random.value, Random.value);
            // the ones round him only where there is ground
            if (i % 2 != 0 && !Storeys.Sample(at + Vector3.up * 0.1f, player.y, 1f, out at))
                return;
            shells[i].At = at;
            shells[i].Lands = Time.time + LampmanMath.ShellWarn;
            shells[i].Falling = true;
            shells[i].Mark ??= GroundMark.Disc(AbilityFx.Heat);
            if (shells[i].Streak == null)
                shells[i].Streak = AbilityFx.Line("Falling Rock", transform, AbilityFx.Heat, 0.4f, 2);
        }

        // What he called down falls while he goes on.
        void Fall()
        {
            for (int i = 0; i < shells.Length; i++)
            {
                if (!shells[i].Falling)
                    continue;
                float left = shells[i].Lands - Time.time;
                shells[i].Mark.ShowDisc(shells[i].At, LampmanMath.ShellRadius, 1f - left / LampmanMath.ShellWarn);
                if (left < FallSeconds)
                {
                    Vector3 rock = shells[i].At + Vector3.up * (FallFrom * Mathf.Max(0f, left) / FallSeconds);
                    shells[i].Streak.SetPosition(0, rock);
                    shells[i].Streak.SetPosition(1, rock + Vector3.up * 2.2f);
                    shells[i].Streak.enabled = true;
                }
                if (left > 0f)
                    continue;
                Drop(ref shells[i]);
                AbilityFx.HurtCircle(shells[i].At, LampmanMath.ShellRadius, shellDamage, gameObject, Self.Faction, 6f);
                CombatFx.Explosion(shells[i].At + Vector3.up * 0.2f, LampmanMath.ShellRadius);
                CombatFx.Shatter(shells[i].At, DestructibleKind.Sandbag, new Color(0.29f, 0.25f, 0.28f), 1f);
                CombatFx.Shake(0.25f, 0.1f);
            }
        }

        static void Drop(ref Shell shell)
        {
            shell.Falling = false;
            shell.Mark?.Hide();
            if (shell.Streak != null)
                shell.Streak.enabled = false;
        }

        void DropAll()
        {
            for (int i = 0; i < shells.Length; i++)
                Drop(ref shells[i]);
        }

        // ----- the box on the ground -----

        void Slam(Health target, float age, float dt)
        {
            Vector3 ground = AbilityFx.GroundUnder(transform);
            Hold(target.transform.position, age < LampmanMath.SlamWarn ? 0.6f : 0f, dt);
            if (!burning)
            {
                ring ??= Keep(GroundMark.Disc(AbilityFx.Danger));
                ring.ShowDisc(ground, LampmanMath.SlamRadius, age / LampmanMath.SlamWarn);
                if (age < LampmanMath.SlamWarn)
                    return;
                burning = true;
                ring.Hide();
                AbilityFx.HurtCircle(ground, LampmanMath.SlamRadius, slamDamage, gameObject, Self.Faction, 10f);
                CombatFx.Shatter(ground, DestructibleKind.Sandbag, new Color(0.42f, 0.35f, 0.3f), 2f);
                CombatFx.PlaySound(FxSynth.Sound.Explosion, ground, 0.7f, 0.9f);
                CombatFx.Shake(0.45f, 0.25f);
            }
            if (age >= LampmanMath.Busy(LampmanAttack.Slam))
                Through();
        }

        // ----- always -----

        protected override void Update()
        {
            base.Update();
            if (Body.IsDead)
                return;
            Fall();
            TickEternal(Time.deltaTime);
            if (Leashed == wasLeashed)
                return;
            wasLeashed = Leashed;
            if (!Leashed)
                return;
            // the player is gone: nothing comes down behind him, and the next fight begins from the start
            if (Busy)
                Break();
            DropAll();
            plan.Reset();
        }

        // Also after every attack that ran to its end.
        protected override void Interrupt()
        {
            base.Interrupt();
            burning = false;
            beam?.Off();
            outfit?.Steam(false);
            outfit?.Show(LampmanOutfit.Lamp.Lit);
            attack = LampmanAttack.None;
        }

        protected override void Dead()
        {
            StopEternal(false);
            DropAll();
            outfit?.Show(LampmanOutfit.Lamp.Dark);
            AbilityFx.Shout(Self, "Forty-two. All up.", AbilityFx.Order);
        }

        void OnDisable() => StopEternal(true);

        protected override void OnDestroy()
        {
            StopEternal(true);
            foreach (Shell shell in shells)
                shell.Mark?.Destroy();
            base.OnDestroy();
        }

        void Sound(string id, float pitch, float volume = 1f) => Sfx.Play(id, transform.position, volume, pitch);
    }
}
