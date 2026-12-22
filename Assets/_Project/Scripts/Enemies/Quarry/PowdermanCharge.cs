using System;
using Dustline.Characters;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Enemies
{
    // Dynamite with a ring on the ground that fills until it goes off: thrown, or standing in a drill hole. Each boss owns
    // some and uses them again. What has left his hand goes off, whatever happens to him.
    public sealed class PowdermanCharge : MonoBehaviour
    {
        const float ArcHeight = 2.6f, FuseEvery = 0.09f;
        static readonly Color Stone = new Color(0.78f, 0.7f, 0.54f);

        GroundMark ring;
        Transform model;
        GameObject source;
        Faction side;
        Action wentOff;
        Vector3 ground, hand;
        float radius, damage, shove, starts, booms, flies, lands, nextSpark, size;
        bool held, flying, drilled;

        public bool Idle { get; private set; } = true;

        public static PowdermanCharge Create(GameObject look, float scale)
        {
            var go = new GameObject("Powderman Charge");
            var charge = go.AddComponent<PowdermanCharge>();
            charge.ring = GroundMark.Disc(AbilityFx.Danger);
            charge.size = CharacterVisual.ModelScale * scale;
            charge.model = new GameObject("Stick").transform;
            charge.model.SetParent(go.transform, false);
            if (look != null)
            {
                Instantiate(look, charge.model);
                foreach (Collider c in charge.model.GetComponentsInChildren<Collider>())
                    Destroy(c);
            }
            else
            {
                EnemyAccents.Part(charge.model, "Block", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.14f, 0.16f, 0.14f), new Color(0.78f, 0.27f, 0.18f));
            }
            go.SetActive(false);
            return charge;
        }

        // The ring lies there from now on. warn: seconds until it goes off, wait: until it is shown at all.
        public void Arm(Vector3 floor, float reach, float hurt, float push, float wait, float warn, GameObject owner, Faction faction, bool inHole, Action boom = null)
        {
            ground = floor;
            radius = reach;
            damage = hurt;
            shove = push;
            starts = Time.time + wait;
            booms = Time.time + warn;
            source = owner;
            side = faction;
            wentOff = boom;
            drilled = inHole;
            held = !inHole;
            flying = false;
            Idle = false;
            model.gameObject.SetActive(inHole && wait <= 0f);
            model.localScale = Vector3.one * size;
            if (inHole)
                model.SetPositionAndRotation(ground + Vector3.up * 0.12f, Quaternion.identity);
            gameObject.SetActive(true);
        }

        // Leaves the hand and lies there after this time. scale: a bigger bundle.
        public void Fly(Vector3 from, float seconds, float scale = 1f)
        {
            if (Idle || !held)
                return;
            held = false;
            flying = true;
            hand = from;
            flies = Time.time;
            lands = flies + Mathf.Max(0.1f, seconds);
            model.localScale = Vector3.one * (size * scale);
            model.gameObject.SetActive(true);
        }

        // He was stopped: only what is still in his hand is taken back.
        public void Cancel()
        {
            if (held)
                Vanish();
        }

        public void Vanish()
        {
            Idle = true;
            held = flying = false;
            wentOff = null;
            ring.Hide();
            gameObject.SetActive(false);
        }

        void OnDestroy() => ring?.Destroy();

        void Update()
        {
            float now = Time.time;
            if (Idle || now < starts)
                return;
            if (drilled && !model.gameObject.activeSelf)
            {
                model.gameObject.SetActive(true);
                CombatFx.Splinters(ground + Vector3.up * 0.1f, DestructibleKind.Sandbag, Stone);
            }
            if (now >= booms)
            {
                GoOff();
                return;
            }
            ring.ShowDisc(ground, radius, Mathf.InverseLerp(starts, booms, now));
            if (flying)
            {
                float t = Mathf.InverseLerp(flies, lands, now);
                Vector3 p = Vector3.Lerp(hand, ground + Vector3.up * 0.12f, t);
                p.y += 4f * ArcHeight * t * (1f - t);
                model.SetPositionAndRotation(p, Quaternion.Euler(90f + 620f * (1f - t), 40f, 0f));
            }
            if (!held && !drilled && now >= nextSpark)
            {
                nextSpark = now + FuseEvery;
                CombatFx.FuseBurn(model.position);
            }
        }

        void GoOff()
        {
            Action after = wentOff;
            Vector3 at = ground;
            bool small = drilled;
            Vanish();
            AbilityFx.HurtCircle(at, radius, damage, source, side, shove);
            Destructible.BlastAll(at + Vector3.up * 0.4f, damage, radius, source);
            if (small)
            {
                // seven of them in a second: earth and one ring each, not seven fireballs
                CombatFx.Shatter(at, DestructibleKind.Sandbag, Stone, 1.5f);
                CombatFx.FuseBurn(at + Vector3.up * 0.4f);
                CombatFx.PlaySound(FxSynth.Sound.Explosion, at, 0.55f, 1.25f);
                CombatFx.Shake(0.14f, 0.05f);
            }
            else
            {
                CombatFx.Explosion(at + Vector3.up * 0.3f, radius);
            }
            after?.Invoke();
        }
    }
}
