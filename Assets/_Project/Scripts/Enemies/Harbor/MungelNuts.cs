using System;
using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Enemies
{
    // Coconuts on their way, each with a ring where it comes down. All glow and can be shot in the air. A golden one goes back
    // to the sender. Also the fruits that his drumming shakes out of the trees; the mango stays and heals whoever takes it.
    public sealed class MungelNuts
    {
        const float NutSize = 2.5f, FruitFrom = 11f, MangoSize = 1.9f, BackSpeed = 26f;

        sealed class Nut
        {
            public GroundMark Ring;
            public Transform Model, Gold;
            public Vector3 From, To, At;
            public float Leaves, Lands, Radius, Damage, High;
            public bool Flies, Golden, Mango, Back;
            public Transform Shown => Golden ? Gold : Model;
        }

        readonly List<Nut> nuts = new List<Nut>();
        readonly MungelThings things;
        readonly GameObject nutModel, goldModel;
        readonly GameObject owner;
        readonly Func<Vector3> sender;
        readonly Action returned;
        readonly Transform mango;
        float mangoUntil;

        // sender: where the golden one flies back to; returned: it is there.
        public MungelNuts(MungelThings things, GameObject nutModel, GameObject goldModel, GameObject mangoModel, GameObject owner, Func<Vector3> sender, Action returned)
        {
            this.things = things;
            this.nutModel = nutModel;
            this.goldModel = goldModel;
            this.owner = owner;
            this.sender = sender;
            this.returned = returned;
            mango = things.Make(mangoModel, "Mango");
            mango.localScale = Vector3.one * MangoSize;
            mango.gameObject.SetActive(false);
        }

        Nut Free()
        {
            foreach (Nut n in nuts)
                if (!n.Flies)
                    return n;
            var made = new Nut { Ring = GroundMark.Disc(AbilityFx.Danger), Model = things.Make(nutModel, "Coconut"), Gold = things.Make(goldModel, "Golden Coconut") };
            made.Model.localScale = made.Gold.localScale = Vector3.one * NutSize;
            made.Model.gameObject.SetActive(false);
            made.Gold.gameObject.SetActive(false);
            nuts.Add(made);
            return made;
        }

        public void Throw(Vector3 from, Vector3 to, float seconds, float radius, float damage, float high, bool golden = false)
        {
            Nut n = Free();
            n.From = n.At = from;
            n.To = to;
            n.Leaves = Time.time;
            n.Lands = Time.time + seconds;
            n.Radius = radius;
            n.Damage = damage;
            n.High = high;
            n.Golden = golden;
            n.Flies = true;
            n.Mango = n.Back = false;
            Place(n, 0f);
            n.Shown.gameObject.SetActive(true);
        }

        // Straight down out of the leaves. The mango hurts nobody.
        public void Drop(Vector3 ground, float seconds, float damage, bool isMango)
        {
            if (isMango)
            {
                mangoUntil = Time.time + seconds + MungelMath.MangoSeconds;
                mangoFalls = Time.time + seconds;
                mangoAt = ground;
                return;
            }
            Throw(ground + Vector3.up * FruitFrom, ground, seconds, MungelMath.FruitRadius, damage, 0f);
        }

        Vector3 mangoAt;
        float mangoFalls;

        static void Place(Nut n, float gone)
        {
            n.At = MungelMath.Arc(n.From, n.To, n.High, n.High > 0f ? gone : gone * gone);
            n.Shown.SetPositionAndRotation(n.At, Quaternion.Euler(gone * 520f, n.Leaves * 77f, gone * 260f));
        }

        public void Tick(Faction faction, float dt)
        {
            float now = Time.time;
            foreach (Nut n in nuts)
            {
                if (!n.Flies)
                    continue;
                if (n.Back)
                {
                    Vector3 goal = sender();
                    n.At = Vector3.MoveTowards(n.At, goal, BackSpeed * dt);
                    n.Shown.position = n.At;
                    if ((n.At - goal).sqrMagnitude > 0.2f)
                        continue;
                    Away(n);
                    CombatFx.Splinters(goal, DestructibleKind.Wood, new Color(1f, 0.8f, 0.25f));
                    returned();
                    continue;
                }
                float gone = Mathf.InverseLerp(n.Leaves, n.Lands, now);
                Place(n, gone);
                n.Ring.ShowDisc(n.To, n.Radius, gone);
                if (gone < 1f)
                    continue;
                Away(n);
                AbilityFx.HurtCircle(n.To, n.Radius, n.Damage, owner, faction, 4f);
                CombatFx.Shatter(n.To + Vector3.up * 0.3f, DestructibleKind.Wood, new Color(0.45f, 0.3f, 0.18f), 0.8f);
                CombatFx.Shake(0.18f, 0.06f);
                PaulingoFire.Sound("mungel_coconut_burst", "impact_wood", n.To, 0.8f, 0.8f);
            }
            TickMango(now);
        }

        void TickMango(float now)
        {
            bool there = now < mangoUntil && now >= mangoFalls - 1f;
            if (mango.gameObject.activeSelf != there)
                mango.gameObject.SetActive(there);
            if (!there)
                return;
            float fall = Mathf.Clamp01(1f - (mangoFalls - now)), high = FruitFrom * (1f - fall * fall);
            // it blinks before it is gone
            float left = mangoUntil - now, size = left < 2f && Mathf.Repeat(left, 0.4f) < 0.15f ? 0.75f : 1f;
            mango.SetPositionAndRotation(mangoAt + Vector3.up * (high + 0.06f * (1f + Mathf.Sin(now * 4f))), Quaternion.Euler(0f, now * 60f, 0f));
            mango.localScale = Vector3.one * (MangoSize * size);
            if (fall < 1f)
                return;
            for (int i = 0; i < Health.Active.Count; i++)
            {
                Health who = Health.Active[i];
                if (who.Team != Team.Player || who.IsDead || BossMath.FlatDistance(who.transform.position, mangoAt) > MungelMath.MangoReach)
                    continue;
                who.Heal(MungelMath.MangoHeals);
                CombatFx.Sparkle(mangoAt + Vector3.up * 0.5f);
                PaulingoFire.Sound("mungel_mango", "loot_reveal", mangoAt, 1f, 0.7f);
                mangoUntil = 0f;
                return;
            }
        }

        // The one in the air this shot means, burst or sent back. Null: none.
        public Vector3? Shot(Vector3 muzzle, Vector3 aim, float range, float toBody)
        {
            Nut best = null;
            float least = MungelMath.NutCone;
            foreach (Nut n in nuts)
            {
                if (!n.Flies || n.Back || n.High <= 0f || Mathf.InverseLerp(n.Leaves, n.Lands, Time.time) < MungelMath.NutShotFrom)
                    continue;
                Vector3 to = n.At - muzzle;
                to.y = 0f;
                // one that comes down on him is met wherever he aims at his thrower
                float angle = to.magnitude < 1.6f ? Mathf.Min(6f, Vector3.Angle(aim, to)) : Vector3.Angle(aim, to);
                if (to.magnitude > range || angle >= least || angle > toBody + 3f)
                    continue;
                least = angle;
                best = n;
            }
            if (best == null)
                return null;
            Vector3 at = best.At;
            CombatFx.Splinters(at, DestructibleKind.Wood, best.Golden ? new Color(1f, 0.8f, 0.25f) : new Color(0.95f, 0.93f, 0.86f));
            PaulingoFire.Sound(best.Golden ? "mungel_golden_nut" : "mungel_coconut_burst", "impact_wood", at, best.Golden ? 1.5f : 1.1f);
            best.Ring.Hide();
            if (best.Golden)
                best.Back = true;
            else
                Away(best);
            return at;
        }

        static void Away(Nut n)
        {
            n.Flies = n.Back = false;
            n.Ring.Hide();
            n.Shown.gameObject.SetActive(false);
        }

        public void Clear()
        {
            foreach (Nut n in nuts)
                Away(n);
            mangoUntil = 0f;
            if (mango != null)
                mango.gameObject.SetActive(false);
        }

        public void Destroy()
        {
            foreach (Nut n in nuts)
                n.Ring.Destroy();
        }
    }
}
