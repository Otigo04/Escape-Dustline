using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Raid
{
    // The curtain rises: music in the theatre, the curtain goes up, and the trap door of the stage lifts the treasure of the
    // prop room up. It stands there as long as the music plays, and nobody hears a shot within its reach. What nobody has
    // opened by the end sinks again. Nothing gets shut, so nobody is locked in and the stage can be walked at any time.
    public sealed class OperaNight
    {
        public const float Seconds = 75f, MuteRadius = 30f;
        const float CurtainSeconds = 4f, LiftAfter = 2f, LiftSeconds = 3f, LiftDepth = 2f, MusicEvery = 5f, CurtainWithin = 26f;
        // from the middle of the stage, along the curtain
        static readonly float[] LootAt = { 0f, -2.6f, 2.6f };

        // One half of the curtain. Hangs from its upper edge, whatever its pivot is.
        sealed class Curtain
        {
            public Transform Cloth;
            public Renderer Look;
            public float Top;
            public Vector3 Scale;
        }

        readonly Transform parent;
        readonly List<Curtain> curtains = new List<Curtain>();
        readonly List<LootContainer> treasure = new List<LootContainer>();
        readonly List<Vector3> stands = new List<Vector3>();
        Light light;
        float t, up, nextMusic;
        bool stocked;

        public bool Running { get; private set; }
        public float Left => Running ? Mathf.Max(0f, Seconds - t) : 0f;
        public static Vector3 Place => OldTownLayout.FindEvent(OldTownEventPlan.SpotOf(OldTownEvent.OperaNight)).Position;
        // in the hall, before the stage
        public static Vector3 Beside => Place + new Vector3(-9f, 0f, 0f);

        public OperaNight(Transform parent)
        {
            this.parent = parent;
            var found = new List<Transform>();
            ForestModels.InScene("Anim_Curtain", Place, CurtainWithin, found);
            foreach (Transform cloth in found)
            {
                if (cloth.parent != null && cloth.parent.name.StartsWith("Anim_Curtain", System.StringComparison.Ordinal))
                    continue;
                Renderer look = cloth.GetComponentInChildren<Renderer>(true);
                if (look != null)
                    curtains.Add(new Curtain { Cloth = cloth, Look = look, Top = look.bounds.max.y, Scale = cloth.localScale });
            }
        }

        public void Begin(EventLoot loot)
        {
            t = nextMusic = 0f;
            Running = true;
            NoiseBus.MuteAround(Place, MuteRadius, Seconds);
            OldTownSounds.Play("curtain_run", Place + Vector3.up * 2f);
            if (light == null && Profile.GraphicsApplier.Knobs.EffectLights != Profile.EffectLights.None)
                light = ForestModels.Lamp(parent, "Stage Light", Place + new Vector3(-2f, 5f, 0f), OldTownModels.Window, 14f, 0f);
            // once a raid; a second time (cheats) lifts what is left
            if (stocked)
                return;
            stocked = true;
            for (int i = 0; i < LootAt.Length; i++)
            {
                Vector3 at = Place + new Vector3(1.5f, 0f, LootAt[i]);
                // the stage may be higher than the hall
                if (Physics.Raycast(at + Vector3.up * 2.5f, Vector3.down, out RaycastHit hit, 4f, ~0, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<Health>() == null)
                    at.y = hit.point.y;
                LootContainer made = loot.Make(i == 0 ? EventLoot.Weapons : EventLoot.Crate, at + Vector3.down * LiftDepth, Quaternion.Euler(0f, 270f, 0f), null);
                if (made == null)
                    continue;
                made.gameObject.SetActive(false);
                treasure.Add(made);
                stands.Add(at);
            }
        }

        // 0 down, 1 on the stage, at this second of the event.
        public static float Lifted(float t) => Mathf.SmoothStep(0f, 1f, (t - LiftAfter) / LiftSeconds) * (1f - Mathf.SmoothStep(0f, 1f, (t - Seconds + LiftSeconds) / LiftSeconds));

        // 0 closed, 1 up
        public static float Raised(float t) => Mathf.SmoothStep(0f, 1f, t / CurtainSeconds) * (1f - Mathf.SmoothStep(0f, 1f, (t - Seconds + CurtainSeconds) / CurtainSeconds));

        public void Tick(float dt)
        {
            if (!Running)
                return;
            float before = t;
            t = Mathf.Min(Seconds, t + dt);
            Raise(Raised(t));
            Lift(Lifted(t));
            if (before < LiftAfter && t >= LiftAfter)
                OldTownSounds.Play("stage_lift", Place);
            if (before < Seconds - CurtainSeconds && t >= Seconds - CurtainSeconds)
                OldTownSounds.Play("curtain_run", Place + Vector3.up * 2f);
            if (light != null)
                light.intensity = Raised(t) * 5f;
            if (t >= nextMusic && t < Seconds - 2f)
            {
                nextMusic = t + MusicEvery;
                OldTownSounds.Play("opera_music", Place + Vector3.up * 2f);
            }
            if (t >= Seconds)
                Running = false;
        }

        void Raise(float share)
        {
            if (up == share)
                return;
            up = share;
            foreach (Curtain c in curtains)
            {
                if (c.Cloth == null)
                    continue;
                c.Cloth.localScale = new Vector3(c.Scale.x, c.Scale.y * Mathf.Lerp(1f, 0.12f, share), c.Scale.z);
                // back up to the rail it hangs from
                c.Cloth.position += Vector3.up * (c.Top - c.Look.bounds.max.y);
            }
        }

        void Lift(float share)
        {
            for (int i = 0; i < treasure.Count; i++)
            {
                LootContainer crate = treasure[i];
                // what is open stays where it is
                if (crate == null || crate.IsOpened)
                    continue;
                bool there = share > 0.01f;
                if (crate.gameObject.activeSelf != there)
                    crate.gameObject.SetActive(there);
                bool arrives = share >= 1f && crate.transform.position.y < stands[i].y - 0.001f;
                crate.transform.position = stands[i] + Vector3.down * (LiftDepth * (1f - share));
                if (arrives)
                    CombatFx.Sparkle(stands[i] + Vector3.up * 0.6f);
            }
        }
    }
}
