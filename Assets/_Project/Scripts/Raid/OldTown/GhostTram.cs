using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    public enum TramPhase { Quiet, Warning, Running }

    // When the ghost tram runs: every 75 s from the west end to just before the exit, where it dissolves.
    public static class GhostTramTimes
    {
        public const float Every = 75f, Warn = 10f, First = 40f;
        public const float Speed = 13f, Length = 14f, HalfWidth = 1.3f;
        // it never reaches the exit Last Line (x 55.5 to 60.5): there one stands on the track and waits
        public const float FromX = -64f, UntilX = 52f;

        public static float RunSeconds => (UntilX - FromX) / Speed;

        // seconds: since the start of the raid. nose: x of its front while it runs. left: of the warning.
        public static TramPhase At(float seconds, out float nose, out float left)
        {
            nose = FromX;
            left = 0f;
            float t = seconds - First;
            if (t < -Warn)
                return TramPhase.Quiet;
            t = t < 0f ? t + Every : Mathf.Repeat(t, Every);
            if (t < RunSeconds)
            {
                nose = FromX + Speed * t;
                return TramPhase.Running;
            }
            left = Every - t;
            return left <= Warn ? TramPhase.Warning : TramPhase.Quiet;
        }

        // Is a body at x, z in front of the nose, or a little behind it (a slow frame)?
        public static bool Hits(float nose, float x, float z)
        {
            float ahead = x - nose;
            return ahead < 0.5f && ahead > -2.5f && x < UntilX && Mathf.Abs(z - OldTownPlan.TunnelTrackZ) < HalfWidth + 0.45f;
        }
    }

    // The tram that still runs down here, with nobody in it. The rails glow and a bell rings before it comes. It hits
    // everybody on the track, whatever side he is on, but only while the player is down here to see it.
    public sealed class GhostTram
    {
        public const float Damage = 90f;
        const float BellEvery = 0.9f, Gauge = 0.72f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color Glow = new Color(1f, 0.2f, 0.1f);

        readonly Transform tram;
        readonly HazardZone striker;
        readonly Light lamp;
        readonly LineRenderer[] rails = new LineRenderer[2];
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly List<Health> hit = new List<Health>(8);
        float time, nextBell;
        bool shown, ran;

        public TramPhase Phase { get; private set; }

        public GhostTram(Transform parent)
        {
            // its front (-z) looks east
            tram = OldTownModels.Make(OldTownContent.Tram, parent, Vector3.zero, -90f);
            if (tram == null)
            {
                tram = QuarryModels.Empty(OldTownContent.Tram, parent, Vector3.zero, -90f);
                HazardParts.Box(tram, "Body", new Vector3(0f, 1.1f, 0f), new Vector3(2.6f, 1.5f, GhostTramTimes.Length), OldTownPathParts.Cream);
                HazardParts.Box(tram, "Windows", new Vector3(0f, 2.3f, 0f), new Vector3(2.5f, 0.9f, GhostTramTimes.Length - 0.4f), OldTownPathParts.TunnelGreen, true);
                HazardParts.Box(tram, "Roof", new Vector3(0f, 3.1f, 0f), new Vector3(2.6f, 0.6f, GhostTramTimes.Length), OldTownPathParts.Brick);
            }
            tram.name = "Ghost Tram";
            foreach (Renderer r in tram.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tram.gameObject.SetActive(false);
            striker = QuarryModels.Hand(parent, "Ghost Tram Hits");
            lamp = ForestModels.Lamp(parent, "Ghost Tram Lamp", Vector3.zero, OldTownPathParts.TunnelGreen, 16f, 7f);
            lamp.enabled = false;

            FxAssets fx = FxAssets.Load();
            for (int i = 0; i < rails.Length; i++)
            {
                rails[i] = HazardParts.Line(parent, "Rail Glow", fx != null ? fx.solid : null, 0.12f);
                rails[i].positionCount = 2;
                rails[i].enabled = false;
                float z = OldTownPlan.TunnelTrackZ + (i == 0 ? -Gauge : Gauge);
                rails[i].SetPosition(0, new Vector3(GhostTramTimes.FromX, 0.24f, z));
                rails[i].SetPosition(1, new Vector3(GhostTramTimes.UntilX, 0.24f, z));
            }
        }

        // below: the player is in the tunnel. taken: the last tram is on its way to him and needs the track.
        public void Tick(float dt, Health player, bool below, bool taken)
        {
            time += dt;
            Phase = GhostTramTimes.At(time, out float nose, out float left);
            bool runs = Phase == TramPhase.Running;
            if (!below || taken || Phase == TramPhase.Quiet)
            {
                Hide(below && ran);
                return;
            }

            Show(runs, nose, left);
            if (Time.time >= nextBell)
            {
                nextBell = Time.time + BellEvery;
                float x = Mathf.Clamp(player.transform.position.x, GhostTramTimes.FromX, GhostTramTimes.UntilX);
                OldTownPathSounds.Play(OldTownPathSounds.TramBell, new Vector3(runs ? nose : x, 1.5f, OldTownPlan.TunnelTrackZ), runs ? 1f : Mathf.Lerp(0.9f, 0.4f, left / GhostTramTimes.Warn));
            }
            if (!runs)
                return;
            if (!ran)
            {
                ran = true;
                hit.Clear();
                OldTownPathSounds.Play(OldTownPathSounds.TramRun, new Vector3(nose, 1.5f, OldTownPlan.TunnelTrackZ));
            }
            Sweep(nose, player);
        }

        void Show(bool runs, float nose, float left)
        {
            shown = true;
            if (tram.gameObject.activeSelf != runs)
                tram.gameObject.SetActive(runs);
            if (runs)
                tram.position = new Vector3(nose - GhostTramTimes.Length * 0.5f, 0f, OldTownPlan.TunnelTrackZ);
            lamp.enabled = true;
            lamp.transform.position = new Vector3(nose + 1.2f, 2f, OldTownPlan.TunnelTrackZ);
            lamp.intensity = runs ? 7f : Mathf.Lerp(7f, 0.5f, left / GhostTramTimes.Warn);
            bool beat = Mathf.Repeat(Time.time, 0.5f) < 0.3f;
            block.SetColor(BaseColor, beat ? Glow : Glow * 0.45f);
            foreach (LineRenderer rail in rails)
            {
                rail.enabled = true;
                rail.SetPropertyBlock(block);
            }
        }

        void Hide(bool dissolves)
        {
            ran = false;
            if (!shown)
                return;
            shown = false;
            tram.gameObject.SetActive(false);
            lamp.enabled = false;
            foreach (LineRenderer rail in rails)
                rail.enabled = false;
            if (!dissolves)
                return;
            for (int i = 0; i < 5; i++)
                QuarryPuffs.Burst(new Vector3(GhostTramTimes.UntilX - i * GhostTramTimes.Length / 4f, 1f, OldTownPlan.TunnelTrackZ), 1.2f, new Color(0.6f, 1f, 0.85f, 0.5f), 5);
        }

        void Sweep(float nose, Health player)
        {
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || hit.Contains(body) || !body.TryGetComponent(out CharacterController _))
                    continue;
                Vector3 p = body.transform.position;
                if (!GhostTramTimes.Hits(nose, p.x, p.z))
                    continue;
                hit.Add(body);
                float side = Aside(body.transform);
                if (!striker.Strike(body, Damage))
                    continue;
                KnockbackReceiver.Throw(body.gameObject, new Vector3(4f, 0f, side * 6f));
                if (body == player)
                    CombatFx.Shake(0.8f);
            }
        }

        // Beside the track, on the side he is on when there is room. Where he is when there is none: a ghost runs through him.
        static float Aside(Transform body)
        {
            Vector3 p = body.position;
            float side = p.z < OldTownPlan.TunnelTrackZ ? -1f : 1f;
            for (int i = 0; i < 2; i++, side = -side)
            {
                var at = new Vector3(p.x, 0f, OldTownPlan.TunnelTrackZ + side * (GhostTramTimes.HalfWidth + 0.75f));
                if (!OldTownPathParts.Floor(at, out Vector3 ground) || !ForestBodies.HasRoom(ground))
                    continue;
                QuarryModels.PutDown(body, ground);
                return side;
            }
            return side;
        }

        // The raid is over: nothing runs over a body that lies there.
        public void Stop() => Hide(false);
    }
}
