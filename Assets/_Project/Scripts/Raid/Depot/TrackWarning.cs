using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Raid
{
    // Everything that says a train is coming: the rails of the track glow red over their full length, the signals show
    // red, the barriers close and the bell rings. While the signals fail only the glow is left.
    public sealed class TrackWarning
    {
        const float Gauge = 0.76f, RailWidth = 0.14f, TieEvery = 2f;
        const float BarrierReach = 11f, SignalReach = 6f, BellReach = 13f;
        const float BellEvery = 0.9f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color Red = new Color(1f, 0.12f, 0.08f);
        static readonly Color Danger = new Color(1f, 0.16f, 0.07f);

        sealed class Barrier
        {
            public Transform Arm;
            public Quaternion Closed;
            public Vector3 Axis;
            public float Z, Open = 1f;
            // blink in turns while it is closed
            public Renderer[] Lamps;
        }

        // the arm of a signal (level = stop) or the hammer of a bell, turning around the axis of the model
        sealed class Swing
        {
            public Transform Arm;
            public Quaternion Rest;
            public float Z, Angle;
        }

        sealed class Lamp
        {
            public Renderer Red, Green;
            public float Z;
        }

        static readonly int Tracks = System.Enum.GetValues(typeof(DepotTrack)).Length;
        readonly MeshRenderer[] glow = new MeshRenderer[Tracks];
        readonly float[] nextBell = new float[Tracks];
        // the glow, and "a train is there" for signals and barriers
        readonly bool[] danger = new bool[Tracks], occupied = new bool[Tracks];
        readonly List<Barrier> barriers = new List<Barrier>();
        readonly List<Lamp> lamps = new List<Lamp>();
        readonly List<Swing> signals = new List<Swing>(), hammers = new List<Swing>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Mesh mesh;

        public TrackWarning(Transform parent)
        {
            mesh = Rails();
            Fx.FxAssets fx = Fx.FxAssets.Load();
            for (int i = 0; i < Tracks; i++)
            {
                var go = new GameObject("Track Glow " + (DepotTrack)i);
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(0f, DepotPlan.RailTop + 0.03f, DepotPlan.ZOf((DepotTrack)i));
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                glow[i] = go.AddComponent<MeshRenderer>();
                glow[i].sharedMaterial = fx != null ? fx.solid : null;
                glow[i].shadowCastingMode = ShadowCastingMode.Off;
                glow[i].receiveShadows = false;
                glow[i].enabled = false;
            }

            foreach (Transform post in DepotParts.All("Depot_Barrier"))
            {
                // a raised arm must not stop anybody, and a closed one must not lock the player in with the train
                HazardParts.DropColliders(post);
                Transform arm = HazardParts.Find(post, "Anim_Arm");
                if (arm == null)
                    continue;
                var red = new List<Transform>();
                DepotParts.Children(post, "Light_Red", red);
                Vector3 along = DepotParts.BoundsOf(arm).center - arm.position;
                along.y = 0f;
                // the free end goes up, whichever way the arm points
                barriers.Add(new Barrier { Arm = arm, Closed = arm.rotation, Axis = Vector3.Cross(along.normalized, Vector3.up), Z = post.position.z, Lamps = red.ConvertAll(r => LensOf(r, Red)).ToArray() });
            }

            foreach (string kind in new[] { "Depot_Signal", "Depot_Gantry", "Depot_Switch" })
                foreach (Transform post in DepotParts.All(kind))
                    AddLamps(post);
            foreach (Transform post in DepotParts.All("Depot_Signal"))
                AddSwing(post, signals);
            foreach (Transform post in DepotParts.All("Depot_Bell"))
                AddSwing(post, hammers);
            Apply(0f);
        }

        static void AddSwing(Transform post, List<Swing> into)
        {
            Transform arm = HazardParts.Find(post, "Anim_Arm");
            if (arm != null)
                into.Add(new Swing { Arm = arm, Rest = arm.localRotation, Z = post.position.z });
        }

        void AddLamps(Transform post)
        {
            var red = new List<Transform>();
            var green = new List<Transform>();
            DepotParts.Children(post, "Light_Red", red);
            DepotParts.Children(post, "Light_Green", green);
            foreach (Transform r in red)
                lamps.Add(new Lamp { Red = LensOf(r, Red), Z = r.position.z });
            foreach (Transform g in green)
                lamps.Add(new Lamp { Green = LensOf(g, new Color(0.2f, 1f, 0.4f)), Z = g.position.z });
        }

        // the lamp of the model, or a small glowing box when there is only a point
        static Renderer LensOf(Transform lamp, Color color)
        {
            Renderer lens = lamp.GetComponentInChildren<Renderer>(true);
            if (lens != null)
                return lens;
            lens = HazardParts.Box(lamp.parent, "Lens", Vector3.zero, Vector3.one * 0.3f, color, true);
            lens.transform.position = lamp.position;
            return lens;
        }

        static Mesh Rails()
        {
            var points = new List<Vector3>();
            var triangles = new List<int>();
            const float Half = DepotPlan.Half;
            Strip(points, triangles, -Half, Half, -Gauge, RailWidth);
            Strip(points, triangles, -Half, Half, Gauge, RailWidth);
            for (float x = -Half + 1f; x < Half; x += TieEvery)
                Strip(points, triangles, x - 0.09f, x + 0.09f, 0f, Gauge * 1.4f);
            var made = new Mesh { name = "Track Glow" };
            made.SetVertices(points);
            made.SetTriangles(triangles, 0);
            made.RecalculateNormals();
            made.RecalculateBounds();
            return made;
        }

        static void Strip(List<Vector3> points, List<int> triangles, float x0, float x1, float z, float width)
        {
            int i = points.Count;
            float w = width * 0.5f;
            points.Add(new Vector3(x0, 0f, z - w));
            points.Add(new Vector3(x0, 0f, z + w));
            points.Add(new Vector3(x1, 0f, z + w));
            points.Add(new Vector3(x1, 0f, z - w));
            triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }

        public void Clear()
        {
            for (int i = 0; i < Tracks; i++)
                danger[i] = occupied[i] = false;
        }

        public void Mark(DepotTrack track, bool dangerous)
        {
            occupied[(int)track] = true;
            danger[(int)track] |= dangerous;
        }

        public bool IsDangerous(DepotTrack track) => danger[(int)track];

        // failed: signals, barriers and bells are dead
        public void Tick(bool failed, float dt, Vector3 player)
        {
            bool beat = Mathf.Repeat(Time.time, 0.5f) < 0.3f;
            for (int i = 0; i < Tracks; i++)
            {
                if (glow[i].enabled != danger[i])
                    glow[i].enabled = danger[i];
                if (!danger[i])
                    continue;
                block.SetColor(BaseColor, beat ? Danger : Danger * 0.45f);
                glow[i].SetPropertyBlock(block);
                if (failed || Time.time < nextBell[i])
                    continue;
                nextBell[i] = Time.time + BellEvery;
                float x = Mathf.Clamp(player.x, -DepotPlan.Half, DepotPlan.Half);
                Audio.Sfx.Play("furnace_bell", new Vector3(x, 1.5f, DepotPlan.ZOf((DepotTrack)i)), 0.7f, 1.25f);
            }
            dead = failed;
            Apply(dt);
        }

        bool dead;

        void Apply(float dt)
        {
            foreach (Barrier b in barriers)
            {
                bool closed = !dead && Near(b.Z, BarrierReach);
                float target = closed ? 0f : 1f;
                for (int i = 0; i < b.Lamps.Length; i++)
                    Show(b.Lamps[i], closed && Mathf.Repeat(Time.time + i * 0.35f, 0.7f) < 0.35f);
                if (dt > 0f && Mathf.Approximately(b.Open, target))
                    continue;
                b.Open = dt > 0f ? Mathf.MoveTowards(b.Open, target, dt / 1.6f) : target;
                b.Arm.rotation = Quaternion.AngleAxis(82f * b.Open, b.Axis) * b.Closed;
            }
            foreach (Swing signal in signals)
            {
                // a dead signal falls to stop, but says nothing: its lamps are out
                float target = dead || Near(signal.Z, SignalReach) ? 0f : 60f;
                if (dt > 0f && Mathf.Approximately(signal.Angle, target))
                    continue;
                signal.Angle = dt > 0f ? Mathf.MoveTowards(signal.Angle, target, dt * 90f) : target;
                signal.Arm.localRotation = signal.Rest * Quaternion.Euler(0f, 0f, signal.Angle);
            }
            foreach (Swing hammer in hammers)
            {
                float target = !dead && Rings(hammer.Z) ? Mathf.Lerp(-14f, 8f, 0.5f + 0.5f * Mathf.Sin(Time.time * 22f)) : 0f;
                if (target == hammer.Angle)
                    continue;
                hammer.Angle = target;
                hammer.Arm.localRotation = hammer.Rest * Quaternion.Euler(0f, 0f, target);
            }
            foreach (Lamp lamp in lamps)
            {
                bool stop = Near(lamp.Z, SignalReach);
                Show(lamp.Red, !dead && stop);
                Show(lamp.Green, !dead && !stop);
            }
        }

        static void Show(Renderer lens, bool on)
        {
            if (lens != null && lens.enabled != on)
                lens.enabled = on;
        }

        // Is there a train on a track this close?
        bool Near(float z, float reach)
        {
            for (int i = 0; i < Tracks; i++)
                if (occupied[i] && Mathf.Abs(DepotPlan.ZOf((DepotTrack)i) - z) <= reach)
                    return true;
            return false;
        }

        bool Rings(float z)
        {
            for (int i = 0; i < Tracks; i++)
                if (danger[i] && Mathf.Abs(DepotPlan.ZOf((DepotTrack)i) - z) <= BellReach)
                    return true;
            return false;
        }

        public void Destroy() => Object.Destroy(mesh);
    }
}
