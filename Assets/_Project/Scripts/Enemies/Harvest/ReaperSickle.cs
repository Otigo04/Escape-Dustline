using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Combat;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.Enemies
{
    // A sickle on its lane: out, a moment at the end, and back. It hurts everyone once on each way and mows what it
    // crosses. The lane stays on the ground until it is back.
    public sealed class ReaperSickle : MonoBehaviour
    {
        public const float Width = 1.4f;
        const float Height = 0.75f;
        const float SpinPerSecond = 1300f;

        readonly List<Health> hit = new List<Health>();
        GroundMark lane;
        Vector3 from, direction;
        float length, start, damage, gone;
        bool returning;
        GameObject source;
        Faction side;

        public bool Flies { get; private set; }

        public static ReaperSickle Create(GameObject model, float scale)
        {
            var go = new GameObject("Reaper Sickle");
            var sickle = go.AddComponent<ReaperSickle>();
            sickle.lane = GroundMark.Lane(AbilityFx.Danger);
            if (model != null)
            {
                Transform t = Instantiate(model, go.transform).transform;
                // lies flat in the air and turns about its middle
                t.localRotation = Quaternion.Euler(0f, 0f, 90f) * t.localRotation;
                t.localPosition = new Vector3(0f, 0f, -0.12f);
                foreach (Collider c in go.GetComponentsInChildren<Collider>())
                    Destroy(c);
            }
            else
            {
                EnemyAccents.Part(go.transform, "Blade", PrimitiveType.Cube, Vector3.zero, new Vector3(0.1f, 0.03f, 0.6f), new Color(0.6f, 0.62f, 0.65f));
            }
            go.transform.localScale = Vector3.one * (CharacterVisual.ModelScale * scale);
            go.SetActive(false);
            return sickle;
        }

        // The red line before the throw. ground: under the thrower.
        public void Warn(Vector3 ground, Vector3 way, float meters, float filled)
        {
            from = ground;
            direction = way;
            length = meters;
            lane.ShowLane(ground, way, Width, meters, filled);
        }

        public void Throw(float hurt, GameObject owner, Faction faction)
        {
            damage = hurt;
            source = owner;
            side = faction;
            start = Time.time;
            gone = 0f;
            returning = false;
            hit.Clear();
            Flies = true;
            transform.SetPositionAndRotation(from + Vector3.up * Height, Quaternion.LookRotation(direction));
            gameObject.SetActive(true);
        }

        // Only the line is taken back, what flies comes home.
        public void Unwarn()
        {
            if (!Flies)
                lane.Hide();
        }

        public void Vanish()
        {
            Flies = false;
            lane.Hide();
            gameObject.SetActive(false);
        }

        void OnDestroy() => lane?.Destroy();

        void Update()
        {
            float age = Time.time - start;
            if (!returning && ReaperMath.SickleReturns(age, length))
            {
                returning = true;
                hit.Clear();
            }
            float now = ReaperMath.SickleAt(age, length);
            Vector3 at = from + direction * now;
            transform.position = at + Vector3.up * Height;
            transform.Rotate(0f, SpinPerSecond * Time.deltaTime, 0f, Space.World);
            lane.ShowLane(from, direction, Width, length, 1f);

            if (Mathf.Abs(now - gone) > 0.01f)
            {
                // the whole way of this frame counts, however slow the phone is
                float a = Mathf.Min(now, gone), b = Mathf.Max(now, gone);
                Strike(from + direction * a, b - a);
                Wheat.CutStrip(from + direction * a, from + direction * b, Width * 0.5f);
                gone = now;
            }
            if (age >= ReaperMath.SickleSeconds(length))
                Vanish();
        }

        void Strike(Vector3 behind, float way)
        {
            for (int i = Health.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Health.Active.Count)
                    continue;
                Health victim = Health.Active[i];
                if (victim.gameObject == source || hit.Contains(victim) || !BossMath.InLane(behind, direction, victim.transform.position, way, Width * 0.5f))
                    continue;
                if (AbilityFx.Hurt(victim, from, damage, source, side))
                    hit.Add(victim);
            }
        }
    }
}
