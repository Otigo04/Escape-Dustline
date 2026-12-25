using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;
using Mark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // Cave-in: it rumbles, dust comes down, red circles fill for six seconds in a stretch of tunnel (CaveSpots), then the rocks
    // fall. They crumble again, no way stays shut. In the wall a seam of ore is left with a crate before it.
    public sealed class CaveIn
    {
        const float Damage = 70f, Throw = 8f;
        const float FallSeconds = 0.55f, FallFrom = 11f, LieSeconds = 2.4f, CrumbleSeconds = 0.7f, RumbleEvery = 1.5f;
        // near enough to be seen, not on top of him
        const float Nearest = 10f, Farthest = 45f;

        readonly Transform root;
        readonly HazardZone hand;
        readonly bool[] used = new bool[CaveSpots.All.Count];
        readonly List<int> choice = new List<int>();
        readonly HashSet<Health> struck = new HashSet<Health>();
        Mark[] marks = new Mark[0];
        Transform[] rocks = new Transform[0];
        CaveSpots.Spot spot;
        float t, nextRumble;
        int landed;
        bool uncovered;

        public bool Running { get; private set; }
        public Vector3 Place => spot != null ? spot.Middle : Vector3.zero;
        public Vector3 Beside { get; private set; }
        // seconds until the first rock, 0 when they fall
        public float Left => Running ? Mathf.Max(0f, CaveSpots.WarnSeconds - t) : 0f;

        public CaveIn(Transform parent)
        {
            root = QuarryModels.Empty("Cave-in", parent, Vector3.zero);
            hand = QuarryModels.Hand(root, "Cave-in Hits");
        }

        // False when every place near enough has come down already, or is too close to an exit.
        public bool Begin(Vector3 player, System.Random random, ExtractionZone[] exits)
        {
            if (Running)
                return false;
            choice.Clear();
            int nearest = -1;
            for (int i = 0; i < used.Length; i++)
            {
                if (used[i] || AtExit(CaveSpots.All[i], exits))
                    continue;
                float far = MineModels.Flat(CaveSpots.All[i].Middle, player);
                if (far >= Nearest && far <= Farthest)
                    choice.Add(i);
                if (nearest < 0 || far < MineModels.Flat(CaveSpots.All[nearest].Middle, player))
                    nearest = i;
            }
            if (nearest < 0)
                return false;
            int taken = choice.Count > 0 ? choice[random.Next(choice.Count)] : nearest;
            used[taken] = true;
            spot = CaveSpots.All[taken];
            Clear();
            Raise();
            Vector3 away = spot.Middle + spot.Way * 12f, back = spot.Middle - spot.Way * 12f;
            Beside = QuarryModels.Stand(away, 3f, out Vector3 at) || QuarryModels.Stand(back, 3f, out at) ? at : spot.Middle;
            t = nextRumble = 0f;
            landed = 0;
            uncovered = false;
            struck.Clear();
            Running = true;
            Audio.Sfx.Play(MineSounds.Crack, spot.Middle);
            return true;
        }

        static bool AtExit(CaveSpots.Spot spot, ExtractionZone[] exits)
        {
            foreach (ExtractionZone exit in exits)
                if (exit != null && MineModels.Flat(exit.transform.position, spot.Middle) < CaveSpots.FromExit)
                    return true;
            return false;
        }

        // One mark and one rock per circle, the rocks wait out of sight.
        void Raise()
        {
            int count = spot.Circles.Length;
            marks = new Mark[count];
            rocks = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                marks[i] = Mark.Disc(QuarryModels.Red);
                rocks[i] = MineModels.Make(MineContent.Rock, root, spot.Circles[i], i * 67f);
                if (rocks[i] == null)
                {
                    rocks[i] = QuarryModels.Empty("Fallen Rock", root, spot.Circles[i], i * 67f);
                    HazardParts.Box(rocks[i], "Stone", Vector3.up * 0.7f, new Vector3(1.5f, 1.3f, 1.4f), MineModels.Rock);
                }
                rocks[i].gameObject.SetActive(false);
            }
        }

        public void Tick(float dt, EventLoot loot)
        {
            if (!Running)
                return;
            t += dt;
            if (t < CaveSpots.WarnSeconds && t >= nextRumble)
            {
                nextRumble = t + RumbleEvery;
                float near = QuarryModels.Near(spot.Middle, 32f);
                Audio.Sfx.Play(MineSounds.Rumble, spot.Middle, 0.6f, 0.7f);
                CombatFx.Shake(0.22f * near);
                foreach (Vector3 circle in spot.Circles)
                    QuarryPuffs.Burst(circle + Vector3.up * 2.4f, 1.2f, MineModels.Dust, 2, 0.8f);
            }
            for (int i = 0; i < rocks.Length; i++)
                Fall(i);
            while (landed < rocks.Length && t >= CaveSpots.At(landed))
                Land(landed++);
            if (!uncovered && landed == rocks.Length && t >= CaveSpots.At(rocks.Length - 1) + LieSeconds)
            {
                uncovered = true;
                Uncover(loot);
            }
            if (t < CaveSpots.At(rocks.Length - 1) + LieSeconds + CrumbleSeconds)
                return;
            Clear();
            Running = false;
        }

        void Fall(int i)
        {
            float at = CaveSpots.At(i);
            if (t < at)
                marks[i].ShowDisc(spot.Circles[i], CaveSpots.Radius, t / at);
            else
                marks[i].Hide();
            float fall = (t - (at - FallSeconds)) / FallSeconds;
            if (fall < 0f)
                return;
            if (!rocks[i].gameObject.activeSelf)
                rocks[i].gameObject.SetActive(true);
            if (fall < 1f)
            {
                rocks[i].position = spot.Circles[i] + Vector3.up * (FallFrom * (1f - fall * fall));
                return;
            }
            rocks[i].position = spot.Circles[i];
            float gone = Mathf.Clamp01((t - at - LieSeconds) / CrumbleSeconds);
            if (gone > 0f)
                rocks[i].localScale = Vector3.one * (1f - gone);
        }

        void Land(int i)
        {
            Vector3 at = spot.Circles[i];
            CombatFx.Shake(0.3f * QuarryModels.Near(at, 24f));
            QuarryPuffs.Burst(at, 1.6f, MineModels.Dust, 9, 1.6f);
            if (i % 3 == 0)
            {
                Audio.Sfx.Play(i == 0 ? MineSounds.Impact : MineSounds.Rumble, at);
                QuarryPuffs.Cloud(at + Vector3.up, 2.2f, MineModels.Dust, 2, 3.5f);
            }
            if (i == 0)
                NoiseBus.Emit(at, NoiseBus.Explosion);
            var bodies = Health.Active;
            for (int n = bodies.Count - 1; n >= 0; n--)
            {
                if (n >= bodies.Count)
                    continue;
                Health body = bodies[n];
                if (body == null || body.IsDead || struck.Contains(body) || !World.Storeys.Same(QuarryModels.Feet(body), 0f) || MineModels.Flat(body.transform.position, at) > CaveSpots.Radius)
                    continue;
                if (!hand.Strike(body, Damage))
                    continue;
                // one rock is enough
                struck.Add(body);
                if (body != null && !body.IsDead && !QuarryModels.IsBoss(body))
                    KnockbackReceiver.Throw(body.gameObject, BlastMath.ThrowDirection(at, body.transform.position, spot.Way) * Throw);
            }
            Destructible.BlastAll(at + Vector3.up * 0.2f, Damage, CaveSpots.Radius, hand.gameObject);
        }

        // The seam stays: ore at the foot of the wall, not solid, and the crate before it.
        void Uncover(EventLoot loot)
        {
            var along = new Vector3(spot.Out.z, 0f, -spot.Out.x);
            float yaw = Quaternion.LookRotation(-spot.Out).eulerAngles.y;
            Transform pile = MineModels.Make(MineContent.OrePile, root, spot.Seam - spot.Out * 0.5f, yaw);
            if (pile != null)
                pile.localScale = Vector3.one * 0.7f;
            for (int i = 0; i < 6; i++)
            {
                Transform block = HazardParts.Box(root, "Ore", Vector3.zero, new Vector3(0.5f, 0.35f + i % 3 * 0.18f, 0.4f), MineModels.Brass, i % 2 == 0).transform;
                block.SetPositionAndRotation(spot.Seam + along * ((i - 2.5f) * 0.55f) + Vector3.up * (0.3f + i * 5 % 4 * 0.24f), Quaternion.Euler(i * 23f, i * 41f, i * 17f));
            }
            for (int i = 0; i < 3; i++)
                MineModels.Make(MineContent.RockSmall, root, spot.Seam + along * ((i - 1) * 1.6f) + spot.Out * 0.25f, i * 97f);
            loot.Make(EventLoot.Weapons, spot.Crate, Quaternion.Euler(0f, yaw, 0f), null);
            CombatFx.Sparkle(spot.Crate + Vector3.up);
        }

        // Is somebody here under a rock that is still to come?
        public bool Threatens(Vector3 at)
        {
            if (!Running || landed >= rocks.Length)
                return false;
            foreach (Vector3 circle in spot.Circles)
                if (MineModels.Flat(circle, at) < CaveSpots.Radius + 0.4f)
                    return true;
            return false;
        }

        public void Stop()
        {
            Running = false;
            foreach (Mark mark in marks)
                mark?.Hide();
        }

        void Clear()
        {
            foreach (Mark mark in marks)
                mark?.Destroy();
            foreach (Transform rock in rocks)
                if (rock != null)
                    Object.Destroy(rock.gameObject);
            marks = new Mark[0];
            rocks = new Transform[0];
        }

        public void Destroy() => Clear();
    }
}
