using System.Collections.Generic;
using Dustline.World;
using UnityEngine;

namespace Dustline.Raid
{
    // The abandoned harvest fair: the wheel creeps in the wind and its cabins hang upright, now and then the carousel makes
    // a slow round, and at night the bulbs of the light chains still burn. Sits on the level root (HarvestBuilder) and
    // finds its parts by name. Nobody is hurt and nothing makes a sound.
    public sealed class FairLife : MonoBehaviour
    {
        public const string Wheel = "Wheel", Cabin = "Cabin_", Spin = "Spin", Bulbs = "Bulbs";
        const float Creep = 2f, SpinSpeed = 16f, SpinEvery = 52f, SpinFor = 17f;

        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        Transform wheel, spin;
        Quaternion wheelRest, spinRest;
        Vector3 axle, column;
        Transform[] cabins;
        Quaternion[] cabinRest;
        readonly List<Renderer> bulbs = new List<Renderer>();
        MaterialPropertyBlock dark;
        float wheelAngle, spinAngle;

        public static bool IsPart(string name) => name == Wheel || name == Spin || name == Bulbs || IsCabin(name);

        // Cabin_0 to Cabin_7, not the Cabin_0_Mesh below it: that one would swing twice
        static bool IsCabin(string name) => name.Length == Cabin.Length + 1 && name.StartsWith(Cabin, System.StringComparison.Ordinal);

        public static bool IsRide(string name) => name.StartsWith("FerrisWheel", System.StringComparison.Ordinal) ||
            name.StartsWith("Carousel", System.StringComparison.Ordinal) || name.StartsWith("LightChain", System.StringComparison.Ordinal);

        // degrees a second: gusts push the wheel, between them it nearly stands
        public static float WheelSpeed(float time) => Creep * (1f + 0.55f * Mathf.Sin(time * 0.37f) + 0.35f * Mathf.Sin(time * 0.93f + 1.7f));

        // It starts by itself, gets a little faster and dies down again.
        public static float CarouselSpeed(float time)
        {
            float t = Mathf.Repeat(time, SpinEvery) - (SpinEvery - SpinFor);
            return t <= 0f ? 0f : SpinSpeed * Mathf.Sin(t / SpinFor * Mathf.PI);
        }

        void OnEnable() => DayNightCycle.DarknessChanged += OnDarkness;

        void OnDisable() => DayNightCycle.DarknessChanged -= OnDarkness;

        void Start()
        {
            var hanging = new List<Transform>();
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (!IsPart(t.name) || !InRide(t))
                    continue;
                if (t.name == Wheel)
                    wheel = t;
                else if (t.name == Spin)
                    spin = t;
                else if (t.name == Bulbs)
                    bulbs.AddRange(t.GetComponentsInChildren<Renderer>(true));
                else
                    hanging.Add(t);
            }

            cabins = hanging.ToArray();
            cabinRest = new Quaternion[cabins.Length];
            if (wheel != null)
            {
                wheelRest = wheel.localRotation;
                // parts of an import keep the axes of Blender: its y runs along the axle, its z points up
                axle = Mathf.Abs(wheel.up.y) > 0.5f ? Vector3.forward : Vector3.up;
            }
            if (spin != null)
            {
                spinRest = spin.localRotation;
                column = spin.InverseTransformDirection(Vector3.up);
            }
            for (int i = 0; i < cabins.Length; i++)
            {
                if (wheel != null && !cabins[i].IsChildOf(wheel))
                    cabins[i].SetParent(wheel, true);
                cabinRest[i] = cabins[i].localRotation;
            }

            dark = new MaterialPropertyBlock();
            dark.SetColor(Emission, Color.black);
            OnDarkness(DayNightCycle.CurrentDarkness);
        }

        static bool InRide(Transform t)
        {
            for (t = t.parent; t != null; t = t.parent)
                if (IsRide(t.name))
                    return true;
            return false;
        }

        void OnDarkness(float darkness)
        {
            if (dark == null)
                return;
            bool on = NightLights.On(darkness);
            foreach (Renderer bulb in bulbs)
                if (bulb != null)
                    bulb.SetPropertyBlock(on ? null : dark);
        }

        void Update()
        {
            float time = Time.time, dt = Time.deltaTime;
            if (wheel != null)
            {
                wheelAngle = Mathf.Repeat(wheelAngle + WheelSpeed(time) * dt, 360f);
                wheel.localRotation = wheelRest * Quaternion.AngleAxis(wheelAngle, axle);
                Quaternion back = Quaternion.AngleAxis(-wheelAngle, axle);
                for (int i = 0; i < cabins.Length; i++)
                    cabins[i].localRotation = back * cabinRest[i];
            }

            if (spin == null)
                return;
            float speed = CarouselSpeed(time);
            if (speed <= 0f)
                return;
            spinAngle = Mathf.Repeat(spinAngle + speed * dt, 360f);
            spin.localRotation = spinRest * Quaternion.AngleAxis(spinAngle, column);
        }
    }
}
