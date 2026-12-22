using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Profile;
using UnityEngine;

namespace Dustline.Raid
{
    // The fire in the crop: moves it on in fixed steps, hurts who stands in it and shows flames and smoke near the
    // player. The flames of the whole field are two particle systems.
    public sealed class CropFire
    {
        public const float PerSecond = 9f;
        const float ShowWithin = 17f;

        readonly CropGrid grid;
        readonly HazardZone striker;
        readonly ParticleSystem flames, smoke;
        readonly List<Vector2> burnedDown = new List<Vector2>(16);
        float stepClock, tickClock, flameClock;
        float nextSound;

        public bool Burning => grid.Burning.Count > 0;

        public CropFire(CropGrid crop, Transform owner)
        {
            grid = crop;
            // never set up, so it only lends its rule for hits (bosses, kill credit)
            var hand = new GameObject("Crop Fire");
            hand.transform.SetParent(owner, false);
            striker = hand.AddComponent<HazardZone>();
            FxAssets fx = FxAssets.Load();
            if (fx == null)
                return;
            Vector2 wind = Wheat.WindDirection;
            flames = Limit(AmbientParticles.Create(hand.transform, "Flames", Vector3.zero, 0f, 0.8f, 2.4f, 1.1f, new Color(1f, 0.46f, 0.12f, 0.85f), Vector3.one, fx.glow, wind * 0.9f), 150);
            smoke = Limit(AmbientParticles.Create(hand.transform, "Smoke", Vector3.zero, 0f, 2.8f, 2.1f, 1.7f, new Color(0.14f, 0.12f, 0.1f, 0.4f), Vector3.one, fx.smoke, wind * 1.8f), 60);
        }

        static ParticleSystem Limit(ParticleSystem system, int most)
        {
            ParticleSystem.MainModule main = system.main;
            main.maxParticles = most;
            return system;
        }

        public void Tick(float dt, Health player)
        {
            if (!Burning)
            {
                stepClock = tickClock = 0f;
                return;
            }
            // two steps at most, a hitch does not make the fire jump
            stepClock = Mathf.Min(stepClock + dt, CropGrid.StepSeconds * 2f);
            if (stepClock >= CropGrid.StepSeconds)
            {
                stepClock -= CropGrid.StepSeconds;
                Wheat.StepFire(burnedDown);
            }
            int ticks = HazardMath.Ticks(ref tickClock, dt);
            if (ticks > 0)
                Hurt(ticks * HazardMath.Tick);
            if (player != null && Burning)
                Show(dt, player.transform.position);
        }

        void Hurt(float seconds)
        {
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || !Wheat.IsBurning(body.transform.position))
                    continue;
                // the Reaper lights fields himself
                if (body.TryGetComponent(out RangedEnemy enemy) && enemy.Definition != null && enemy.Definition.Rank == EnemyRank.Boss)
                    continue;
                striker.Strike(body, HazardMath.Damage(PerSecond, seconds, body.Team, true));
            }
        }

        void Show(float dt, Vector3 player)
        {
            if (flames == null)
                return;
            IReadOnlyList<int> cells = grid.Burning;
            flameClock += dt * Mathf.Min(300f, cells.Count * 3f) * GraphicsApplier.Knobs.ParticleDensity;
            int tries = Mathf.Min(16, (int)flameClock);
            flameClock = Mathf.Min(1f, flameClock - tries);
            for (int i = 0; i < tries; i++)
            {
                Vector2 at = grid.PlaceOf(cells[Random.Range(0, cells.Count)]);
                float dx = at.x - player.x, dz = at.y - player.z;
                if (dx * dx + dz * dz > ShowWithin * ShowWithin)
                    continue;
                var emit = new ParticleSystem.EmitParams { position = new Vector3(at.x, Random.Range(0.4f, 1.2f), at.y) };
                flames.Emit(emit, 1);
                if (Random.value < 0.22f)
                {
                    emit.position += Vector3.up * 1.2f;
                    smoke.Emit(emit, 1);
                }
                if (Time.time >= nextSound)
                {
                    nextSound = Time.time + 1.6f;
                    Audio.Sfx.Play("field_fire", new Vector3(at.x, 1f, at.y), 0.8f);
                }
            }
        }
    }
}
