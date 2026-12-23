using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // What flies and floats at Rust Harbor for the picture alone: gulls that circle, pelicans that glide low over the basin,
    // parrots that change their tree, and the moored boats that nod on the water. Nothing here has a collider. HarborDirector
    // puts it up. What is far from the camera rests.
    public sealed class HarborMovers : MonoBehaviour
    {
        const float Within = 55f;

        // Round and round over a place. Turn: seconds for one round, negative the other way.
        public readonly struct Flock
        {
            public readonly string Model;
            public readonly Vector3 Middle;
            public readonly float Wide, Deep, Turn, Beats;
            public readonly int Count;

            public Flock(string model, float x, float y, float z, float wide, float deep, float turn, float beats, int count)
            {
                Model = model;
                Middle = new Vector3(x, y, z);
                Wide = wide;
                Deep = deep;
                Turn = turn;
                Beats = beats;
                Count = count;
            }

            public Vector3 At(int bird, float time)
            {
                float a = (time / Turn + bird / (float)Count) * Mathf.PI * 2f, own = 1f + bird * 0.13f;
                return Middle + new Vector3(Mathf.Cos(a) * Wide * own, Mathf.Sin(a * 2f + bird * 1.7f) * 0.9f + bird * 0.5f, Mathf.Sin(a) * Deep * own);
            }
        }

        public static readonly Flock[] Flocks =
        {
            new Flock(HarborContent.Gull, -44f, 11f, 34f, 13f, 9f, 17f, 1.1f, 3),
            new Flock(HarborContent.Gull, 6f, 8.5f, -2f, 11f, 7f, -14f, 1.2f, 3),
            new Flock(HarborContent.Gull, -86f, 10f, -62f, 14f, 10f, 19f, 1f, 2),
            new Flock(HarborContent.Gull, 6f, 13f, -70f, 9f, 9f, -16f, 1.1f, 2),
            new Flock(HarborContent.Pelican, -56f, 2.4f, -12f, 20f, 8f, 21f, 0.5f, 2)
        };

        // The crowns the parrots know, around the grove and never in it.
        public static readonly Vector3[] Perches =
        {
            new Vector3(44f, 7.4f, -36f), new Vector3(55f, 6.6f, -30f), new Vector3(67f, 4.6f, -28f), new Vector3(53f, 6.8f, -62f), new Vector3(42f, 8.6f, -76f), new Vector3(56f, 6.4f, -84f)
        };
        const int Parrots = 3;
        const float FlySeconds = 3.2f, SitSeconds = 7f;
        // the foam of the waterfall repeats after this many meters
        const float FallStep = 1.5f, FallSpeed = 2.6f;

        sealed class Bird
        {
            public Transform Body, Left, Right, Sits;
            public Quaternion LeftRest, RightRest;
            public Vector3 Place;
        }

        sealed class Floating
        {
            public Transform Boat;
            public Vector3 Rest;
            public Quaternion Turned;
            public float Size;
        }

        static readonly string[] boats = { "Ship_Rowboat", "Ship_Trawler", "Ship_Yacht", "Ship_Tug" };

        readonly List<(Flock flock, int number, Bird bird)> flying = new List<(Flock, int, Bird)>();
        readonly List<Bird> parrots = new List<Bird>();
        readonly List<Floating> floating = new List<Floating>();
        readonly List<(Transform foam, Vector3 rest)> falls = new List<(Transform, Vector3)>();
        Transform eye;

        public int Moving => flying.Count + parrots.Count + floating.Count;

        void Start()
        {
            foreach (Flock flock in Flocks)
                for (int i = 0; i < flock.Count; i++)
                    if (Make(flock.Model, flock.Middle) is Bird bird)
                        flying.Add((flock, i, bird));
            for (int i = 0; i < Parrots; i++)
                if (Make(HarborContent.Parrot, Perches[i]) is Bird parrot)
                {
                    // with folded wings while it sits
                    parrot.Sits = HarborModels.Make(HarborContent.ParrotSits, transform, Perches[i], 0f);
                    if (parrot.Sits != null)
                        CheckpointModels.NoShadow(parrot.Sits);
                    parrots.Add(parrot);
                }
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
                if (t.name.StartsWith("Anim_Fall", System.StringComparison.Ordinal))
                    falls.Add((t, t.position));
            foreach (string boat in boats)
                foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
                    // what lies on the water, and was not merged into the ground
                    if (t.position.y < -0.5f && !t.gameObject.isStatic && t.GetComponentInChildren<Renderer>() != null && t.name.StartsWith(boat, System.StringComparison.Ordinal) &&
                        (t.parent == null || !t.parent.name.StartsWith("Ship_", System.StringComparison.Ordinal)))
                        floating.Add(new Floating { Boat = t, Rest = t.position, Turned = t.rotation, Size = boat == boats[0] ? 1f : 0.45f });
        }

        // without its model there is no bird
        Bird Make(string model, Vector3 at)
        {
            Transform body = HarborModels.Make(model, transform, at, 0f);
            if (body == null)
                return null;
            CheckpointModels.NoShadow(body);
            Transform left = HarborModels.Part(body, "Anim_Wing_L"), right = HarborModels.Part(body, "Anim_Wing_R");
            return new Bird { Body = body, Left = left, Right = right, LeftRest = left != null ? left.localRotation : default, RightRest = right != null ? right.localRotation : default, Place = at };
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
            foreach ((Flock flock, int number, Bird bird) in flying)
            {
                if (!Shows(bird, flock.Middle, Mathf.Max(flock.Wide, flock.Deep)))
                    continue;
                Vector3 at = flock.At(number, time), next = flock.At(number, time + 0.1f);
                // it leans into its round
                Fly(bird, at, next - at, flock.Turn > 0f ? 16f : -16f);
                // some beats, then a long glide
                float beat = Mathf.Repeat(time * 0.21f + number * 0.37f, 1f) < 0.4f ? Mathf.Sin(time * flock.Beats * 9f) * 28f : 5f;
                Beat(bird, beat);
            }
            for (int i = 0; i < parrots.Count; i++)
                Parrot(parrots[i], i, time);
            foreach ((Transform foam, Vector3 rest) in falls)
                if (foam != null && Near(rest, 30f))
                    foam.position = rest + Vector3.down * Mathf.Repeat(time * FallSpeed, FallStep);
            foreach (Floating one in floating)
            {
                if (one.Boat == null || !Near(one.Rest, 0f))
                    continue;
                float a = time * 0.9f + one.Rest.x * 0.7f + one.Rest.z * 0.3f;
                one.Boat.SetPositionAndRotation(one.Rest + Vector3.up * (Mathf.Sin(a) * 0.06f * one.Size), one.Turned * Quaternion.Euler(Mathf.Sin(a * 0.8f) * 1.6f * one.Size, 0f, Mathf.Sin(a * 1.1f + 1f) * 2.6f * one.Size));
            }
        }

        // Where a parrot is: it sits, then it flies to the next tree. u: 0 to 1 on its way, sitting at 0.
        public static Vector3 ParrotAt(int parrot, float time, out float u, out Vector3 way)
        {
            float round = SitSeconds + FlySeconds, own = time + parrot * 3.7f;
            int leg = Mathf.FloorToInt(own / round) + parrot * 2;
            u = Mathf.Clamp01((Mathf.Repeat(own, round) - SitSeconds) / FlySeconds);
            Vector3 from = Perches[leg % Perches.Length], to = Perches[(leg + 1) % Perches.Length];
            way = to - from;
            return Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, u)) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * 1.8f);
        }

        void Parrot(Bird bird, int number, float time)
        {
            Vector3 at = ParrotAt(number, time, out float u, out Vector3 way);
            bool near = Shows(bird, at, 4f), sits = u <= 0f || u >= 1f;
            if (bird.Sits != null)
            {
                Show(bird.Sits, near && sits);
                Show(bird.Body, near && !sits);
            }
            if (!near)
                return;
            Fly(bird, at, way, 0f);
            if (bird.Sits != null)
                bird.Sits.SetPositionAndRotation(at, bird.Body.rotation);
            Beat(bird, u > 0f && u < 1f ? Mathf.Sin(time * 24f) * 42f : 0f);
        }

        // front -z like every model
        static void Fly(Bird bird, Vector3 at, Vector3 way, float lean)
        {
            way.y = 0f;
            bird.Body.SetPositionAndRotation(at, way.sqrMagnitude > 0.000001f ? Quaternion.LookRotation(-way) * Quaternion.Euler(0f, 0f, lean) : bird.Body.rotation);
        }

        static void Beat(Bird bird, float degrees)
        {
            if (bird.Left != null)
                bird.Left.localRotation = bird.LeftRest * Quaternion.Euler(0f, 0f, degrees);
            if (bird.Right != null)
                bird.Right.localRotation = bird.RightRest * Quaternion.Euler(0f, 0f, -degrees);
        }

        bool Shows(Bird bird, Vector3 around, float reach)
        {
            bool near = Near(around, reach);
            if (bird.Sits == null)
                Show(bird.Body, near);
            return near;
        }

        static void Show(Transform look, bool on)
        {
            if (look.gameObject.activeSelf != on)
                look.gameObject.SetActive(on);
        }

        bool Near(Vector3 at, float reach)
        {
            float x = at.x - eye.position.x, z = at.z - eye.position.z, far = Within + reach;
            return x * x + z * z < far * far;
        }
    }
}
