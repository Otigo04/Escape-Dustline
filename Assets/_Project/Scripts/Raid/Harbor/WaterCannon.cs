using System;
using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    // A fire monitor for the player: while he aims, its jet runs. It hurts little, but it pushes whoever it hits off his feet
    // and off the quay, and puts out every fire. Ten seconds of pressure, then it rests.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class WaterCannon : HarborGun
    {
        public const float Reach = 16f, Seconds = 10f, RestSeconds = 30f;
        const float HitEvery = 0.15f, DamagePerHit = 2.2f, Push = 5.5f, BossPush = 1.2f, Wide = 0.95f, High = 1.7f;
        const float DouseEvery = 2f, DouseRadius = 1.6f, SoundEvery = 1.5f;
        const int Points = 7;

        // Water comes down here, so far around. Whatever burns there goes out.
        public static event Action<Vector3, float> Douse;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Douse = null;

        readonly List<Vector3> legs = new List<Vector3>();
        LineRenderer jet, core;
        ParticleSystem foam;
        float nextHit, nextSound;
        bool runs;

        protected override string Model => HarborContent.WaterGun;
        protected override string Hint => "MAN THE WATER CANNON";
        // on the quay it turns far enough round to sweep people along it into the water
        protected override float HalfArc => transform.position.y > 2f ? 80f : 150f;
        protected override float Range => Reach;
        protected override float LockCone => 5f;
        protected override DeviceCharge MakeCharge() => new DeviceCharge(Seconds, RestSeconds);

        public static WaterCannon Create(Transform parent, Vector3 at, float yaw, RoofThings things)
        {
            var made = QuarryModels.Empty("Water Cannon", parent, at).gameObject.AddComponent<WaterCannon>();
            made.Build(yaw, things);
            made.jet = made.Line("Jet", new Color(0.75f, 0.92f, 0.97f, 0.5f), 0.75f);
            made.core = made.Line("Core", new Color(0.97f, 1f, 1f, 0.8f), 0.3f);
            made.foam = AbilityFx.Puffs("Foam", made.transform, false, HarborModels.Spray, 1f, 0.5f, 26f, 26);
            ParticleSystem.ShapeModule shape = made.foam.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.5f;
            return made;
        }

        LineRenderer Line(string name, Color color, float width)
        {
            LineRenderer line = AbilityFx.Line(name, transform, HarborModels.Neon, width, Points);
            line.sharedMaterial = AbilityFx.Clear(color);
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(1f, 1f));
            line.widthMultiplier = width;
            return line;
        }

        // It fires once when he begins to aim and never again: the jet is not made of bullets.
        protected override WeaponDefinition MakeStandIn()
        {
            WeaponDefinition made = BorderWeapons.Make(null, "Water Cannon", 1f, 100000f, Reach, 30f, 0f);
            JsonUtility.FromJsonOverwrite("{\"noiseScale\":0.1}", made);
            return made;
        }

        protected override void Fired() { }

        protected override void Works(float dt, Vector3 at)
        {
            if (!Weapon.IsAiming)
            {
                Rests();
                return;
            }
            runs = true;
            Course(at, legs, null);
            Draw();
            if (Time.time >= nextSound)
            {
                nextSound = Time.time + SoundEvery;
                HarborPathSounds.Play(HarborPathSounds.Spray, transform.position, 0.7f);
            }
            if (Time.time >= nextHit)
            {
                nextHit = Time.time + HitEvery;
                Wash();
            }
            Charge.Use(dt);
        }

        protected override void Rests()
        {
            if (!runs)
                return;
            runs = false;
            jet.enabled = core.enabled = false;
            foam.Stop();
            HarborPathSounds.Play(HarborPathSounds.SprayEnd, transform.position, 0.4f);
        }

        void Draw()
        {
            Vector3 from = Mount.Muzzle, rail = legs[1], end = legs[legs.Count - 1];
            bool bends = legs.Count > 2;
            for (int i = 0; i < Points; i++)
            {
                float u = i / (Points - 1f);
                Vector3 p = !bends ? Vector3.Lerp(from, end, u) : u < 0.5f ? Vector3.Lerp(from, rail, u * 2f) : Vector3.Lerp(rail, end, u * 2f - 1f);
                p.y += Mathf.Sin(u * Mathf.PI) * 0.35f + (i > 0 ? Mathf.Sin(Time.time * 31f + i * 2.1f) * 0.05f : 0f);
                jet.SetPosition(i, p);
                core.SetPosition(i, p);
            }
            jet.enabled = core.enabled = true;
            foam.transform.position = end;
            if (!foam.isPlaying)
                foam.Play();
        }

        void Wash()
        {
            for (int leg = 0; leg + 1 < legs.Count; leg += 2)
            {
                Vector3 a = legs[leg], b = legs[leg + 1];
                var bodies = Health.Active;
                for (int i = bodies.Count - 1; i >= 0; i--)
                {
                    if (i >= bodies.Count)
                        continue;
                    Health body = bodies[i];
                    if (body == null || body.IsDead || body == Gunner || !LineHits.Near(a, b, body.transform.position, Wide, High, out Vector3 at) || LineHits.Walled(at, body.transform.position))
                        continue;
                    bool boss = QuarryModels.IsBoss(body);
                    body.TakeDamage(new DamageInfo(DamagePerHit, Team.Player, at, Gunner.gameObject));
                    Quench(body);
                    if (!body.IsDead)
                        HarborSplash.Shove(body, Aim * (boss ? BossPush : Push), true);
                }
                float length = (b - a).magnitude;
                for (float s = Mathf.Min(1f, length); s <= length; s += DouseEvery)
                    Wet(Vector3.Lerp(a, b, s / Mathf.Max(0.01f, length)));
            }
            Wet(legs[legs.Count - 1]);
            foreach (BurnPatch patch in FindObjectsByType<BurnPatch>())
                for (int leg = 0; leg + 1 < legs.Count; leg += 2)
                    if (LineHits.Near(legs[leg], legs[leg + 1], patch.transform.position + Vector3.up, 2.2f, 2f, out Vector3 at) && !LineHits.Walled(at, patch.transform.position + Vector3.up * 0.8f))
                    {
                        QuarryPuffs.Burst(patch.transform.position, 1f, HarborModels.Mist, 6);
                        Destroy(patch.gameObject);
                        break;
                    }
        }

        static void Wet(Vector3 at) => Douse?.Invoke(at, DouseRadius);

        static void Quench(Health body)
        {
            if (body.TryGetComponent(out BurnStatus fire) && fire.Burning)
                Destroy(fire);
        }
    }
}
