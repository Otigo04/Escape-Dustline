using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Profile;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Fx
{
    // The one object behind CombatFx (created on first use, survives scene changes). Owns the shared particle systems, the light
    // pool, the damage numbers, the camera shake and the hit stop. Sound goes to Dustline.Audio (AudioService / Sfx).
    internal sealed class FxHost : MonoBehaviour
    {
        // Pooled effect lights. EffectLightCap decides how many may burn at once (graphics level: 0, 1 or 2).
        const int LightCount = 2;
        const int NumberCount = 14;

        static readonly Color PlayerHot = new Color(1f, 0.68f, 0.22f);
        static readonly Color EnemyHot = new Color(1f, 0.28f, 0.14f);

        public readonly ShakeModel Shake = new ShakeModel();
        readonly HitStopModel stop = new HitStopModel();

        FxAssets assets;
        ParticleSystem flash, glow, sparks, smoke, ring, casings, debris, scorch, cloud;

        struct LightSlot { public Light light; public float age, duration, peak; }
        readonly LightSlot[] lights = new LightSlot[LightCount];
        readonly EffectLightCap lightCap = new EffectLightCap(LightCount);

        // one red light for the enemy that winds up a shot (High only); other telegraphs show only their glow
        Light telegraphLight;
        TelegraphState telegraphOwner;

        class FloatingNumber { public TextMesh text; public Transform t; public Vector3 velocity; public float age, life, baseScale; public Color color; }
        readonly List<FloatingNumber> numbers = new List<FloatingNumber>();
        int nextNumber;
        Font font;


        class TelegraphState { public Transform muzzle; public float start, end; }
        readonly List<TelegraphState> telegraphs = new List<TelegraphState>();

        Vector3 savedPosition;
        Quaternion savedRotation;
        float savedSize;
        bool applied;


        public static FxHost Create()
        {
            var go = new GameObject("Combat FX");
            DontDestroyOnLoad(go);
            return go.AddComponent<FxHost>();
        }

        // ---------- Setup ----------

        void Awake()
        {
            assets = FxAssets.Load();
            font = Dustline.UI.GameFont.Legacy;

            if (assets != null)
                BuildParticles();
            BuildScreenLayer();

            for (int i = 0; i < LightCount; i++)
                lights[i].light = MakeLight("FX Light " + i);
            telegraphLight = MakeLight("Telegraph Light");
            telegraphLight.color = new Color(1f, 0.2f, 0.1f);
            telegraphLight.range = 4f;

            OnGraphicsChanged();
            GraphicsApplier.Changed += OnGraphicsChanged;
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            RenderPipelineManager.endCameraRendering += OnEndCamera;
        }

        // A cheap point light: no shadows, no cookie, off until used.
        Light MakeLight(string objectName)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.shadows = LightShadows.None;
            l.enabled = false;
            return l;
        }

        GraphicsKnobs Knobs => GraphicsApplier.Knobs;

        // Count of sparks, smoke puffs ... at the current graphics level.
        int Count(int n) => GraphicsLevels.Scale(n, Knobs.ParticleDensity);

        void OnGraphicsChanged()
        {
            lightCap.Max = Knobs.MaxEffectLights;
            for (int i = lightCap.Max; i < LightCount; i++)
                if (lights[i].light != null)
                    lights[i].light.enabled = false;
            if (!Knobs.TelegraphLight && telegraphLight != null)
            {
                telegraphLight.enabled = false;
                telegraphOwner = null;
            }
        }

        void OnDestroy()
        {
            GraphicsApplier.Changed -= OnGraphicsChanged;
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            ReleaseHitStop();
        }

        void BuildParticles()
        {
            flash = MakeSystem("Flash", assets.star, ParticleSystemRenderMode.Billboard, 40, 0f);
            Fade(flash, 0.2f);
            Shrink(flash, 1f, 0.35f);

            glow = MakeSystem("Glow", assets.glow, ParticleSystemRenderMode.Billboard, 120, 0f);
            Fade(glow, 0f);
            Shrink(glow, 0.7f, 1.4f);

            sparks = MakeSystem("Sparks", assets.spark, ParticleSystemRenderMode.Stretch, 400, 2.6f);
            ParticleSystemRenderer sr = sparks.GetComponent<ParticleSystemRenderer>();
            sr.lengthScale = 3.2f;
            sr.velocityScale = 0.035f;
            Fade(sparks, 0.35f);
            Shrink(sparks, 1f, 0.3f);

            smoke = MakeSystem("Smoke", assets.smoke, ParticleSystemRenderMode.Billboard, 200, -0.03f);
            Fade(smoke, 0.1f);
            Shrink(smoke, 0.45f, 1.6f);
            ParticleSystem.LimitVelocityOverLifetimeModule drag = smoke.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.dampen = 0.08f;
            drag.limit = 0.2f;

            ring = MakeSystem("Ring", assets.ring, ParticleSystemRenderMode.HorizontalBillboard, 60, 0f);
            Fade(ring, 0f);
            Shrink(ring, 0.25f, 1f);

            // scorch marks: flat dark spots on the ground that stay for a while and fade away slowly
            scorch = MakeSystem("Scorch", assets.smoke, ParticleSystemRenderMode.HorizontalBillboard, 220, 0f);
            Fade(scorch, 0.7f);
            Shrink(scorch, 1f, 1f);

            // smoke grenades: few, big and soft, so a cloud costs little fill rate (about 22 puffs alive in one)
            cloud = MakeSystem("Cloud", assets.smoke, ParticleSystemRenderMode.Billboard, 72, 0f);
            Swell(cloud);
            Shrink(cloud, 0.55f, 1.15f);

            casings = MakeSystem("Casings", assets.solid, ParticleSystemRenderMode.Mesh, 80, 3.2f);
            ConfigureMeshParticles(casings, 3f);
            debris = MakeSystem("Debris", assets.solid, ParticleSystemRenderMode.Mesh, 160, 4.5f);
            ConfigureMeshParticles(debris, 1.4f);
            ParticleSystem.CollisionModule dc = debris.collision;
            dc.bounce = 0.25f;
        }

        ParticleSystem MakeSystem(string objectName, Material material, ParticleSystemRenderMode mode, int max, float gravity)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.gravityModifier = gravity;
            main.startLifetime = 0.5f;
            main.startSpeed = 0f;
            main.startSize = 0.2f;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = mode;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            ps.Play();
            return ps;
        }

        // Alpha 1 until hold (0..1 of the life), then down to 0.
        static void Fade(ParticleSystem ps, float hold)
        {
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, hold), new GradientAlphaKey(0f, 1f) });
            col.color = gradient;
        }

        // In softly, stays, out softly: puffs that follow each other without a flicker.
        static void Swell(ParticleSystem ps)
        {
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = gradient;
        }

        // Size multiplier from `from` at birth to `to` at the end (ease out).
        static void Shrink(ParticleSystem ps, float from, float to)
        {
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            var curve = new AnimationCurve(new Keyframe(0f, from, 0f, 2f * (to - from)), new Keyframe(1f, to, 0f, 0f));
            size.size = new ParticleSystem.MinMaxCurve(1f, curve);
        }

        void ConfigureMeshParticles(ParticleSystem ps, float spin)
        {
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            // Mesh particles drawn with GPU instancing hit a Vulkan bug on Android ("Shader requires a compute buffer
            // unity_ParticleInstanceData, but none provided. Skipping draw calls"): casings and debris vanished on the phone.
            // Without instancing Unity merges the few cubes into one mesh on the CPU, which works everywhere.
            renderer.enableGPUInstancing = false;
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            renderer.mesh = cube.GetComponent<MeshFilter>().sharedMesh;
            Destroy(cube);

            ParticleSystem.CollisionModule collision = ps.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.mode = ParticleSystemCollisionMode.Collision3D;
            collision.quality = ParticleSystemCollisionQuality.Low;
            collision.bounce = 0.4f;
            collision.dampen = 0.45f;
            collision.lifetimeLoss = 0f;
            collision.radiusScale = 0.5f;
            collision.maxCollisionShapes = 24;
            collision.collidesWith = ~0;
            collision.enableDynamicColliders = false;
        }

        // ---------- Emitting ----------

        static void Emit(ParticleSystem ps, Vector3 position, Vector3 velocity, float size, Color color, float life, float rotation = 0f, float spin = 0f)
        {
            if (ps == null)
                return;

            var p = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize = size,
                startColor = color,
                startLifetime = life,
                rotation = rotation,
                angularVelocity = spin
            };
            ps.Emit(p, 1);
        }

        static void EmitSolid(ParticleSystem ps, Vector3 position, Vector3 velocity, Vector3 size, Color color, float life)
        {
            if (ps == null)
                return;

            var p = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize3D = size,
                startColor = color,
                startLifetime = life,
                rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f)),
                angularVelocity3D = new Vector3(Random.Range(-600f, 600f), Random.Range(-600f, 600f), Random.Range(-600f, 600f))
            };
            ps.Emit(p, 1);
        }

        // ---------- Muzzle flash ----------

        public void MuzzleFlash(Vector3 position, Vector3 direction, Team team, WeaponDefinition weapon)
        {
            if (weapon.IsSilent)
            {
                Dustline.Audio.Sfx.Shot(weapon, team, position);
                return;
            }

            float s = CombatFx.Strength(weapon.Damage);
            bool player = team == Team.Player;
            Color hot = player ? PlayerHot : EnemyHot;
            Color core = player ? new Color(1f, 0.97f, 0.8f) : new Color(1f, 0.78f, 0.6f);
            if (weapon.HasBeam)
            {
                hot = weapon.BeamColor;
                core = Color.Lerp(weapon.BeamColor, Color.white, 0.55f);
            }
            direction.y = 0f;
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;

            if (assets != null)
            {
                float rot = Random.Range(0f, 360f);
                Emit(flash, position + direction * 0.12f, Vector3.zero, 1.6f * s, core, 0.08f, rot);
                Emit(flash, position + direction * 0.2f, Vector3.zero, 1.0f * s, Color.white, 0.06f, rot + 45f);
                Emit(glow, position + direction * 0.15f, Vector3.zero, 3.0f * s, new Color(hot.r, hot.g, hot.b, 0.8f), 0.12f);
                Emit(glow, position + direction * 0.7f, Vector3.zero, 1.4f * s, new Color(hot.r, hot.g, hot.b, 0.45f), 0.08f);

                int sparkCount = Count(Mathf.RoundToInt(9f * s));
                for (int i = 0; i < sparkCount; i++)
                {
                    Vector3 dir = Quaternion.AngleAxis(Random.Range(-26f, 26f), Vector3.up) * direction;
                    dir.y = Random.Range(-0.08f, 0.3f);
                    Emit(sparks, position + direction * 0.12f, dir.normalized * Random.Range(6f, 14f), Random.Range(0.04f, 0.085f), hot, Random.Range(0.12f, 0.26f));
                }

                for (int i = 0; i < Count(2); i++)
                    Emit(smoke, position + direction * 0.25f, direction * Random.Range(0.5f, 1.5f) + Vector3.up * 0.5f, 0.35f * s,
                        new Color(0.78f, 0.76f, 0.72f, 0.32f), Random.Range(0.45f, 0.75f), Random.Range(0f, 360f), Random.Range(-25f, 25f));

                // the shell flies out to the right, up and a little back
                Vector3 side = Vector3.Cross(Vector3.up, direction);
                Vector3 eject = side * Random.Range(1.8f, 3f) + Vector3.up * Random.Range(2.2f, 3.4f) - direction * Random.Range(0.2f, 0.9f);
                if (!weapon.HasBeam && Knobs.Debris)
                    EmitSolid(casings, position - direction * 0.2f, eject, new Vector3(0.05f, 0.05f, 0.11f), new Color(0.93f, 0.72f, 0.28f), 2.2f);
            }

            // small and short: a flash, not a lamp (it was 11 x strength over 7.5 m, the big yellow glow in the phone videos)
            ShowLight(player ? FxLightKind.Shot : FxLightKind.Small, position + direction * 0.3f + Vector3.up * 0.2f,
                Color.Lerp(hot, Color.white, 0.25f), 6f * s, 5f, 0.06f);
            Dustline.Audio.Sfx.Shot(weapon, team, position);

            if (player)
            {
                Shake.AddTrauma(Mathf.Clamp(0.05f + weapon.Damage * 0.004f, 0f, 0.3f));
                Shake.AddKick(-direction * (0.05f + weapon.Damage * 0.0035f));
                Shake.AddPunch(0.004f + weapon.Damage * 0.0002f);
            }
        }

        // With a suppressor: a breath of smoke, no flash, no light, and the camera hardly moves.
        public void SuppressedShot(Vector3 position, Vector3 direction, Team team, WeaponDefinition weapon)
        {
            direction.y = 0f;
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            if (assets != null)
            {
                Emit(glow, position + direction * 0.08f, Vector3.zero, 0.55f, new Color(1f, 0.72f, 0.36f, 0.35f), 0.05f);
                Emit(smoke, position + direction * 0.12f, direction * Random.Range(0.8f, 1.6f) + Vector3.up * 0.4f, 0.32f,
                    new Color(0.78f, 0.76f, 0.72f, 0.34f), Random.Range(0.4f, 0.7f), Random.Range(0f, 360f), Random.Range(-25f, 25f));
                Vector3 side = Vector3.Cross(Vector3.up, direction);
                if (!weapon.HasBeam && Knobs.Debris)
                    EmitSolid(casings, position - direction * 0.45f, side * Random.Range(1.8f, 3f) + Vector3.up * Random.Range(2.2f, 3.4f),
                        new Vector3(0.05f, 0.05f, 0.11f), new Color(0.93f, 0.72f, 0.28f), 2.2f);
            }

            Dustline.Audio.Sfx.SuppressedShot(weapon, position);
            if (team == Team.Player)
            {
                Shake.AddTrauma(Mathf.Clamp(0.03f + weapon.Damage * 0.002f, 0f, 0.15f));
                Shake.AddKick(-direction * (0.04f + weapon.Damage * 0.0025f));
            }
        }

        // ---------- Impacts ----------

        public void Impact(Vector3 point, Vector3 normal, Vector3 bulletDirection, Team shooter, float damage, Health target, bool killed)
        {
            bool fromPlayer = shooter == Team.Player;
            Color hot = fromPlayer ? new Color(1f, 0.82f, 0.38f) : new Color(1f, 0.38f, 0.2f);
            bulletDirection.y = 0f;
            bulletDirection = bulletDirection.sqrMagnitude > 0.0001f ? bulletDirection.normalized : Vector3.forward;
            if (normal.sqrMagnitude < 0.01f)
                normal = -bulletDirection;

            if (target == null)
            {
                WorldImpact(point, normal, bulletDirection, hot);
                return;
            }

            BodyImpact(point, bulletDirection, hot, target);
            // enemies shooting each other (Factions): the hit shows and sounds, but the player's camera, time and kill
            // streak stay out of it, and there are no damage numbers for somebody else's fight
            bool theirFight = shooter != Team.Player && target.Team != Team.Player;
            if (theirFight)
                Dustline.Audio.Sfx.BodyHit(point, target.Team);
            else
                ApplyHitFeel(target, shooter, damage, bulletDirection, killed, point);
            if (killed && target.Team == Team.Enemy)
                Death(target.transform.position + Vector3.up * 0.9f, !theirFight);
        }

        void WorldImpact(Vector3 point, Vector3 normal, Vector3 bulletDirection, Color hot)
        {
            Vector3 pos = point + normal * 0.06f;
            Vector3 reflected = Vector3.Reflect(bulletDirection, normal);
            if (assets != null)
            {
                Emit(glow, pos, Vector3.zero, 0.8f, new Color(hot.r, hot.g, hot.b, 0.7f), 0.08f);
                Emit(flash, pos, Vector3.zero, 0.5f, Color.white, 0.05f, Random.Range(0f, 360f));
                for (int i = 0, n = Count(8); i < n; i++)
                {
                    Vector3 v = reflected * Random.Range(2f, 7f) + Random.insideUnitSphere * 3f + normal * Random.Range(1f, 3f);
                    Emit(sparks, pos, v, Random.Range(0.035f, 0.07f), hot, Random.Range(0.15f, 0.35f));
                }

                for (int i = 0, n = Count(2); i < n; i++)
                    Emit(smoke, pos, normal * 0.6f + Random.insideUnitSphere * 0.5f, 0.35f, new Color(0.62f, 0.52f, 0.4f, 0.4f),
                        Random.Range(0.45f, 0.8f), Random.Range(0f, 360f), Random.Range(-30f, 30f));
                for (int i = 0, n = Knobs.Debris ? Count(2) : 0; i < n; i++)
                    EmitSolid(debris, pos, (normal + Random.insideUnitSphere * 0.6f) * Random.Range(2f, 4f), Vector3.one * Random.Range(0.03f, 0.06f),
                        new Color(0.42f, 0.33f, 0.25f), Random.Range(0.8f, 1.4f));
            }

            // a burn mark where the bullet hit the ground or a low object
            if (assets != null)
                Emit(scorch, new Vector3(point.x, World.Storeys.GroundAt(point, 0f) + 0.04f, point.z), Vector3.zero, Random.Range(0.35f, 0.55f), new Color(0.05f, 0.04f, 0.03f, 0.55f), 14f, Random.Range(0f, 360f));

            ShowLight(FxLightKind.Small, pos + normal * 0.2f, hot, 2.8f, 3.5f, 0.06f);
            Dustline.Audio.Sfx.WorldImpact(point, normal);
        }

        void BodyImpact(Vector3 point, Vector3 bulletDirection, Color hot, Health target)
        {
            if (assets != null)
            {
                Emit(glow, point, Vector3.zero, 1.3f, new Color(hot.r, hot.g, hot.b, 0.85f), 0.1f);
                Emit(flash, point, Vector3.zero, 0.85f, Color.white, 0.06f, Random.Range(0f, 360f));
                for (int i = 0, n = Count(12); i < n; i++)
                {
                    Vector3 v = bulletDirection * Random.Range(1f, 5f) + Random.insideUnitSphere * 4.5f + Vector3.up * Random.Range(0.5f, 3f);
                    Emit(sparks, point, v, Random.Range(0.04f, 0.08f), hot, Random.Range(0.18f, 0.4f));
                }

                // a ring spreads on the ground under the target
                Vector3 ground = new Vector3(target.transform.position.x, target.transform.position.y + 0.06f, target.transform.position.z);
                Emit(ring, ground, Vector3.zero, 1.5f, new Color(hot.r, hot.g, hot.b, 0.65f), 0.24f);
                for (int i = 0, n = Count(2); i < n; i++)
                    Emit(smoke, point, Random.insideUnitSphere * 0.7f + Vector3.up * 0.4f, 0.4f, new Color(0.7f, 0.68f, 0.64f, 0.33f),
                        Random.Range(0.4f, 0.7f), Random.Range(0f, 360f), Random.Range(-30f, 30f));
            }

            ShowLight(FxLightKind.Small, point + Vector3.up * 0.3f, hot, 3.6f, 4f, 0.07f);
        }

        // Numbers, sound, camera and time for a hit that landed.
        void ApplyHitFeel(Health target, Team shooter, float damage, Vector3 bulletDirection, bool killed, Vector3 point)
        {
            float shown = damage * target.DamageTakenMultiplier;
            bool onPlayer = target.Team == Team.Player;
            // the number is what it really cost, after armor and the grade of the round
            if (target.LastTaken > 0f)
                shown = target.LastTaken;

            if (onPlayer)
            {
                Play(FxSynth.Sound.PlayerHurt, point, 1f, Random.Range(0.95f, 1.05f));
                Shake.AddTrauma(killed ? 0.8f : Mathf.Clamp(0.4f + damage * 0.01f, 0.4f, 0.65f));
                Shake.AddKick(bulletDirection * 0.28f);
                Shake.AddPunch(0.03f);
                RequestHitStop(killed ? 0.14f : 0.06f);
                SpawnNumber(point + Vector3.up * 0.9f, shown, new Color(1f, 0.32f, 0.26f), 1.1f, false);
                return;
            }

            Dustline.Audio.Sfx.BodyHit(point, target.Team);
            Shake.AddTrauma(killed ? 0.34f : Mathf.Clamp(0.09f + damage * 0.003f, 0f, 0.22f));
            Shake.AddPunch(killed ? 0.03f : 0.006f);
            RequestHitStop(killed ? 0.085f : 0.035f);

            bool big = damage >= 25f;
            SpawnNumber(point + Vector3.up * 1.1f, shown, big ? new Color(1f, 0.62f, 0.15f) : new Color(1f, 0.96f, 0.7f), big ? 1.5f : 1f, killed);

            if (!killed)
                Knock(target, bulletDirection, HitShove(damage));
        }

        // Shove of one bullet (m/s) on a body of ordinary weight (HitWeight).
        public static float HitShove(float damage) => 2.4f + damage * 0.07f;

        static void Knock(Health target, Vector3 direction, float speed)
        {
            if (!target.TryGetComponent(out CharacterController cc) || !cc.enabled)
                return;

            if (!target.TryGetComponent(out KnockbackReceiver receiver))
                receiver = target.gameObject.AddComponent<KnockbackReceiver>();
            receiver.Add(direction * speed);
        }

        void Death(Vector3 position, bool playerKill = true)
        {
            if (assets != null)
            {
                Emit(glow, position, Vector3.zero, 3.6f, new Color(1f, 0.7f, 0.3f, 0.9f), 0.2f);
                Emit(flash, position, Vector3.zero, 2.4f, Color.white, 0.1f, Random.Range(0f, 360f));
                Emit(flash, position, Vector3.zero, 1.5f, new Color(1f, 0.85f, 0.5f), 0.08f, Random.Range(0f, 360f));
                Vector3 ground = new Vector3(position.x, position.y - 0.84f, position.z);
                Emit(ring, ground, Vector3.zero, 3.4f, new Color(1f, 0.75f, 0.35f, 0.8f), 0.4f);
                Emit(ring, ground, Vector3.zero, 2.0f, new Color(1f, 0.95f, 0.8f, 0.7f), 0.25f);
                for (int i = 0, n = Count(30); i < n; i++)
                {
                    Vector3 v = Random.onUnitSphere * Random.Range(3f, 10f);
                    v.y = Mathf.Abs(v.y) * 0.9f + 1.5f;
                    Emit(sparks, position, v, Random.Range(0.05f, 0.1f), i % 3 == 0 ? Color.white : new Color(1f, 0.7f, 0.25f), Random.Range(0.3f, 0.7f));
                }

                for (int i = 0, n = Count(6); i < n; i++)
                    Emit(smoke, position + Random.insideUnitSphere * 0.3f, Random.insideUnitSphere * 1.2f + Vector3.up * 1.1f, 0.9f,
                        new Color(0.26f, 0.25f, 0.24f, 0.6f), Random.Range(0.8f, 1.4f), Random.Range(0f, 360f), Random.Range(-40f, 40f));
                for (int i = 0, n = Knobs.Debris ? Count(9) : 0; i < n; i++)
                    EmitSolid(debris, position, Random.onUnitSphere * Random.Range(2.5f, 6f) + Vector3.up * 3f, Vector3.one * Random.Range(0.05f, 0.12f),
                        i % 2 == 0 ? new Color(0.3f, 0.28f, 0.26f) : new Color(0.55f, 0.35f, 0.18f), Random.Range(1.2f, 2f));
            }

            ShowLight(FxLightKind.Big, position + Vector3.up * 0.3f, new Color(1f, 0.72f, 0.35f), 7f, 6f, 0.15f);
            Play(FxSynth.Sound.EnemyDeath, position, 1f, Random.Range(0.92f, 1.08f));
            if (assets != null)
                Emit(scorch, new Vector3(position.x, World.Storeys.GroundAt(position, 0f) + 0.04f, position.z), Vector3.zero, 1.9f, new Color(0.05f, 0.04f, 0.03f, 0.6f), 20f, Random.Range(0f, 360f));
            if (playerKill)
                RegisterKill();
        }

        public void DodgeStarted(Vector3 position, Vector3 direction)
        {
            direction.y = 0f;
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            if (assets != null)
            {
                float floor = World.Storeys.GroundAt(position, 0f);
                Vector3 ground = new Vector3(position.x, floor + 0.06f, position.z);
                Emit(ring, ground, Vector3.zero, 1.8f, new Color(0.95f, 0.88f, 0.7f, 0.5f), 0.3f);
                for (int i = 0, n = Count(6); i < n; i++)
                    Emit(smoke, ground + Random.insideUnitSphere * 0.15f, -direction * Random.Range(0.6f, 1.6f) + Vector3.up * 0.4f, 0.45f,
                        new Color(0.72f, 0.62f, 0.48f, 0.5f), Random.Range(0.4f, 0.7f), Random.Range(0f, 360f), Random.Range(-30f, 30f));
                for (int i = 0, n = Count(7); i < n; i++)
                {
                    Vector3 side = Vector3.Cross(Vector3.up, direction) * Random.Range(-0.45f, 0.45f);
                    Emit(sparks, position + Vector3.up * Random.Range(0.1f, 1.1f) + side, -direction * Random.Range(4f, 8f), Random.Range(0.03f, 0.06f),
                        new Color(1f, 0.96f, 0.85f, 0.7f), Random.Range(0.12f, 0.22f));
                }
            }

            Dustline.Audio.Sfx.Dodge(position);
            Shake.AddKick(direction * 0.06f);
        }

        // ---------- Kill streak ----------

        int streak;
        float streakExpire;

        void RegisterKill()
        {
            streak = Time.time < streakExpire ? streak + 1 : 1;
            streakExpire = Time.time + 4f;
            if (streak < 2)
                return;

            string[] names = { "", "", "DOUBLE KILL", "TRIPLE KILL", "MEGA KILL", "RAMPAGE" };
            string label = streak < names.Length ? names[streak] : "UNSTOPPABLE x" + streak;
            ShowBanner(label, Color.Lerp(new Color(1f, 0.85f, 0.4f), new Color(1f, 0.35f, 0.25f), Mathf.Clamp01((streak - 2) / 4f)));
            Play(FxSynth.Sound.Streak, Camera.main != null ? Camera.main.transform.position : Vector3.zero, 0.55f, 0.9f + 0.08f * Mathf.Min(streak, 6));
            Shake.AddTrauma(0.1f + 0.04f * Mathf.Min(streak, 6));
        }

        // ---------- Screen layer: low-health vignette and banners ----------

        // the kill streak line ("DOUBLE KILL"): size, place under the top edge (HUD units) and how long it stays
        const int StreakFontSize = 38;
        const float StreakTop = 92f;
        const float StreakSeconds = 1.1f;

        UnityEngine.UI.Image vignette;
        UnityEngine.UI.Text banner;
        float bannerAge = 99f;
        float nextHeartbeat;
        Health watchedPlayer;

        void BuildScreenLayer()
        {
            var canvasObject = new GameObject("FX Screen Layer");
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            // the same units as the UI Toolkit HUD (BasePanelSettings: 1660 x 934, match 0.5), so the streak line can sit
            // in the gap of the HUD's top row on every screen
            var scaler = canvasObject.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1660f, 934f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var vignetteObject = new GameObject("Low Health");
            vignetteObject.transform.SetParent(canvasObject.transform, false);
            vignette = vignetteObject.AddComponent<UnityEngine.UI.Image>();
            vignette.raycastTarget = false;
            vignette.sprite = MakeVignetteSprite();
            vignette.color = new Color(0.85f, 0.05f, 0.05f, 0f);
            var vr = vignette.rectTransform;
            vr.anchorMin = Vector2.zero;
            vr.anchorMax = Vector2.one;
            vr.offsetMin = vr.offsetMax = Vector2.zero;

            var bannerObject = new GameObject("Banner");
            bannerObject.transform.SetParent(canvasObject.transform, false);
            banner = bannerObject.AddComponent<UnityEngine.UI.Text>();
            banner.raycastTarget = false;
            banner.font = font;
            banner.fontSize = StreakFontSize;
            banner.fontStyle = FontStyle.BoldAndItalic;
            banner.alignment = TextAnchor.MiddleCenter;
            banner.horizontalOverflow = HorizontalWrapMode.Overflow;
            banner.text = string.Empty;
            var shadow = bannerObject.AddComponent<UnityEngine.UI.Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(2f, -3f);
            // small, at the top in the middle: under the boss bar (0..52 in the safe area, which starts 24 down) and above
            // the toast line (110); the health bar is on the left, clock and minimap on the right, the fight stays clear
            var br = banner.rectTransform;
            br.anchorMin = br.anchorMax = new Vector2(0.5f, 1f);
            br.pivot = new Vector2(0.5f, 1f);
            br.anchoredPosition = new Vector2(0f, -StreakTop);
            br.sizeDelta = new Vector2(700f, StreakFontSize + 10f);
        }

        // A red ring that is transparent in the middle (generated once).
        static Sprite MakeVignetteSprite()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) * 0.55f + Mathf.Sqrt(dx * dx + dy * dy) * 0.45f;
                    float a = Mathf.Pow(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 1.2f, r)), 1.3f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        void ShowBanner(string text, Color color)
        {
            if (banner == null)
                return;

            banner.text = text;
            banner.color = color;
            bannerAge = 0f;
        }

        void UpdateScreenLayer(float dt)
        {
            if (vignette == null)
                return;

            if (watchedPlayer == null || watchedPlayer.IsDead)
            {
                watchedPlayer = null;
                IReadOnlyList<Health> all = Health.Active;
                for (int i = 0; i < all.Count; i++)
                {
                    if (all[i].Team == Team.Player && !all[i].IsDead)
                    {
                        watchedPlayer = all[i];
                        break;
                    }
                }
            }

            float danger = 0f;
            if (watchedPlayer != null && Time.timeScale > 0.01f)
                danger = Mathf.InverseLerp(0.4f, 0.1f, watchedPlayer.Fraction);

            Color c = vignette.color;
            float pulse = danger > 0f ? 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * (4f + 4f * danger)) : 0f;
            c.a = Mathf.MoveTowards(c.a, danger * pulse * 0.9f, dt * 3f);
            vignette.color = c;

            if (danger > 0.05f && Time.unscaledTime >= nextHeartbeat)
            {
                nextHeartbeat = Time.unscaledTime + Mathf.Lerp(1.1f, 0.55f, danger);
                Play(FxSynth.Sound.Heartbeat, Camera.main != null ? Camera.main.transform.position : Vector3.zero, 0.5f + 0.4f * danger, 1f);
            }

            if (watchedPlayer == null)
                bannerAge = 99f;   // dead player: the result screen owns the view

            bannerAge += dt;
            if (bannerAge < StreakSeconds)
            {
                // a short pop, then it fades out over the last third
                float pop = bannerAge < 0.1f ? Mathf.Lerp(1.35f, 1f, bannerAge / 0.1f) : 1f;
                banner.rectTransform.localScale = Vector3.one * pop;
                Color bc = banner.color;
                float fadeFrom = StreakSeconds * 0.65f;
                bc.a = bannerAge < fadeFrom ? 1f : 1f - (bannerAge - fadeFrom) / (StreakSeconds - fadeFrom);
                banner.color = bc;
            }
            else if (banner.text.Length > 0)
            {
                banner.text = string.Empty;
            }
        }

        // ---------- Explosions ----------

        public void Explosion(Vector3 position, float radius)
        {
            if (assets != null)
            {
                float floor = World.Storeys.GroundAt(position, 0f);
                Vector3 ground = new Vector3(position.x, floor + 0.06f, position.z);
                Emit(glow, position + Vector3.up * 0.4f, Vector3.zero, radius * 1.9f, new Color(1f, 0.75f, 0.35f, 0.95f), 0.18f);
                Emit(flash, position + Vector3.up * 0.4f, Vector3.zero, radius * 1.3f, new Color(1f, 0.93f, 0.7f), 0.14f, Random.Range(0f, 360f));
                Emit(ring, ground, Vector3.zero, radius * 2.3f, new Color(1f, 0.8f, 0.45f, 0.85f), 0.38f);
                for (int i = 0, n = Count(40); i < n; i++)
                {
                    Vector3 v = Random.onUnitSphere * Random.Range(4f, 11f);
                    v.y = Mathf.Abs(v.y) * 0.8f + 1.5f;
                    Emit(sparks, position + Vector3.up * 0.2f, v, Random.Range(0.05f, 0.11f), new Color(1f, 0.7f, 0.25f), Random.Range(0.25f, 0.65f));
                }

                for (int i = 0, n = Count(16); i < n; i++)
                    Emit(smoke, position + Random.insideUnitSphere * radius * 0.35f, Random.insideUnitSphere * 1.8f + Vector3.up * 1.2f, Random.Range(0.9f, 1.6f),
                        new Color(0.24f, 0.22f, 0.2f, 0.65f), Random.Range(0.9f, 1.7f), Random.Range(0f, 360f), Random.Range(-40f, 40f));
                for (int i = 0, n = Knobs.Debris ? Count(12) : 0; i < n; i++)
                    EmitSolid(debris, position, Random.onUnitSphere * Random.Range(3f, 7f) + Vector3.up * 3.5f, Vector3.one * Random.Range(0.05f, 0.13f),
                        i % 2 == 0 ? new Color(0.42f, 0.33f, 0.22f) : new Color(0.2f, 0.19f, 0.18f), Random.Range(1f, 1.8f));
                Emit(scorch, new Vector3(position.x, floor + 0.045f, position.z), Vector3.zero, radius * 1.1f, new Color(0.05f, 0.04f, 0.03f, 0.7f), 20f, Random.Range(0f, 360f));
            }

            ShowLight(FxLightKind.Big, position + Vector3.up * 0.6f, new Color(1f, 0.65f, 0.3f), radius * 3.5f, Mathf.Min(10f, radius * 3f), 0.25f);
            Dustline.Audio.Sfx.Explosion(position);
            Shake.AddTrauma(0.55f);
        }

        // A barrel: the grenade blast, a fireball rising, a dark smoke column, a second ring, and a jolt by distance.
        public void BigExplosion(Vector3 position, float radius, bool big)
        {
            Explosion(position, radius);
            if (assets != null)
            {
                float s = big ? 1f : 0.7f;
                Vector3 ground = new Vector3(position.x, World.Storeys.GroundAt(position, 0f) + 0.07f, position.z);
                Emit(ring, ground, Vector3.zero, radius * 3.1f, new Color(1f, 0.55f, 0.2f, 0.6f), 0.55f);
                for (int i = 0, n = Count(Mathf.RoundToInt(12 * s)); i < n; i++)
                {
                    Vector3 v = Random.insideUnitSphere * 1.6f + Vector3.up * Random.Range(2.5f, 5.5f);
                    Color fire = i % 3 == 0 ? new Color(1f, 0.92f, 0.55f, 0.95f) : new Color(1f, 0.45f, 0.12f, 0.9f);
                    Emit(glow, position + Random.insideUnitSphere * radius * 0.25f, v, Random.Range(1.2f, 2.4f) * s, fire, Random.Range(0.35f, 0.7f));
                }

                for (int i = 0, n = Count(Mathf.RoundToInt(10 * s)); i < n; i++)
                    Emit(smoke, position + Random.insideUnitSphere * 0.6f + Vector3.up * 0.8f, Random.insideUnitSphere * 0.7f + Vector3.up * Random.Range(1.8f, 3.2f),
                        Random.Range(1.4f, 2.4f) * s, new Color(0.13f, 0.12f, 0.11f, 0.7f), Random.Range(1.6f, 2.6f), Random.Range(0f, 360f), Random.Range(-30f, 30f));
                for (int i = 0, n = Count(Mathf.RoundToInt(24 * s)); i < n; i++)
                {
                    Vector3 v = Random.onUnitSphere * Random.Range(6f, 15f);
                    v.y = Mathf.Abs(v.y) + 2f;
                    Emit(sparks, position + Vector3.up * 0.3f, v, Random.Range(0.06f, 0.12f), new Color(1f, 0.82f, 0.4f), Random.Range(0.4f, 0.9f));
                }
                for (int i = 0, n = Knobs.Debris ? Count(Mathf.RoundToInt(10 * s)) : 0; i < n; i++)
                    EmitSolid(debris, position + Vector3.up * 0.4f, Random.onUnitSphere * Random.Range(4f, 9f) + Vector3.up * 5f,
                        new Vector3(Random.Range(0.12f, 0.3f), 0.03f, Random.Range(0.1f, 0.22f)), new Color(0.45f, 0.12f, 0.08f), Random.Range(1.4f, 2.2f));
            }

            // the grenade blast gave 0.55; a barrel close by hits harder, one across the street only rumbles
            float distance = watchedPlayer != null ? Vector3.Distance(watchedPlayer.transform.position, position) : 0f;
            float trauma = BlastMath.ShakeFor(distance, radius) * (big ? 1f : 0.8f);
            Shake.AddTrauma(Mathf.Max(0f, trauma - 0.4f));
            Shake.AddPunch(trauma * 0.05f);
            if (trauma > 0.5f)
                RequestHitStop(0.05f);
        }

        float nextFuseSound;

        public void FuseBurn(Vector3 position)
        {
            if (assets != null)
            {
                Emit(glow, position, Random.insideUnitSphere * 0.4f + Vector3.up * 1.6f, Random.Range(0.5f, 0.9f), new Color(1f, 0.5f, 0.15f, 0.85f), 0.22f);
                if (Random.value < 0.6f)
                    Emit(sparks, position, Random.insideUnitSphere * 2.5f + Vector3.up * 3f, 0.05f, new Color(1f, 0.85f, 0.4f), 0.3f);
                if (Random.value < 0.3f)
                    Emit(smoke, position + Vector3.up * 0.3f, Vector3.up * 1.4f, 0.6f, new Color(0.15f, 0.14f, 0.13f, 0.55f), 0.9f, Random.Range(0f, 360f));
            }

            // a hiss: the pin sound, pitched down, a few times a second
            if (Time.time >= nextFuseSound)
            {
                nextFuseSound = Time.time + 0.22f;
                Dustline.Audio.Sfx.Play("grenade_pin", position, 0.7f, Random.Range(0.55f, 0.7f));
            }
        }

        public void Flame(Vector3 position, float size)
        {
            if (assets == null)
                return;
            Vector3 up = Random.insideUnitSphere * 0.3f + Vector3.up * Random.Range(1.1f, 2f);
            Emit(glow, position, up, Random.Range(0.55f, 0.95f) * size, new Color(1f, Random.Range(0.34f, 0.58f), 0.12f, 0.8f), Random.Range(0.22f, 0.38f));
            if (Random.value < 0.35f)
                Emit(sparks, position, Random.insideUnitSphere * 1.2f + Vector3.up * 2.6f, 0.045f, new Color(1f, 0.82f, 0.36f), 0.35f);
            if (Random.value < 0.16f)
                Emit(smoke, position + Vector3.up * 0.4f, Vector3.up * 1.3f, 0.6f * size, new Color(0.14f, 0.13f, 0.12f, 0.42f), 0.9f, Random.Range(0f, 360f));
        }

        public void FireBurst(Vector3 ground, float radius)
        {
            if (assets != null)
            {
                Vector3 at = ground + Vector3.up * 0.06f;
                Emit(glow, at + Vector3.up * 0.4f, Vector3.zero, radius * 1.8f, new Color(1f, 0.55f, 0.18f, 0.9f), 0.22f);
                Emit(ring, at, Vector3.zero, radius * 2.2f, new Color(1f, 0.5f, 0.16f, 0.8f), 0.32f);
                Emit(scorch, ground + Vector3.up * 0.045f, Vector3.zero, radius * 1.5f, new Color(0.05f, 0.04f, 0.03f, 0.7f), 20f, Random.Range(0f, 360f));
                for (int i = 0, n = Count(26); i < n; i++)
                {
                    Vector2 spot = Random.insideUnitCircle * radius;
                    Flame(at + new Vector3(spot.x, 0.1f, spot.y), 1.3f);
                }
            }

            ShowLight(FxLightKind.Big, ground + Vector3.up * 0.8f, new Color(1f, 0.52f, 0.2f), radius * 3f, Mathf.Min(9f, radius * 3f), 0.4f);
            Dustline.Audio.Sfx.Play("impact_glass", ground);
            Shake.AddTrauma(0.2f);
        }

        public void Shock(Vector3 ground, float radius)
        {
            var current = new Color(0.37f, 0.89f, 1f);
            if (assets != null)
            {
                Vector3 at = ground + Vector3.up * 0.06f;
                Emit(glow, at + Vector3.up * 0.5f, Vector3.zero, radius * 1.5f, new Color(0.6f, 0.95f, 1f, 0.9f), 0.16f);
                Emit(flash, at + Vector3.up * 0.5f, Vector3.zero, radius * 0.9f, Color.white, 0.1f, Random.Range(0f, 360f));
                Emit(ring, at, Vector3.zero, radius * 2.1f, new Color(0.37f, 0.89f, 1f, 0.9f), 0.45f);
                Emit(ring, at, Vector3.zero, radius * 1.2f, new Color(0.8f, 0.97f, 1f, 0.7f), 0.28f);
                for (int i = 0, n = Count(9); i < n; i++)
                {
                    Vector2 edge = Random.insideUnitCircle.normalized * radius * Random.Range(0.55f, 1f);
                    Arc(at + Vector3.up * 0.3f, at + new Vector3(edge.x, 0.15f, edge.y), current);
                }
            }

            ShowLight(FxLightKind.Big, ground + Vector3.up * 0.8f, current, radius * 2.4f, Mathf.Min(10f, radius * 2f), 0.3f);
            Dustline.Audio.Sfx.Explosion(ground);
            Shake.AddTrauma(0.3f);
        }

        public void SmokePuff(Vector3 position, float size)
        {
            if (assets == null)
                return;
            // the particles are unlit: darker at night, but still clearly lighter than the ground, or nobody sees the cloud
            float light = Mathf.Lerp(1f, 0.62f, Raid.DayNightCycle.CurrentDarkness);
            float shade = Random.Range(0.72f, 0.84f) * light;
            Vector3 drift = new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(0.02f, 0.12f), Random.Range(-0.25f, 0.25f));
            Emit(cloud, position, drift, size * Random.Range(0.85f, 1.15f), new Color(shade, shade, shade * 1.02f, 0.9f), Random.Range(2f, 2.6f),
                Random.Range(0f, 360f), Random.Range(-14f, 14f));
        }

        public void Flashbang(Vector3 ground, float radius)
        {
            if (assets != null)
            {
                Vector3 at = ground + Vector3.up * 0.5f;
                Emit(glow, at, Vector3.zero, radius * 0.9f, new Color(1f, 0.98f, 0.9f, 0.85f), 0.45f);
                Emit(ring, ground + Vector3.up * 0.06f, Vector3.zero, radius * 1.6f, new Color(1f, 0.97f, 0.82f, 0.6f), 0.5f);
                for (int i = 0, n = Count(14); i < n; i++)
                {
                    Vector3 v = Random.onUnitSphere * Random.Range(3f, 8f);
                    v.y = Mathf.Abs(v.y) + 1f;
                    Emit(sparks, at, v, Random.Range(0.04f, 0.08f), new Color(1f, 0.95f, 0.75f), Random.Range(0.2f, 0.45f));
                }
                Emit(smoke, at, Vector3.up * 0.7f, 1.1f, new Color(0.7f, 0.7f, 0.68f, 0.45f), 1.1f, Random.Range(0f, 360f));
            }

            ShowLight(FxLightKind.Big, ground + Vector3.up, new Color(1f, 0.97f, 0.88f), radius * 1.6f, radius, 0.45f);
            Dustline.Audio.Sfx.Play("flashbang_bang", ground);
            Shake.AddTrauma(0.2f);
        }

        public void NoiseRing(Vector3 ground, float radius)
        {
            if (assets != null)
                Emit(ring, ground + Vector3.up * 0.06f, Vector3.zero, radius * 2f, new Color(1f, 0.82f, 0.3f, 0.6f), 0.7f);
        }

        public void Twinkle(Vector3 position, Color color)
        {
            if (assets != null)
                Emit(glow, position, Vector3.zero, 0.42f, new Color(color.r, color.g, color.b, 0.9f), 0.28f);
        }

        // A warm body in a thermal sight: behind walls the glow is hidden like the body itself.
        public void Heat(Vector3 position, float size, float strength)
        {
            if (assets != null)
                Emit(glow, position, Vector3.zero, size, new Color(1f, 0.42f, 0.12f, 0.55f * strength), 0.5f);
        }

        public void Arc(Vector3 from, Vector3 to, Color color)
        {
            if (assets == null)
                return;
            const int Steps = 6;
            Vector3 last = from;
            for (int i = 1; i <= Steps; i++)
            {
                Vector3 next = Vector3.Lerp(from, to, i / (float)Steps);
                if (i < Steps)
                    next += Random.insideUnitSphere * 0.22f;
                // a spark is a streak along its speed: it flies one step of the zigzag in its short life
                Vector3 step = next - last;
                Emit(sparks, last, step / 0.09f, 0.06f, Color.Lerp(color, Color.white, 0.4f), 0.11f);
                Emit(glow, next, Vector3.zero, 0.3f, new Color(color.r, color.g, color.b, 0.7f), 0.12f);
                last = next;
            }
        }

        public void Number(Vector3 position, float amount, Color color) => SpawnNumber(position, amount, color, 0.8f, false);

        public void Splinters(Vector3 point, DestructibleKind kind, Color color)
        {
            if (assets == null)
                return;
            bool sand = kind == DestructibleKind.Sandbag;
            Color dust = sand ? new Color(0.78f, 0.7f, 0.52f, 0.55f) : new Color(0.6f, 0.48f, 0.34f, 0.45f);
            for (int i = 0, n = Count(2); i < n; i++)
                Emit(smoke, point, Random.insideUnitSphere * 0.6f + Vector3.up * 0.5f, sand ? 0.55f : 0.4f, dust, Random.Range(0.5f, 0.9f), Random.Range(0f, 360f), Random.Range(-30f, 30f));
            if (!sand && Knobs.Debris)
                for (int i = 0, n = Count(3); i < n; i++)
                    EmitSolid(debris, point, Random.onUnitSphere * Random.Range(2f, 4f) + Vector3.up * 2f,
                        new Vector3(Random.Range(0.04f, 0.1f), 0.02f, Random.Range(0.08f, 0.18f)), color, Random.Range(0.8f, 1.3f));
        }

        public void Shatter(Vector3 position, DestructibleKind kind, Color color, float size)
        {
            bool sand = kind == DestructibleKind.Sandbag;
            Vector3 middle = position + Vector3.up * 0.45f;
            if (assets != null)
            {
                Vector3 ground = new Vector3(position.x, position.y + 0.06f, position.z);
                Emit(ring, ground, Vector3.zero, 1.6f + size, new Color(0.9f, 0.8f, 0.6f, 0.5f), 0.3f);
                Color dust = sand ? new Color(0.8f, 0.72f, 0.54f, 0.65f) : new Color(0.55f, 0.45f, 0.33f, 0.55f);
                for (int i = 0, n = Count(sand ? 10 : 7); i < n; i++)
                    Emit(smoke, middle + Random.insideUnitSphere * size * 0.4f, Random.insideUnitSphere * 1.4f + Vector3.up * 0.9f, Random.Range(0.7f, 1.2f) * (0.7f + size * 0.3f),
                        dust, Random.Range(0.7f, 1.3f), Random.Range(0f, 360f), Random.Range(-40f, 40f));
                if (Knobs.Debris)
                {
                    for (int i = 0, n = Count(sand ? 8 : 14); i < n; i++)
                    {
                        Vector3 v = Random.onUnitSphere * Random.Range(2.5f, 6.5f) + Vector3.up * 3.5f;
                        Vector3 piece = sand ? Vector3.one * Random.Range(0.08f, 0.16f) : new Vector3(Random.Range(0.05f, 0.12f), 0.03f, Random.Range(0.25f, 0.6f));
                        EmitSolid(debris, middle + Random.insideUnitSphere * size * 0.3f, v, piece, i % 3 == 0 ? color * 0.75f : color, Random.Range(1.4f, 2.4f));
                    }
                }
                else
                {
                    // no mesh debris on Low: a spray of chips instead
                    for (int i = 0, n = Count(12); i < n; i++)
                        Emit(sparks, middle, Random.onUnitSphere * Random.Range(3f, 7f) + Vector3.up * 2f, Random.Range(0.06f, 0.1f), color, Random.Range(0.3f, 0.6f));
                }
            }

            Dustline.Audio.Sfx.Play(sand ? "impact_dirt" : "impact_wood", middle, 1f, sand ? 0.7f : 0.6f);
            if (!sand)
                Dustline.Audio.Sfx.Play("crate_open", middle, 0.7f, 0.75f);
            float distance = watchedPlayer != null ? Vector3.Distance(watchedPlayer.transform.position, position) : 99f;
            if (distance < 12f)
                Shake.AddTrauma(0.12f);
        }

        // ---------- Containers ----------

        public void ContainerOpened(Vector3 position)
        {
            if (assets != null)
            {
                Emit(glow, position, Vector3.zero, 2.2f, new Color(1f, 0.85f, 0.5f, 0.7f), 0.16f);
                Vector3 ground = new Vector3(position.x, position.y - 0.34f, position.z);
                Emit(ring, ground, Vector3.zero, 2.4f, new Color(1f, 0.9f, 0.6f, 0.7f), 0.35f);
                for (int i = 0, n = Count(5); i < n; i++)
                    Emit(smoke, position + Random.insideUnitSphere * 0.25f, Random.insideUnitSphere * 0.8f + Vector3.up * 0.9f, 0.5f,
                        new Color(0.68f, 0.58f, 0.44f, 0.45f), Random.Range(0.7f, 1.2f), Random.Range(0f, 360f), Random.Range(-30f, 30f));
                for (int i = 0, n = Count(12); i < n; i++)
                    Emit(sparks, position, Random.onUnitSphere * Random.Range(1.5f, 4f) + Vector3.up * 2.5f, Random.Range(0.04f, 0.075f),
                        new Color(1f, 0.85f, 0.45f), Random.Range(0.3f, 0.6f));
            }

            ShowLight(FxLightKind.Small, position + Vector3.up * 0.3f, new Color(1f, 0.85f, 0.5f), 4f, 5f, 0.25f);
            Play(FxSynth.Sound.ContainerOpen, position, 0.9f, Random.Range(0.92f, 1.08f));
            Shake.AddTrauma(0.05f);
        }

        public void LootRevealed(Vector3 position, Color color, int rarityIndex)
        {
            float r = Mathf.Clamp(rarityIndex, 0, 5);
            if (assets != null)
            {
                Emit(glow, position, Vector3.zero, 1.3f + 0.35f * r, new Color(color.r, color.g, color.b, 0.85f), 0.2f);
                Emit(flash, position, Vector3.zero, 0.8f + 0.2f * r, Color.Lerp(color, Color.white, 0.5f), 0.12f, Random.Range(0f, 360f));
                int count = Count(4 + 2 * (int)r);
                for (int i = 0; i < count; i++)
                    Emit(sparks, position, new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(2.5f, 5f), Random.Range(-1.6f, 1.6f)), Random.Range(0.04f, 0.08f), color, Random.Range(0.35f, 0.7f));
                if (r >= 3f)
                {
                    Vector3 ground = new Vector3(position.x, position.y - 0.5f, position.z);
                    Emit(ring, ground, Vector3.zero, 2.2f + 0.3f * r, new Color(color.r, color.g, color.b, 0.8f), 0.4f);
                    // a pillar of light: soft glows stacked upwards, the higher the smaller and the later gone
                    const int pillar = 9;
                    for (int i = 0; i < pillar; i++)
                    {
                        float h = i / (float)(pillar - 1);
                        Emit(glow, ground + Vector3.up * (0.2f + 4.2f * h), Vector3.up * 0.4f, Mathf.Lerp(1.3f, 0.6f, h),
                            new Color(color.r, color.g, color.b, 0.75f * (1f - 0.5f * h)), 0.7f + 0.25f * (r - 3f) + 0.4f * h);
                    }
                }
            }

            ShowLight(FxLightKind.Small, position + Vector3.up * 0.5f, color, 2.5f + r * 0.8f, 4f, 0.2f);
            Play(FxSynth.Sound.Reveal, position, 0.75f, 0.85f + 0.09f * r);
            if (r >= 3f)
            {
                Shake.AddTrauma(0.06f + 0.02f * (r - 3f));
                RequestHitStop(0.08f + 0.03f * (r - 3f));
            }
        }

        public void Sparkle(Vector3 position)
        {
            if (assets == null)
                return;

            Vector3 p = position + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(-0.1f, 0.3f), Random.Range(-0.35f, 0.35f));
            Emit(flash, p, new Vector3(0f, 0.25f, 0f), 0.42f, new Color(1f, 0.93f, 0.7f), 0.45f, Random.Range(0f, 360f));
        }

        public void PlaySound(FxSynth.Sound sound, Vector3 position, float volume, float pitch) => Play(sound, position, volume, pitch);

        // ---------- Damage numbers ----------

        void SpawnNumber(Vector3 position, float amount, Color color, float scale, bool kill)
        {
            if (font == null)
                return;

            FloatingNumber n;
            if (numbers.Count < NumberCount)
            {
                var go = new GameObject("Damage Number");
                go.transform.SetParent(transform, false);
                var text = go.AddComponent<TextMesh>();
                text.font = font;
                text.fontSize = 110;
                text.characterSize = 0.036f;
                text.anchor = TextAnchor.MiddleCenter;
                text.alignment = TextAlignment.Center;
                text.fontStyle = FontStyle.Bold;
                go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                n = new FloatingNumber { text = text, t = go.transform };
                numbers.Add(n);
            }
            else
            {
                n = numbers[nextNumber];
                nextNumber = (nextNumber + 1) % NumberCount;
            }

            n.text.text = Mathf.Max(1, Mathf.RoundToInt(amount)).ToString();
            n.color = color;
            n.text.color = color;
            n.t.position = position + new Vector3(Random.Range(-0.25f, 0.25f), 0f, Random.Range(-0.25f, 0.25f));
            n.velocity = new Vector3(Random.Range(-0.6f, 0.6f), 3.4f, Random.Range(-0.6f, 0.6f));
            n.age = 0f;
            n.life = kill ? 1.1f : 0.8f;
            n.baseScale = scale * (kill ? 1.3f : 1f);
            n.t.gameObject.SetActive(true);
        }

        void UpdateNumbers(float dt)
        {
            Camera cam = Camera.main;
            for (int i = 0; i < numbers.Count; i++)
            {
                FloatingNumber n = numbers[i];
                if (!n.t.gameObject.activeSelf)
                    continue;

                n.age += dt;
                if (n.age >= n.life)
                {
                    n.t.gameObject.SetActive(false);
                    continue;
                }

                n.velocity.y *= Mathf.Exp(-dt * 3.5f);
                n.velocity.x *= Mathf.Exp(-dt * 3f);
                n.velocity.z *= Mathf.Exp(-dt * 3f);
                n.t.position += n.velocity * dt;
                if (cam != null)
                    n.t.rotation = cam.transform.rotation;

                float k = n.age / n.life;
                float pop = n.age < 0.12f ? Mathf.Lerp(1.9f, 1f, n.age / 0.12f) : 1f - 0.25f * Mathf.InverseLerp(0.12f, 1f, k);
                n.t.localScale = Vector3.one * (n.baseScale * pop);
                Color c = n.color;
                c.a = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
                n.text.color = c;
            }
        }

        // ---------- Tracer ----------

        public void AttachTracer(Projectile projectile, Team team, float damage, float speed, Vector3 direction, Color? beam = null)
        {
            Dustline.Audio.Sfx.TrackBullet(projectile, team);
            if (assets == null)
                return;

            bool player = team == Team.Player;
            Color core = player ? new Color(1f, 0.97f, 0.78f) : new Color(1f, 0.82f, 0.7f);
            Color glowColor = player ? new Color(1f, 0.62f, 0.15f) : new Color(1f, 0.2f, 0.1f);
            float width = Mathf.Lerp(0.07f, 0.14f, Mathf.InverseLerp(6f, 50f, damage));
            float length = Mathf.Clamp(speed * 0.045f, 0.7f, 2.4f);

            if (beam.HasValue)
            {
                // energy bolts: their own color, thicker
                core = Color.Lerp(beam.Value, Color.white, 0.6f);
                glowColor = beam.Value;
                width *= 1.7f;
            }

            var tracer = projectile.gameObject.GetComponent<TracerVisual>();
            if (tracer == null)
                tracer = projectile.gameObject.AddComponent<TracerVisual>();
            tracer.Setup(assets.beam, core, glowColor, width, length, direction);
        }

        // ---------- Telegraph ----------

        public void StartTelegraph(Transform muzzle, float seconds)
        {
            var state = new TelegraphState { muzzle = muzzle, start = Time.time, end = Time.time + Mathf.Max(0.05f, seconds) };
            // the pooled red light goes to the first telegraph while none holds it (it used to be a new light each time)
            if (Knobs.TelegraphLight && telegraphOwner == null)
            {
                telegraphOwner = state;
                telegraphLight.intensity = 0f;
                telegraphLight.enabled = true;
            }
            telegraphs.Add(state);
        }

        void UpdateTelegraphs()
        {
            for (int i = telegraphs.Count - 1; i >= 0; i--)
            {
                TelegraphState t = telegraphs[i];
                if (t.muzzle == null || Time.time >= t.end)
                {
                    if (telegraphOwner == t)
                    {
                        telegraphOwner = null;
                        telegraphLight.enabled = false;
                    }
                    telegraphs.RemoveAt(i);
                    continue;
                }

                float k = Mathf.InverseLerp(t.start, t.end, Time.time);
                float pulse = 1f + 0.18f * Mathf.Sin(Time.time * 45f);
                Vector3 p = t.muzzle.position;
                if (telegraphOwner == t)
                {
                    telegraphLight.transform.position = p + Vector3.up * 0.2f;
                    telegraphLight.intensity = k * k * 4f;
                }
                if (assets != null)
                {
                    Emit(glow, p, Vector3.zero, Mathf.Lerp(0.25f, 1.15f, k * k) * pulse, new Color(1f, 0.18f + 0.25f * k, 0.08f, 0.3f + 0.6f * k), 0.05f);
                    if (k > 0.5f && Random.value < 0.5f)
                    {
                        // sparks fly in towards the muzzle: the shot is about to go off
                        Vector3 from = Random.onUnitSphere * 0.8f;
                        from.y = Mathf.Abs(from.y);
                        Emit(sparks, p + from, -from * 6f, 0.04f, new Color(1f, 0.5f, 0.25f), 0.13f);
                    }
                }
            }
        }

        // ---------- Lights and sound ----------

        void ShowLight(FxLightKind kind, Vector3 position, Color color, float intensity, float range, float duration)
        {
            if (!GraphicsLevels.AllowsLight(Knobs, kind))
                return;
            int index = lightCap.Acquire(kind, Time.unscaledTime, duration);
            if (index < 0)
                return;
            LightSlot slot = lights[index];
            slot.light.transform.position = position;
            slot.light.color = color;
            slot.light.range = range;
            slot.light.intensity = intensity;
            slot.light.enabled = true;
            slot.age = 0f;
            slot.duration = duration;
            slot.peak = intensity;
            lights[index] = slot;
        }

        void UpdateLights(float dt)
        {
            for (int i = 0; i < LightCount; i++)
            {
                LightSlot slot = lights[i];
                if (!slot.light.enabled)
                    continue;

                slot.age += dt;
                if (slot.age >= slot.duration)
                {
                    slot.light.enabled = false;
                }
                else
                {
                    float k = 1f - slot.age / slot.duration;
                    slot.light.intensity = slot.peak * k * k;
                }

                lights[i] = slot;
            }
        }

        // the old synth names, now played from the recorded set (Dustline.Audio)
        static void Play(FxSynth.Sound sound, Vector3 position, float volume, float pitch) => Dustline.Audio.Sfx.Legacy(sound, position, volume, pitch);

        // ---------- Camera ----------

        void OnBeginCamera(ScriptableRenderContext context, Camera cam)
        {
            if (cam.cameraType != CameraType.Game || cam != Camera.main)
                return;

            float intensity = Shake.Intensity;
            Vector3 kick = Shake.Kick;
            float punch = Shake.Punch;
            if (intensity < 0.0001f && kick == Vector3.zero && punch <= 0f)
                return;

            applied = true;
            Transform t = cam.transform;
            savedPosition = t.position;
            savedRotation = t.rotation;
            savedSize = cam.orthographicSize;

            float scale = cam.orthographic ? cam.orthographicSize / 8f : 1f;
            float time = Time.unscaledTime * 30f;
            float x = (Mathf.PerlinNoise(time, 0.31f) - 0.5f) * 2f;
            float y = (Mathf.PerlinNoise(0.77f, time) - 0.5f) * 2f;
            float roll = (Mathf.PerlinNoise(time * 0.8f, 5.3f) - 0.5f) * 2f;

            t.position += (t.right * x + t.up * y) * (0.6f * intensity * scale) + kick * scale;
            t.rotation = Quaternion.AngleAxis(roll * 2.4f * intensity, t.forward) * t.rotation;
            if (cam.orthographic)
                cam.orthographicSize = savedSize * (1f - punch);
        }

        void OnEndCamera(ScriptableRenderContext context, Camera cam)
        {
            if (!applied || cam != Camera.main)
                return;

            applied = false;
            cam.transform.SetPositionAndRotation(savedPosition, savedRotation);
            if (cam.orthographic)
                cam.orthographicSize = savedSize;
        }

        // ---------- Hit stop ----------

        public void RequestHitStop(float seconds)
        {
            // in co-op the world of the others does not stop
            if (!Coop.CoopSession.InRaid && stop.Request(seconds, Time.timeScale))
                Time.timeScale = HitStopModel.FrozenScale;
        }

        void ReleaseHitStop()
        {
            if (Mathf.Approximately(Time.timeScale, HitStopModel.FrozenScale))
                Time.timeScale = 1f;
        }

        void Update()
        {
            float real = Time.unscaledDeltaTime;
            if (stop.Tick(real))
                ReleaseHitStop();

            Shake.Tick(real);
            UpdateLights(real);
            UpdateNumbers(Time.deltaTime);
            UpdateTelegraphs();
            UpdateScreenLayer(real);
        }
    }
}
