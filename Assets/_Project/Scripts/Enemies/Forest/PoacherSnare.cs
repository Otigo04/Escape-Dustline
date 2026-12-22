using Dustline.Characters;
using Dustline.Combat;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.Enemies
{
    // One thrown bear trap. In Blackpine Forest the trap that lies there afterwards belongs to the map (ForestTraps); on
    // every other map it is this one: a ring for the warning, then it snaps once.
    public sealed class PoacherSnare
    {
        public const float Radius = 0.9f;
        const float Flight = 0.5f, Height = 2f, LiesSeconds = 12f;

        readonly GroundMark ring = GroundMark.Disc(AbilityFx.Danger);
        readonly Transform model;
        Vector3 from, spot;
        float start;
        bool ownRing;

        public bool Active { get; private set; }

        public PoacherSnare(GameObject look, float scale)
        {
            if (look == null)
                return;
            model = new GameObject("Thrown Trap").transform;
            Transform t = Object.Instantiate(look, model).transform;
            // turns about its middle, not about the chain
            t.localPosition += Vector3.up * 0.15f;
            foreach (Collider c in model.GetComponentsInChildren<Collider>())
                Object.Destroy(c);
            model.localScale = Vector3.one * (CharacterVisual.ModelScale * scale);
            model.gameObject.SetActive(false);
        }

        // False: no room for a trap there, nothing flies.
        public bool Throw(Vector3 hand, Vector3 ground)
        {
            ownRing = ForestTraps.Current == null;
            if (!ownRing && !ForestTraps.Throw(ground, PoacherMath.SnareWarn))
                return false;
            from = hand;
            spot = ground;
            start = Time.time;
            Active = true;
            if (model != null)
                model.gameObject.SetActive(true);
            return true;
        }

        public void Tick(GameObject source, Faction side)
        {
            if (!Active)
                return;
            float age = Time.time - start, t = Mathf.Clamp01(age / Flight);
            if (model != null)
            {
                Vector3 p = Vector3.Lerp(from, spot + Vector3.up * 0.08f, t);
                p.y += 4f * Height * t * (1f - t);
                model.SetPositionAndRotation(p, Quaternion.Euler(90f + 540f * (1f - t), 0f, 0f));
            }
            if (!ownRing)
            {
                if (t >= 1f)
                    Stop();
                return;
            }
            ring.ShowDisc(spot, Radius, age / PoacherMath.SnareWarn);
            if (age < PoacherMath.SnareWarn)
                return;
            if (age > LiesSeconds || AbilityFx.HurtCircle(spot, Radius, PoacherBoss.SnareDamage, source, side) > 0)
                Stop();
        }

        public void Stop()
        {
            Active = false;
            ring.Hide();
            if (model != null)
                model.gameObject.SetActive(false);
        }

        public void Destroy()
        {
            ring.Destroy();
            if (model != null)
                Object.Destroy(model.gameObject);
        }
    }
}
