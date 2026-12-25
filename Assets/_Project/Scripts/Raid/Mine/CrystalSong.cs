using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Raid
{
    // The crystals sing: for 60 s all of them shine, and whoever keeps watch in the grotto hears nothing else. One rare crystal
    // comes loose; it is searched like a crate, with the same button. Nobody took it when the song ends: it is gone.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class CrystalSong
    {
        public const float Seconds = 60f;
        const float FadeSeconds = 2f, SongEvery = 7f, ListenEvery = 1f, PaintEvery = 0.1f, Brighter = 2.6f;
        // nobody loses the crystal while he is working on it
        const float KeepWithin = 4.5f;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        // places for the rare one, all well inside the grotto and away from its exit
        public static readonly Vector3[] Places =
        {
            new Vector3(47f, 0f, -43f), new Vector3(55f, 0f, -55f), new Vector3(45f, 0f, -52f), new Vector3(54f, 0f, -41f)
        };

        // 0 to 1, how much brighter than usual the crystals are. For the ambience of the map.
        public static float Glow { get; private set; }

        readonly struct Shining
        {
            public readonly Renderer Renderer;
            public readonly int Index;
            public readonly Color Base;

            public Shining(Renderer renderer, int index, Color color)
            {
                Renderer = renderer;
                Index = index;
                Base = color;
            }
        }

        readonly struct Deaf
        {
            public readonly SquadBrain Squad;
            public readonly float Before;

            public Deaf(SquadBrain squad)
            {
                Squad = squad;
                Before = squad.Hearing;
            }
        }

        readonly Transform root;
        readonly List<Shining> shining = new List<Shining>();
        readonly List<Deaf> deaf = new List<Deaf>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Light[] lights = new Light[3];
        ParticleSystem sparks;
        LootContainer prize;
        Transform crystal;
        float t, nextSong, nextListen, nextPaint;
        bool broken, built;

        public bool Running { get; private set; }
        public Vector3 Place { get; private set; }
        public float Left => Running ? Mathf.Max(0f, Seconds - t) : 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Glow = 0f;

        public CrystalSong(Transform parent) => root = QuarryModels.Empty("Crystal Song", parent, Vector3.zero);

        // How bright after t seconds, 0 to 1.
        public static float Bright(float t) => t <= 0f || t >= Seconds ? 0f : Mathf.Clamp01(Mathf.Min(t, Seconds - t) / FadeSeconds);

        public static bool InGrotto(Vector3 at)
        {
            MinePlan.Chamber grotto = MinePlan.Of(MineZone.CrystalGrotto);
            float dx = (at.x - grotto.Center.x) / (grotto.Radius.x + 1f), dz = (at.z - grotto.Center.y) / (grotto.Radius.y + 1f);
            return dx * dx + dz * dz < 1f;
        }

        // False when the last crystal is still there, or there is no room for one.
        public bool Begin(System.Random random, EventLoot loot)
        {
            if (Running || prize != null && !prize.IsOpened || !Find(random, out Vector3 at))
                return false;
            Build();
            Drop();
            Place = at;
            Grow(at, random.Next(360), loot);
            t = nextSong = nextListen = nextPaint = 0f;
            Running = true;
            sparks.Play();
            return true;
        }

        static bool Find(System.Random random, out Vector3 at)
        {
            int first = random.Next(Places.Length);
            for (int i = 0; i < Places.Length; i++)
                if (QuarryModels.Stand(Places[(first + i) % Places.Length], 2f, out at) && ForestBodies.HasRoom(at))
                    return true;
            at = Vector3.zero;
            return false;
        }

        void Build()
        {
            if (built)
                return;
            built = true;
            MinePlan.Chamber grotto = MinePlan.Of(MineZone.CrystalGrotto);
            var middle = new Vector3(grotto.Center.x, 2.6f, grotto.Center.y);
            for (int i = 0; i < lights.Length; i++)
            {
                float a = i * Mathf.PI * 2f / lights.Length;
                lights[i] = PlaceModels.Lamp(root, "Crystal Light", middle + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 7f, i == 1 ? MineModels.Violet : MineModels.Crystal, 13f, 0f);
            }
            sparks = AbilityFx.Puffs("Crystal Sparks", root, true, MineModels.Crystal, 0.16f, 3.2f, 14f * Profile.GraphicsApplier.Knobs.ParticleDensity, 60);
            sparks.transform.position = middle + Vector3.down * 2.2f;
            ParticleSystem.ShapeModule shape = sparks.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(grotto.Radius.x * 1.5f, 0.3f, grotto.Radius.y * 1.5f);
            ParticleSystem.VelocityOverLifetimeModule rise = sparks.velocityOverLifetime;
            rise.enabled = true;
            rise.space = ParticleSystemSimulationSpace.World;
            rise.x = rise.z = new ParticleSystem.MinMaxCurve(0f);
            rise.y = new ParticleSystem.MinMaxCurve(0.7f);

            // whatever wears a crystal material that glows, all over the mine
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if (r is ParticleSystemRenderer)
                    continue;
                Material[] worn = r.sharedMaterials;
                for (int i = 0; i < worn.Length; i++)
                    if (worn[i] != null && worn[i].name.IndexOf("crystal", System.StringComparison.OrdinalIgnoreCase) >= 0 && worn[i].HasProperty(Emission))
                        shining.Add(new Shining(r, i, worn[i].GetColor(Emission)));
            }
        }

        // The rare one: a case of the map under the looks of a crystal.
        void Grow(Vector3 at, float yaw, EventLoot loot)
        {
            broken = false;
            crystal = MineModels.Make(MineContent.Crystal, root, at, yaw);
            if (crystal == null)
            {
                crystal = QuarryModels.Empty("Rare Crystal", root, at, yaw);
                for (int i = 0; i < 3; i++)
                    HazardParts.Box(crystal, "Shard", new Vector3((i - 1) * 0.4f, 0.6f + i % 2 * 0.3f, 0f), new Vector3(0.3f, 1.2f + i % 2 * 0.6f, 0.3f), i == 1 ? MineModels.Violet : MineModels.Crystal, true)
                        .transform.localRotation = Quaternion.Euler(0f, i * 30f, (1 - i) * 18f);
            }
            PlaceModels.Lamp(crystal, "Rare Light", at + Vector3.up * 1.4f, MineModels.Violet, 7f, 3f);
            prize = loot.Make(EventLoot.Weapons, at, Quaternion.Euler(0f, yaw, 0f), root);
            if (prize == null)
            {
                // a map without a case to copy: it only sings
                Drop();
                return;
            }
            prize.name = "Rare Crystal";
            foreach (Renderer r in prize.GetComponentsInChildren<Renderer>(true))
                r.enabled = false;
        }

        // Also after the song: the crystal may still be worked on, or lie there open.
        public void Tick(float dt, Health player)
        {
            if (Running)
                Sing(dt);
            if (prize == null)
                return;
            if (prize.IsOpened)
            {
                if (!broken)
                    Break();
            }
            else if (!Running && MineModels.Flat(prize.transform.position, player.transform.position) > KeepWithin)
                Drop();
        }

        void Sing(float dt)
        {
            t += dt;
            if (t >= Seconds)
            {
                Stop();
                return;
            }
            if (t >= nextSong && t < Seconds - 4f)
            {
                nextSong = t + SongEvery;
                Audio.Sfx.PlayFlat(MineSounds.Song, 0.15f + 0.6f * QuarryModels.Near(Place, 50f), 1.7f);
            }
            if (t >= nextListen)
            {
                nextListen = t + ListenEvery;
                Deafen();
            }
            Glow = Bright(t);
            float pulse = Glow * (0.8f + 0.2f * Mathf.Sin(t * 2.4f));
            foreach (Light light in lights)
                if (light != null)
                    light.intensity = 4f * pulse;
            if (t >= nextPaint)
            {
                nextPaint = t + PaintEvery;
                foreach (Shining one in shining)
                {
                    if (one.Renderer == null)
                        continue;
                    block.SetColor(Emission, one.Base * (1f + Brighter * pulse));
                    one.Renderer.SetPropertyBlock(block, one.Index);
                }
            }
        }

        // Squads that live in the grotto or walk into it.
        void Deafen()
        {
            for (int i = 0; i < SquadBrain.All.Count; i++)
            {
                SquadBrain squad = SquadBrain.All[i];
                if (squad == null || IsDeaf(squad) || !IsHere(squad))
                    continue;
                deaf.Add(new Deaf(squad));
                squad.Hearing = 0f;
            }
        }

        bool IsDeaf(SquadBrain squad)
        {
            for (int i = 0; i < deaf.Count; i++)
                if (deaf[i].Squad == squad)
                    return true;
            return false;
        }

        static bool IsHere(SquadBrain squad)
        {
            foreach (RangedEnemy member in squad.Members)
                if (member != null && member.Health != null && !member.Health.IsDead && InGrotto(member.transform.position))
                    return true;
            return false;
        }

        void Break()
        {
            broken = true;
            Vector3 at = prize.transform.position;
            Audio.Sfx.Play(MineSounds.CrystalBreak, at, 0.8f, 1.4f);
            CombatFx.Sparkle(at + Vector3.up);
            QuarryPuffs.Burst(at, 0.8f, MineModels.Crystal, 8, 1.2f);
            // a stump stays as long as something lies in it
            if (crystal != null)
                crystal.localScale = new Vector3(1f, 0.35f, 1f);
        }

        void Drop()
        {
            if (crystal != null)
                Object.Destroy(crystal.gameObject);
            if (prize != null)
                Object.Destroy(prize.gameObject);
            crystal = null;
            prize = null;
        }

        // Everything as before: ears, light, glow.
        public void Stop()
        {
            Running = false;
            Glow = 0f;
            foreach (Deaf one in deaf)
                if (one.Squad != null)
                    one.Squad.Hearing = one.Before;
            deaf.Clear();
            foreach (Shining one in shining)
                if (one.Renderer != null)
                    one.Renderer.SetPropertyBlock(null, one.Index);
            foreach (Light light in lights)
                if (light != null)
                    light.intensity = 0f;
            if (sparks != null)
                sparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
