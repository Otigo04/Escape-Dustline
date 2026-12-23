using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // What turns and swings on the places of Checkpoint Zero: the ferris wheel with its cabins, the sails of the windmill, the
    // wheel of the watermill, the swing below the treehouse, the red lamps on the loudspeakers. Sits on the group "Places"
    // (CheckpointBuilder) and finds its parts by name. Only for the eye: nothing here has a collider. Far away it rests.
    public class PlaceMovers : MonoBehaviour
    {
        const float Within = 60f, BlinkEvery = 1.6f, BlinkOn = 0.5f;

        // turn: degrees in a second, or with a swing how far it goes to each side
        public readonly struct Motion
        {
            public readonly string Model, Part;
            public readonly Vector3 Axis;
            public readonly float Turn, SwingSeconds;

            public Motion(string model, string part, Vector3 axis, float turn, float swingSeconds = 0f)
            {
                Model = model;
                Part = part;
                Axis = axis;
                Turn = turn;
                SwingSeconds = swingSeconds;
            }

            public float Angle(float time) => SwingSeconds > 0f ? Turn * Mathf.Sin(time * Mathf.PI * 2f / SwingSeconds) : Mathf.Repeat(time * Turn, 360f);
        }

        // the axes are those of the model
        public static readonly Motion[] Motions =
        {
            new Motion("Place_FerrisWheel", "Anim_Wheel", Vector3.forward, 6f),
            new Motion("Place_Windmill", "Anim_Sails", Vector3.forward, 16f),
            new Motion("Place_Watermill", "Anim_Wheel", Vector3.right, 22f),
            new Motion("Place_Treehouse", "Anim_Swing", Vector3.right, 14f, 3.4f)
        };

        sealed class Part
        {
            public Motion Motion;
            public Transform What;
            public Vector3 Axis;
            public Quaternion Rest;
            // they hang: turned back so they stay upright
            public readonly List<(Transform cabin, Quaternion upright)> Hanging = new List<(Transform, Quaternion)>();
        }

        readonly List<Part> parts = new List<Part>();
        readonly List<Renderer> blinking = new List<Renderer>();
        Transform eye;

        public int Moving => parts.Count;

        void Start()
        {
            foreach (Transform place in transform)
            {
                foreach (Motion motion in Motions)
                    if (place.name.StartsWith(motion.Model))
                        Find(place, motion);
                foreach (Renderer r in place.GetComponentsInChildren<Renderer>(true))
                    if (r.name.StartsWith("Light_Blink"))
                        blinking.Add(r);
            }
        }

        void Find(Transform place, Motion motion)
        {
            foreach (Transform t in place.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith(motion.Part))
                    continue;
                var part = new Part { Motion = motion, What = t, Axis = place.rotation * motion.Axis, Rest = t.rotation };
                foreach (Transform child in t)
                    if (child.name.StartsWith("Anim_Cabin"))
                        part.Hanging.Add((child, child.rotation));
                parts.Add(part);
                return;
            }
        }

        void Update()
        {
            if (eye == null)
            {
                Camera main = Camera.main;
                if (main == null)
                    return;
                eye = main.transform;
            }
            float time = Time.time;
            foreach (Part part in parts)
            {
                if (part.What == null || !Near(part.What.position))
                    continue;
                part.What.rotation = Quaternion.AngleAxis(part.Motion.Angle(time), part.Axis) * part.Rest;
                foreach ((Transform cabin, Quaternion upright) in part.Hanging)
                    cabin.rotation = upright;
            }
            bool on = Mathf.Repeat(time, BlinkEvery) < BlinkOn;
            foreach (Renderer lamp in blinking)
                if (lamp != null && lamp.enabled != on)
                    lamp.enabled = on;
        }

        bool Near(Vector3 at)
        {
            float x = at.x - eye.position.x, z = at.z - eye.position.z;
            return x * x + z * z < Within * Within;
        }
    }
}
