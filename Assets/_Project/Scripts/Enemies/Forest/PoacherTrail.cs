using Dustline.Raid;
using UnityEngine;

namespace Dustline.Enemies
{
    // What gives the Poacher away: a print of his snowshoes and a puff of snow at every step, and his breath. All of it
    // comes from the way he really goes. Where the map keeps no tracks (or is another one) he leaves prints of his own.
    public sealed class PoacherTrail
    {
        public const float Stride = 0.95f;
        // of the hidden one: often enough to follow him while he stands
        public const float BreathEvery = 1.1f;
        const int Prints = 14;
        const float PrintSeconds = 5f, FootApart = 0.26f;

        static readonly Color Snow = new Color(0.93f, 0.97f, 1f, 0.85f), Breath = new Color(0.86f, 0.95f, 1f, 0.7f), Flakes = new Color(0.95f, 0.98f, 1f, 0.6f);
        static readonly Color Print = new Color(0.17f, 0.18f, 0.25f, 0.6f);

        readonly GameObject root = new GameObject("Poacher Trail");
        readonly Transform[] prints = new Transform[Prints];
        readonly float[] printedAt = new float[Prints];
        readonly ParticleSystem snow, breath, drift;
        Vector3 last;
        float way, nextBreath;
        int next;
        bool left, drifting, any;

        public PoacherTrail(Vector3 start)
        {
            last = start;
            snow = AbilityFx.Puffs("Snow", root.transform, false, Snow, 0.55f, 0.7f, 0f, 40);
            breath = AbilityFx.Puffs("Breath", root.transform, false, Breath, 0.6f, 1.2f, 0f, 16);
            drift = AbilityFx.Puffs("Drift", root.transform, false, Flakes, 0.22f, 2.2f, 26f, 60);
            ParticleSystem.ShapeModule shape = drift.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(18f, 0.5f, 18f);
            ParticleSystem.VelocityOverLifetimeModule wind = drift.velocityOverLifetime;
            wind.enabled = true;
            wind.space = ParticleSystemSimulationSpace.World;
            wind.x = 2.6f;
            wind.y = -0.4f;
            wind.z = -1.4f;
        }

        // Once a frame, wherever he goes. ground: the floor under him. hidden: nothing else of him can be seen.
        public void Tick(Vector3 ground, Vector3 mouth, bool hidden, float now)
        {
            Vector3 d = ground - last;
            d.y = 0f;
            float went = d.magnitude;
            last = ground;
            // thrown or put somewhere else is no walk
            if (went < 2f)
                way += went;
            if (went > 0.0001f && way >= Stride)
            {
                way = 0f;
                Step(ground, d / went, hidden, now);
            }
            if (hidden && now >= nextBreath)
            {
                nextBreath = now + BreathEvery;
                for (int i = 0; i < 3; i++)
                    Emit(breath, mouth + Random.insideUnitSphere * 0.12f, Vector3.up * 0.35f);
            }
            for (int i = 0; any && i < Prints; i++)
                if (prints[i] != null && prints[i].gameObject.activeSelf)
                {
                    float left01 = 1f - (now - printedAt[i]) / PrintSeconds;
                    prints[i].localScale = new Vector3(0.22f, 1f, 0.46f) * Mathf.Clamp01(left01 * 3f);
                    if (left01 <= 0f)
                        prints[i].gameObject.SetActive(false);
                }
        }

        void Step(Vector3 ground, Vector3 forward, bool hidden, float now)
        {
            left = !left;
            SnowTracks tracks = SnowTracks.Current;
            if (tracks != null)
                tracks.Step(ground, Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg, TrackKind.Poacher, 1f);
            if (!hidden)
                return;
            Vector3 foot = ground + new Vector3(forward.z, 0f, -forward.x) * (left ? -FootApart : FootApart);
            for (int i = 0; i < 4; i++)
                Emit(snow, foot + Vector3.up * 0.12f + Random.insideUnitSphere * 0.15f, Vector3.up * 0.9f - forward * 0.5f + Random.insideUnitSphere * 0.4f);
            if (tracks == null || !SnowTracks.Keeps(ground.x, ground.z))
                Press(foot, forward, now);
        }

        void Press(Vector3 foot, Vector3 forward, float now)
        {
            any = true;
            Transform t = prints[next];
            if (t == null)
            {
                var go = new GameObject("Print");
                t = prints[next] = go.transform;
                t.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = AbilityFx.Disc;
                var view = go.AddComponent<MeshRenderer>();
                view.sharedMaterial = AbilityFx.Clear(Print);
                view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                view.receiveShadows = false;
            }
            t.SetPositionAndRotation(foot + Vector3.up * 0.04f, Quaternion.LookRotation(forward));
            t.gameObject.SetActive(true);
            printedAt[next] = now;
            next = (next + 1) % Prints;
        }

        // A gust that takes him away, or brings him back.
        public void Gust(Vector3 ground)
        {
            for (int i = 0; i < 16; i++)
            {
                Vector3 way3 = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward;
                Emit(snow, ground + way3 * 0.4f + Vector3.up * Random.Range(0.1f, 2f), way3 * 1.6f + Vector3.up * 0.7f);
            }
        }

        // Drifting snow around the player while he is hunted.
        public void Drift(bool on, Vector3 around)
        {
            if (on)
                drift.transform.position = around + Vector3.up * 1.8f;
            if (on == drifting)
                return;
            drifting = on;
            if (on)
                drift.Play();
            else
                drift.Stop();
        }

        static void Emit(ParticleSystem system, Vector3 at, Vector3 speed)
        {
            var p = new ParticleSystem.EmitParams { position = at, velocity = speed };
            system.Emit(p, 1);
        }

        public void Destroy()
        {
            if (root != null)
                Object.Destroy(root);
        }
    }
}
