using Dustline.Combat;
using UnityEngine;

namespace Dustline.Raid
{
    // Where the cabin is, by the raid clock alone (the exit opens by the same numbers, ExitRules).
    public static class GondolaCourse
    {
        public const float SlideSeconds = 10f, BellBefore = 10f;
        // the mast stands here, its rope hangs this much higher than that of the station
        public const float MastX = 83.6f, MastRise = 6.3f;

        // 1: at the stop, 0: out of sight behind the edge of the map.
        public static float Near(float elapsed, bool stays)
        {
            float first = ExitRules.GondolaFirst;
            if (stays || elapsed >= first && ExitRules.GondolaWait(first, elapsed) <= 0f)
                return 1f;
            float coming = 1f - ExitRules.GondolaWait(first, elapsed) / SlideSeconds;
            float gone = elapsed < first ? 1f : (Mathf.Repeat(elapsed - first, ExitRules.GondolaEvery) - ExitRules.GondolaStands) / SlideSeconds;
            return Mathf.SmoothStep(0f, 1f, Mathf.Max(coming, 1f - gone));
        }

        public static Vector3 Place(float near)
        {
            Vector2 from = ForestLayout.GondolaFrom;
            Vector3 stop = ForestPlan.GondolaStop;
            float x = Mathf.Lerp(from.x, stop.x, near), z = Mathf.Lerp(from.y, stop.z, near);
            // the rope climbs from the wheel in the station to the mast and runs level from there
            return new Vector3(x, MastRise * Mathf.Clamp01((x - stop.x) / (MastX - stop.x)), z);
        }
    }

    // The cabin of the last gondola: a bell, it slides in along the cable, stands with open doors for 40 s and leaves. Walls
    // are only solid while it stands, and only once nobody is in their way, so nobody is ever shut in a wall.
    public sealed class ForestGondola : MonoBehaviour
    {
        // floor of the model above the ground
        const float Sunk = 0.04f;
        const float WheelSpeed = 70f;

        Transform cabin, roof, wheel;
        Collider[] walls = new Collider[0];
        Light lamp;
        float lastNear = -1f;
        bool solid, rang;

        public static ForestGondola Create(Transform parent)
        {
            var go = new GameObject("Forest Gondola");
            go.transform.SetParent(parent, false);
            var made = go.AddComponent<ForestGondola>();
            made.Build();
            return made;
        }

        void Build()
        {
            cabin = ForestModels.Make(ForestContent.GondolaCabin, transform, GondolaCourse.Place(0f), 90f, true);
            if (cabin == null)
            {
                cabin = new GameObject("Cabin").transform;
                cabin.SetParent(transform, false);
                cabin.rotation = Quaternion.Euler(0f, 90f, 0f);
                HazardParts.Box(cabin, "Deco_Roof", new Vector3(0f, 2.6f, 0f), new Vector3(2.8f, 0.2f, 3.8f), HazardParts.Red);
                HazardParts.Box(cabin, "Floor", new Vector3(0f, 0.12f, 0f), new Vector3(2.5f, 0.15f, 3.6f), HazardParts.Dark);
                foreach (float z in new[] { -1.82f, 1.82f })
                    HazardParts.Box(cabin, "End", new Vector3(0f, 1.2f, z), new Vector3(2.6f, 2.4f, 0.12f), HazardParts.Red).gameObject.AddComponent<BoxCollider>();
            }
            roof = HazardParts.Find(cabin, "Deco_Roof");
            walls = cabin.GetComponentsInChildren<Collider>(true);
            Solid(false);
            if (Profile.GraphicsApplier.Knobs.EffectLights != Profile.EffectLights.None)
                lamp = ForestModels.Lamp(cabin, "Cabin Lamp", cabin.position + Vector3.up * 2f, new Color(1f, 0.71f, 0.35f), 7f, 1.6f);
            cabin.gameObject.SetActive(false);
            var wheels = new System.Collections.Generic.List<Transform>();
            ForestModels.InScene("Anim_Wheel", ForestPlan.GondolaStop, 16f, wheels);
            wheel = wheels.Count > 0 ? wheels[0] : null;
        }

        void Solid(bool on)
        {
            solid = on;
            foreach (Collider wall in walls)
                wall.enabled = on;
        }

        public void Tick(float elapsed, bool stays, Vector3 player)
        {
            float near = GondolaCourse.Near(elapsed, stays);
            float wait = ExitRules.GondolaWait(ExitRules.GondolaFirst, elapsed);
            if (wait > 0f && wait < GondolaCourse.BellBefore && !stays)
            {
                if (!rang)
                {
                    rang = true;
                    ForestSounds.Play("gondola_bell", ForestPlan.GondolaStop + Vector3.up * 3f);
                    ForestSounds.Play("gondola_run", ForestPlan.GondolaStop + Vector3.up * 3f, 0.6f);
                }
            }
            else
                rang = false;

            if (near != lastNear)
            {
                if (wheel != null)
                    wheel.Rotate(Vector3.up, WheelSpeed * Time.deltaTime, Space.World);
                if (lastNear == 1f && near < 1f)
                    ForestSounds.Play("gondola_run", ForestPlan.GondolaStop + Vector3.up * 3f, 0.6f);
                lastNear = near;
                cabin.gameObject.SetActive(near > 0f);
                cabin.position = GondolaCourse.Place(near) + Vector3.down * Sunk;
            }
            if (near < 1f)
            {
                if (solid)
                    Solid(false);
            }
            else if (!solid && WallsFree())
                Solid(true);

            Vector3 d = player - cabin.position;
            bool inside = near > 0.9f && Mathf.Abs(d.x) < 1.9f && Mathf.Abs(d.z) < 1.4f;
            if (roof != null && roof.gameObject.activeSelf == inside)
                roof.gameObject.SetActive(!inside);
        }

        // Nobody stands where the walls come: a band of a body's width around them.
        bool WallsFree()
        {
            Vector3 at = cabin.position;
            var bodies = Health.Active;
            for (int i = 0; i < bodies.Count; i++)
            {
                if (bodies[i] == null || bodies[i].IsDead)
                    continue;
                float x = Mathf.Abs(bodies[i].transform.position.x - at.x), z = Mathf.Abs(bodies[i].transform.position.z - at.z);
                bool outside = x > 2.55f || z > 2f, middle = x < 1f && z < 0.85f || x < 0.8f;
                if (!outside && !middle)
                    return false;
            }
            return true;
        }

        void OnDestroy()
        {
            if (lamp != null)
                Destroy(lamp.gameObject);
        }
    }
}
