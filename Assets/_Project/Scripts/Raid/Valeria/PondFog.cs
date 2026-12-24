using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Loot;
using Dustline.World;
using UnityEngine;

namespace Dustline.Raid
{
    // Fog climbs out of the pond and lies over the village. Nobody sees far in it, so it is the time to cross a street. At
    // the bank burns a lantern beside a smuggler's crate. When the fog lifts, both are gone.
    public sealed class PondFog : PlaceEvent
    {
        public const float Rise = 8f, Hold = 60f, Lift = 8f, Seconds = Rise + Hold + Lift;
        // how far enemies still see in the middle of it
        public const float Sight = 0.55f;
        const float SkyEvery = 0.25f, GustEvery = 9f;
        const int Puffs = 24;

        readonly System.Func<float> sight;
        readonly System.Func<SkyState, SkyState> mine;
        System.Func<SkyState, SkyState> inner;
        ParticleSystem fog;
        Transform lantern;
        LootContainer box;
        float t, nextSky, nextGust;
        bool used, over;

        public PondFog(PlaceDirector director) : base(director)
        {
            sight = () => SightAt(Thick(t));
            mine = Tint;
        }

        // 0..1: how thick it is
        public static float Thick(float t) => t < Rise + Hold ? Mathf.Clamp01(t / Rise) : Mathf.Clamp01(1f - (t - Rise - Hold) / Lift);
        public static float SightAt(float thick) => Mathf.Lerp(1f, Sight, thick);

        public override Vector3 Place => ValeriaEventPlan.Lantern;
        public override string Hud => Line("FOG LIFTS ", Seconds - t);
        public override bool HudAlarm => Seconds - t < 10f;

        public override bool Begin(Health player)
        {
            if (used)
                return false;
            Vector3 at = ValeriaEventPlan.Lantern;
            box = on.Crate(at, 60f);
            if (box == null)
                return false;
            used = Running = over = true;
            t = nextSky = nextGust = 0f;
            lantern = QuarryModels.Empty("Smuggler Lantern", on.transform, at + new Vector3(1.1f, 0f, 0.5f));
            HazardParts.Box(lantern, "Post", new Vector3(0f, 0.8f, 0f), new Vector3(0.09f, 1.6f, 0.09f), HazardParts.Dark);
            HazardParts.Box(lantern, "Flame", new Vector3(0f, 1.75f, 0f), new Vector3(0.26f, 0.32f, 0.26f), QuarryModels.Amber, true);
            PlaceModels.Lamp(lantern, "Lantern Light", at + new Vector3(1.1f, 1.8f, 0.5f), QuarryModels.Amber, 9f, 5f);

            FxAssets fx = FxAssets.Load();
            if (fx != null)
            {
                fog = AmbientParticles.Create(on.transform, "Pond Fog", at, 0f, 6f, 0.12f, 5f, new Color(0.86f, 0.9f, 0.92f, 0.2f), new Vector3(30f, 1f, 30f), fx.smoke, new Vector2(0.7f, 0.3f));
                ParticleSystem.MainModule main = fog.main;
                main.prewarm = false;
                main.maxParticles = Puffs;
            }
            inner = MapSky.Modifier;
            MapSky.Modifier = mine;
            RangedEnemy.SightScale = sight;
            return true;
        }

        public override void Tick(float dt, Health player)
        {
            if (!Running)
                return;
            t += dt;
            if (t >= Seconds)
            {
                Running = false;
                Clear();
                PlaceDirector.TakeBack(box);
                return;
            }
            float thick = Thick(t);
            if (fog != null)
            {
                // at first over the pond, then around the player, wherever he is
                Vector3 to = player.transform.position;
                to.y = 1f;
                fog.transform.position = Vector3.Lerp(ValeriaEventPlan.Lantern + Vector3.up, to, Mathf.Clamp01(t / Rise));
                ParticleSystem.EmissionModule emission = fog.emission;
                emission.rateOverTime = Puffs / 6f * thick * Profile.GraphicsApplier.Knobs.ParticleDensity;
            }
            if (t >= nextGust)
            {
                nextGust = t + GustEvery;
                Audio.Sfx.PlayFlat("whiteout_wind", 0.25f, 0.7f);
            }
            if (t >= nextSky)
            {
                nextSky = t + SkyEvery;
                if (DayNightCycle.Instance != null)
                    DayNightCycle.Instance.Refresh();
            }
        }

        SkyState Tint(SkyState s)
        {
            if (inner != null)
                s = inner(s);
            SkyState grey = s;
            grey.SunColor = Color.Lerp(s.SunColor, new Color(0.8f, 0.86f, 0.9f), 0.7f);
            grey.SunIntensity = s.SunIntensity * 0.6f;
            grey.ShadowStrength = s.ShadowStrength * 0.35f;
            return SkyState.Lerp(s, grey, Thick(t));
        }

        // Everything back as it was.
        void Clear()
        {
            if (!over)
                return;
            over = false;
            if (RangedEnemy.SightScale == sight)
                RangedEnemy.SightScale = () => 1f;
            // somebody may have put a new sky over ours, then ours only passes the light on
            t = Seconds;
            if (MapSky.Modifier == mine)
                MapSky.Modifier = inner;
            if (DayNightCycle.Instance != null)
                DayNightCycle.Instance.Refresh();
            if (fog != null)
            {
                ParticleSystem.EmissionModule emission = fog.emission;
                emission.rateOverTime = 0f;
            }
            if (lantern != null)
                Object.Destroy(lantern.gameObject);
        }

        public override void Stop()
        {
            base.Stop();
            Clear();
        }

        public override void Destroy()
        {
            // the map may have taken its own sky away already, so it is not put back
            if (over && MapSky.Modifier == mine)
                MapSky.Modifier = null;
            if (over && RangedEnemy.SightScale == sight)
                RangedEnemy.SightScale = () => 1f;
            over = false;
        }
    }
}
