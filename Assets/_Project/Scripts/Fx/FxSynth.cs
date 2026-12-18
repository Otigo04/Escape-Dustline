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
            ImpactWorld, ImpactBody, PlayerHurt, EnemyDeath, Casing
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
                default: return Casing();
            }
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
