using System;
using UnityEngine;

namespace Dustline.Fx
{
    // Sound effects made from noise and sine waves at runtime, so the game has gun sounds without audio files.
    // Every clip is a few thousand samples, built once on first use. Replace them with real recordings later: only
    // CombatFx.Play(...) uses these clips.
    public static class FxSynth
    {
        public const int SampleRate = 24000;

        public enum Sound
        {
            ShotPistol, ShotRevolver, ShotSmg, ShotRifle, ShotEnemy,
            ImpactWorld, ImpactBody, PlayerHurt, EnemyDeath, Casing,
            ContainerOpen, Reveal, Rustle, Whoosh, Heartbeat, Streak,
            Explosion, Reload, DryFire
        }

        public static AudioClip Create(Sound sound)
        {
            switch (sound)
            {
                case Sound.ShotPistol: return Gun("shot_pistol", 0.24f, 150f, 0.9f, 0.55f, 26f);
                case Sound.ShotRevolver: return Gun("shot_revolver", 0.36f, 105f, 1.0f, 0.75f, 17f);
                case Sound.ShotSmg: return Gun("shot_smg", 0.14f, 190f, 0.7f, 0.4f, 38f);
                case Sound.ShotRifle: return Gun("shot_rifle", 0.46f, 90f, 1.0f, 0.95f, 13f);
                case Sound.ShotEnemy: return Gun("shot_enemy", 0.3f, 120f, 0.8f, 0.2f, 20f);
                case Sound.ImpactWorld: return Impact("impact_world", 0.13f, 1500f, 0.5f, 70f);
                case Sound.ImpactBody: return Impact("impact_body", 0.2f, 120f, 0.9f, 28f);
                case Sound.PlayerHurt: return Hurt();
                case Sound.EnemyDeath: return Death();
                case Sound.ContainerOpen: return Creak();
                case Sound.Reveal: return Ding();
                case Sound.Rustle: return Rustle();
                case Sound.Whoosh: return Whoosh();
                case Sound.Heartbeat: return Heartbeat();
                case Sound.Streak: return Streak();
                case Sound.Explosion: return Gun("explosion", 1.1f, 46f, 1.2f, 0.85f, 4.2f);
                case Sound.Reload: return Clicks("reload", 0.55f, 0.02f, 0.3f, 0.42f);
                case Sound.DryFire: return Clicks("dry_fire", 0.12f, 0.01f);
                default: return Casing();
            }
        }

        // Short metallic clicks at the given times (magazine out, magazine in, slide).
        static AudioClip Clicks(string name, float seconds, params float[] times)
        {
            var rng = new System.Random(name.GetHashCode());
            return Build(name, seconds, (t, i) =>
            {
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float value = 0f;
                foreach (float at in times)
                {
                    float d = t - at;
                    if (d >= 0f)
                        value += (noise * 0.35f + Mathf.Sin(2f * Mathf.PI * 2100f * d) * 0.3f) * Mathf.Exp(-d * 140f);
                }

                return value;
            });
        }

        // A gunshot: a sharp crack of high noise, a low thump that sinks in pitch, and a short rumbling tail.
        static AudioClip Gun(string name, float seconds, float thumpHz, float thumpAmount, float crackAmount, float decay)
        {
            var rng = new System.Random(name.GetHashCode());
            return Build(name, seconds, (t, i) =>
            {
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float crack = noise * Mathf.Exp(-t * decay * 3.2f) * crackAmount;
                float thump = Mathf.Sin(2f * Mathf.PI * (thumpHz * (1f + 1.4f * Mathf.Exp(-t * 40f))) * t) * Mathf.Exp(-t * decay) * thumpAmount;
                float tail = noise * Mathf.Exp(-t * decay * 0.8f) * 0.18f;
                return crack + thump + tail;
            });
        }

        static AudioClip Impact(string name, float seconds, float hz, float amount, float decay)
        {
            var rng = new System.Random(name.GetHashCode());
            return Build(name, seconds, (t, i) =>
            {
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float tone = Mathf.Sin(2f * Mathf.PI * hz * t) * Mathf.Exp(-t * decay) * amount;
                return tone + noise * Mathf.Exp(-t * decay * 1.2f) * 0.35f;
            });
        }

        // The player takes a hit: a heavy thud with a short ringing tone on top.
        static AudioClip Hurt()
        {
            var rng = new System.Random(77);
            return Build("player_hurt", 0.42f, (t, i) =>
            {
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float thud = Mathf.Sin(2f * Mathf.PI * (70f + 90f * Mathf.Exp(-t * 18f)) * t) * Mathf.Exp(-t * 9f);
                float ring = Mathf.Sin(2f * Mathf.PI * 520f * t) * Mathf.Exp(-t * 14f) * 0.25f;
                return thud * 0.9f + ring + noise * Mathf.Exp(-t * 35f) * 0.4f;
            });
        }

        // An enemy goes down: a deep boom that falls in pitch plus a burst of noise.
        static AudioClip Death()
        {
            var rng = new System.Random(99);
            return Build("enemy_death", 0.6f, (t, i) =>
            {
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float boom = Mathf.Sin(2f * Mathf.PI * (55f + 120f * Mathf.Exp(-t * 12f)) * t) * Mathf.Exp(-t * 6f);
                return boom * 0.9f + noise * Mathf.Exp(-t * 14f) * 0.45f;
            });
        }

        // A lid swings open: a creaking squeal that sinks in pitch, a click at the start and a soft thud at the end.
        static AudioClip Creak()
        {
            var rng = new System.Random(55);
            return Build("container_open", 0.55f, (t, i) =>
            {
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float squeal = Mathf.Sin(2f * Mathf.PI * (520f - 330f * t / 0.55f + 25f * Mathf.Sin(t * 60f)) * t) * Mathf.Clamp01(1f - t / 0.5f) * 0.22f;
                float click = noise * Mathf.Exp(-t * 90f) * 0.5f;
                float thud = Mathf.Sin(2f * Mathf.PI * 70f * (t - 0.38f)) * Mathf.Exp(-(t - 0.38f) * 30f) * (t > 0.38f ? 0.55f : 0f);
                return squeal + click + thud;
            });
        }

        // An item shows up: a bright two-tone chime.
        static AudioClip Ding()
        {
            return Build("reveal", 0.42f, (t, i) =>
                (Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.3f + Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.12f)
                * Mathf.Exp(-t * 9f));
        }

        // Hands rummaging: rustling noise that swells in pulses.
        static AudioClip Rustle()
        {
            var rng = new System.Random(31);
            return Build("rustle", 0.5f, (t, i) =>
            {
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float pulse = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * 2f * Mathf.PI * 4.5f));
                return noise * pulse * 0.3f * Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((0.5f - t) / 0.08f);
            });
        }

        // The dodge: air rushing past, a noise band that sweeps up and fades.
        static AudioClip Whoosh()
        {
            var rng = new System.Random(12);
            float lp = 0f;
            return Build("whoosh", 0.34f, (t, i) =>
            {
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float k = Mathf.Lerp(0.08f, 0.5f, t / 0.34f);       // the low-pass opens: the sound brightens
                lp += (noise - lp) * k;
                float env = Mathf.Sin(Mathf.Clamp01(t / 0.34f) * Mathf.PI);
                return lp * env * 1.6f;
            });
        }

        // Low health: two soft thumps (lub-dub).
        static AudioClip Heartbeat()
        {
            return Build("heartbeat", 0.55f, (t, i) =>
            {
                float a = Mathf.Sin(2f * Mathf.PI * 55f * t) * Mathf.Exp(-t * 22f);
                float tb = t - 0.2f;
                float b = tb > 0f ? Mathf.Sin(2f * Mathf.PI * 48f * tb) * Mathf.Exp(-tb * 24f) * 0.75f : 0f;
                return (a + b) * 0.95f;
            });
        }

        // A kill streak: a short rising two-note blip.
        static AudioClip Streak()
        {
            return Build("streak", 0.3f, (t, i) =>
            {
                float f = t < 0.1f ? 660f : 990f;
                return Mathf.Sign(Mathf.Sin(2f * Mathf.PI * f * t)) * 0.18f * Mathf.Exp(-(t % 0.1f) * 14f) * Mathf.Exp(-t * 3f);
            });
        }

        static AudioClip Casing()
        {
            return Build("casing", 0.09f, (t, i) =>
                (Mathf.Sin(2f * Mathf.PI * 3300f * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * 4700f * t)) * Mathf.Exp(-t * 60f) * 0.22f);
        }

        static AudioClip Build(string name, float seconds, Func<float, int, float> sample)
        {
            int count = Mathf.CeilToInt(seconds * SampleRate);
            var data = new float[count];
            float lowpass = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float s = sample(t, i);
                // a gentle low-pass keeps the noise from hissing on phone speakers
                lowpass += (s - lowpass) * 0.75f;
                // fade in over 1 ms and out at the end: no clicks
                float fade = Mathf.Clamp01(i / 24f) * Mathf.Clamp01((count - i) / 48f);
                data[i] = Mathf.Clamp(lowpass * fade, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
