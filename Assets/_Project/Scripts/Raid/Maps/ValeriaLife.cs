using System.Collections.Generic;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // The small movements of Valeria Village: lanterns, fire barrels and camp fires light up at night and flicker, smoke
    // rises from the chimneys and the fires, laundry and lanterns sway, the windmill turns, dust and leaves drift across the valley.
    // Sits on the level root (ValeriaBuilder), finds its marks (Light*, Chimney*, Anim_*) among the children.
    public class ValeriaLife : MonoBehaviour
    {
        sealed class Lamp
        {
            public Light Light;
            public float Base;
            public int Seed;
            public bool Fire;
        }

        readonly List<Lamp> lamps = new List<Lamp>();
        readonly List<Transform> rotors = new List<Transform>();
        readonly List<(Transform part, Quaternion rest, float amplitude, float speed)> sway = new List<(Transform, Quaternion, float, float)>();
        Material particles;
        bool lightsOn;

        void Start()
        {
            var source = Resources.Load<Material>("Fx/CampParticle");
            if (source != null)
                particles = new Material(source);
            lightsOn = NightLights.On(DayNightCycle.CurrentDarkness);

            int chimney = 0;
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Chimney") && chimney++ % 2 == 0 && particles != null)
                    AmbientParticles.Create(transform, "Chimney Smoke", t.position, 3f, 7f, 0.7f, 0.9f,
                        new Color(0.5f, 0.49f, 0.47f, 0.3f), new Vector3(0.2f, 0.1f, 0.2f), particles, new Vector2(0.5f, 0.15f));
                else if (t.name.StartsWith("Light") && t.parent != null)
                    AddLight(t);
                else if (t.name.StartsWith("Anim_Cloth"))
                    sway.Add((t, t.localRotation, 8f, 1.6f));
                else if (t.name.StartsWith("Anim_SwingSeat"))
                    sway.Add((t, t.localRotation, 9f, 1.3f));
                else if (t.name.StartsWith("Anim_SeesawBoard"))
                    sway.Add((t, t.localRotation, 6f, 0.5f));
                else if (t.name.StartsWith("Anim_Rotor"))
                    rotors.Add(t);
                else if (t.name.StartsWith("Anim_Lantern"))
                    sway.Add((t, t.localRotation, 7f, 1.1f));
            }

            if (particles == null)
                return;
            // the smoke of the scavengers' fire and the Warlord's camp, seen from far
            foreach (ValeriaLayout.Prop p in ValeriaLayout.Props)
                if (p.Piece == "Campfire")
                    AmbientParticles.Create(transform, "Smoke Column", p.Position + Vector3.up * 0.3f, 2.2f, 12f, 1f, 2.6f,
                        new Color(0.22f, 0.21f, 0.2f, 0.5f), new Vector3(0.8f, 0.2f, 0.8f), particles, new Vector2(0.9f, 0.3f));
            foreach (PropSpot p in ValeriaScenes.Spots())
                if (p.Piece == "Campfire")
                    AmbientParticles.Create(transform, "Smoke Column", p.Position + Vector3.up * 0.3f, 2.2f, 12f, 1f, 2.6f,
                        new Color(0.22f, 0.21f, 0.2f, 0.5f), new Vector3(0.8f, 0.2f, 0.8f), particles, new Vector2(0.9f, 0.3f));
            // mist over the pond, flies over the rubbish of the camp and the scrapyard, paper blown over the square and the bus stop
            AmbientParticles.Create(transform, "Mist", new Vector3(-34f, 0.5f, -28f), 2.5f, 9f, 0.12f, 2.6f,
                new Color(0.82f, 0.86f, 0.88f, 0.16f), new Vector3(12f, 0.2f, 8f), particles, new Vector2(0.25f, 0.1f));
            foreach (var at in new[] { new Vector3(48.6f, 0.9f, 47f), new Vector3(-5f, 0.9f, -44.5f) })
                AmbientParticles.Create(transform, "Flies", at, 7f, 1.6f, 0.05f, 0.05f,
                    new Color(0.08f, 0.08f, 0.08f, 0.9f), new Vector3(1.4f, 0.8f, 1.4f), particles, new Vector2(0.7f, 0.6f));
            foreach (var at in new[] { new Vector3(-6f, 0.25f, 5f), new Vector3(-51f, 0.25f, -41f), new Vector3(0f, 0.25f, 50f) })
                AmbientParticles.Create(transform, "Paper", at, 1.2f, 7f, 0.03f, 0.2f,
                    new Color(0.86f, 0.84f, 0.78f, 0.95f), new Vector3(8f, 0.3f, 6f), particles, new Vector2(1.6f, 0.5f));
            // two ruins still smoulder, seen from far
            foreach (var at in new[] { new Vector3(-31f, 2.5f, -49f), new Vector3(-40.5f, 2.5f, 36.5f) })
                AmbientParticles.Create(transform, "Smoke Column", at, 2f, 13f, 1f, 2.8f,
                    new Color(0.22f, 0.21f, 0.2f, 0.45f), new Vector3(1.5f, 0.3f, 1.5f), particles, new Vector2(0.9f, 0.3f));
            AmbientParticles.Create(transform, "Leaves", new Vector3(-40f, 0.4f, -8f), 4f, 6f, 0.05f, 0.12f,
                new Color(0.6f, 0.4f, 0.18f, 0.9f), new Vector3(26f, 0.4f, 14f), particles, new Vector2(1.1f, 0.4f));
            AmbientParticles.Create(transform, "Dust", new Vector3(0f, 1.6f, 0f), 45f, 7f, 0.12f, 0.09f,
                new Color(1f, 0.9f, 0.65f, 0.45f), new Vector3(ValeriaLayout.Half * 2f, 2.5f, ValeriaLayout.Half * 2f), particles);
            AmbientParticles.Create(transform, "Leaves", new Vector3(-20f, 0.4f, 10f), 4f, 6f, 0.05f, 0.12f,
                new Color(0.55f, 0.42f, 0.22f, 0.9f), new Vector3(30f, 0.4f, 30f), particles, new Vector2(1.1f, 0.4f));
            AmbientParticles.Create(transform, "Chaff", new Vector3(49.5f, 0.5f, -43.5f), 6f, 6f, 0.06f, 0.08f,
                new Color(0.85f, 0.74f, 0.42f, 0.9f), new Vector3(10f, 0.5f, 20f), particles, new Vector2(1.3f, 0.3f));
        }

        void OnEnable() => DayNightCycle.DarknessChanged += OnDarkness;

        void OnDisable() => DayNightCycle.DarknessChanged -= OnDarkness;

        void OnDestroy()
        {
            if (particles != null)
                Destroy(particles);
        }

        void OnDarkness(float darkness) => lightsOn = NightLights.On(darkness);

        void AddLight(Transform mark)
        {
            bool fire = false;
            for (Transform t = mark.parent; t != null && !fire; t = t.parent)
                fire = t.name.StartsWith("FireBarrel") || t.name.StartsWith("Campfire");
            if (fire && particles != null)
                AmbientParticles.Create(transform, "Flames", mark.position - Vector3.up * 0.4f, 14f, 0.6f, 0.9f, 0.35f,
                    new Color(1f, 0.55f, 0.12f, 0.9f), new Vector3(0.35f, 0.05f, 0.35f), particles);

            var go = new GameObject(fire ? "Fire Light" : "Lamp Light");
            go.transform.SetParent(transform, false);
            go.transform.position = mark.position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = fire ? new Color(1f, 0.6f, 0.25f) : new Color(1f, 0.86f, 0.6f);
            light.range = fire ? 6f : 9f;
            light.intensity = fire ? 2.2f : 8f;
            light.shadows = LightShadows.None;
            light.enabled = false;
            lamps.Add(new Lamp { Light = light, Base = light.intensity, Seed = lamps.Count + 1, Fire = fire });
        }

        void Update()
        {
            float time = Time.time;
            foreach (Lamp lamp in lamps)
            {
                if (lamp.Light == null)
                    continue;
                // fires burn by day too (no light needed), lamps only at night
                lamp.Light.enabled = lightsOn;
                if (lightsOn)
                    lamp.Light.intensity = lamp.Base * (lamp.Fire
                        ? 0.8f + 0.2f * Mathf.PerlinNoise(time * 4f, lamp.Seed)
                        : 0.95f + 0.05f * Mathf.PerlinNoise(time * 0.7f, lamp.Seed));
            }

            // the windmill turns slowly in the valley wind (its axis is the local y of the Blender empty)
            foreach (Transform rotor in rotors)
                if (rotor != null)
                    rotor.Rotate(0f, 25f * Time.deltaTime, 0f, Space.Self);

            foreach (var (part, rest, amplitude, speed) in sway)
                if (part != null)
                    part.localRotation = rest * Quaternion.Euler(Mathf.Sin(time * speed + part.position.x) * amplitude, 0f, 0f);
        }
    }
}
