using System.Collections.Generic;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Combat
{
    // The numbers of a smoke cloud as plain C#: how big it is at which age, and whether a look goes through it.
    public static class SmokeSight
    {
        public const float GrowSeconds = 1f;
        public const float FadeSeconds = 1.6f;
        // a look that only cuts the edge of a cloud gets through
        public const float ThinEdge = 1.2f;
        // who stands this close is seen in the thickest smoke; a boss has better eyes
        public const float Near = 2.5f;
        public const float BossNear = 5f;

        // The radius that blocks sight: opens from a third, thins out at the end, 0 when it is over.
        public static float RadiusAt(float age, float radius, float life)
        {
            if (age < 0f || age >= life)
                return 0f;
            float open = Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(age / GrowSeconds));
            float thin = Mathf.Lerp(0.4f, 1f, Mathf.Clamp01((life - age) / FadeSeconds));
            return radius * open * thin;
        }

        // How much of the way from a to b lies inside the circle, in metres (flat).
        public static float Inside(Vector3 a, Vector3 b, Vector3 centre, float radius)
        {
            float dx = b.x - a.x, dz = b.z - a.z;
            float length = Mathf.Sqrt(dx * dx + dz * dz);
            if (length < 0.001f || radius <= 0f)
                return 0f;
            dx /= length;
            dz /= length;
            float cx = centre.x - a.x, cz = centre.z - a.z;
            float along = cx * dx + cz * dz;
            float aside = cx * dz - cz * dx;
            float half = radius * radius - aside * aside;
            if (half <= 0f)
                return 0f;
            half = Mathf.Sqrt(half);
            return Mathf.Max(0f, Mathf.Min(length, along + half) - Mathf.Max(0f, along - half));
        }

        public static bool Hides(Vector3 a, Vector3 b, Vector3 centre, float radius, float near)
        {
            float dx = b.x - a.x, dz = b.z - a.z;
            if (dx * dx + dz * dz <= near * near)
                return false;
            // in a cloud that has almost gone the edge is all there is
            return Inside(a, b, centre, radius) >= Mathf.Min(ThinEdge, radius);
        }
    }

    // A cloud of smoke (Smoke Grenade). Nobody sees through it: enemies lose the player behind it (RangedEnemy), the player's
    // aim help and wall turrets do too. Bullets go through as always. A few big soft puffs, no light, no collider.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class SmokeCloud : MonoBehaviour
    {
        // more than this at once and the oldest clears
        public const int Most = 3;
        const float PuffEvery = 0.16f;

        static readonly List<SmokeCloud> active = new List<SmokeCloud>();

        float radius, life, born, nextPuff;
        int puffs;

        public static bool Any => active.Count > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => active.Clear();

        public static SmokeCloud Create(Vector3 ground, float radius, float seconds)
        {
            if (active.Count >= Most)
                active[0].Clear();
            var go = new GameObject("Smoke Cloud");
            go.transform.position = ground;
            var cloud = go.AddComponent<SmokeCloud>();
            cloud.radius = radius;
            cloud.life = seconds;
            cloud.born = Time.time;
            return cloud;
        }

        // Is there smoke between the two? From a body to a body, on the storey of the cloud.
        public static bool Blocks(Vector3 from, Vector3 to, float near = SmokeSight.Near)
        {
            for (int i = 0; i < active.Count; i++)
            {
                SmokeCloud c = active[i];
                Vector3 at = c.transform.position;
                if (Storeys.Active && !Storeys.Same(at.y, from.y - Storeys.CentreHeight) && !Storeys.Same(at.y, to.y - Storeys.CentreHeight))
                    continue;
                if (SmokeSight.Hides(from, to, at, SmokeSight.RadiusAt(Time.time - c.born, c.radius, c.life), near))
                    return true;
            }
            return false;
        }

        void OnEnable() => active.Add(this);

        void OnDisable() => active.Remove(this);

        // Thins out now.
        void Clear() => life = Mathf.Min(life, Time.time - born + SmokeSight.FadeSeconds);

        void Update()
        {
            float age = Time.time - born;
            if (age >= life)
            {
                Destroy(gameObject);
                return;
            }

            // the last puffs live on for a moment, so none come in the final seconds
            if (Time.time < nextPuff || life - age < SmokeSight.FadeSeconds * 0.6f)
                return;
            nextPuff = Time.time + (age < SmokeSight.GrowSeconds ? PuffEvery * 0.5f : PuffEvery);
            // round and round with a golden angle: evenly filled without counting on luck
            float reach = SmokeSight.RadiusAt(age, radius, life) * 0.72f;
            float angle = puffs * 2.39996f, far = Mathf.Sqrt((puffs % 9 + 0.5f) / 9f) * reach;
            puffs++;
            CombatFx.SmokePuff(transform.position + new Vector3(Mathf.Cos(angle) * far, Random.Range(0.5f, 1.4f), Mathf.Sin(angle) * far), radius * 0.95f);
        }
    }
}
