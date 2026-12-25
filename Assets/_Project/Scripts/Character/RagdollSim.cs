using UnityEngine;

namespace Dustline.Characters
{
    // A limp body as fifteen balls and the distances between them, without Unity's physics: a body on the ground must not
    // stop bullets, sight lines or feet, and nearly every query of the game asks all layers. The world is a delegate, so
    // the tests need no scene. CharacterRagdoll puts the bones on it.
    public sealed class RagdollSim
    {
        public const int Pelvis = 0, Neck = 1, Head = 2, ShoulderL = 3, ShoulderR = 4, ElbowL = 5, ElbowR = 6, HandL = 7, HandR = 8,
            HipL = 9, HipR = 10, KneeL = 11, KneeR = 12, FootL = 13, FootR = 14, Count = 15;

        public interface IWorld
        {
            // The way of a ball. True if something solid stops it: at is then where it stops, just off the surface.
            bool Sweep(Vector3 from, Vector3 to, float radius, out Vector3 at, out Vector3 normal);
            // the ground below a point, searched from this much above it
            bool Ground(Vector3 point, float above, out float y);
        }

        const float Step = 1f / 60f, Gravity = 13f, MaxSpeed = 13f;
        const int MostSteps = 4, Rounds = 6;
        const float AirDrag = 0.4f, GroundGrip = 9f;
        const float Still = 0.14f, StillFor = 0.35f, Longest = 3f, GrowSeconds = 0.3f;

        // radii in metres of the model
        static readonly float[] Radii = { 0.13f, 0.12f, 0.16f, 0.09f, 0.09f, 0.06f, 0.06f, 0.055f, 0.055f, 0.09f, 0.09f, 0.07f, 0.07f, 0.065f, 0.065f };

        struct Rod
        {
            public int A, B;
            public float Length, Stiff;
            // only pushes apart when it gets shorter than Length
            public bool Least;
            // comes in slowly, whoever goes limp on his knees must not jump
            public bool Slow;
        }

        static readonly (int a, int b, float stiff)[] Bones =
        {
            (Pelvis, Neck, 1f), (Pelvis, HipL, 1f), (Pelvis, HipR, 1f), (HipL, HipR, 1f),
            (Neck, ShoulderL, 1f), (Neck, ShoulderR, 1f), (ShoulderL, ShoulderR, 1f),
            (HipL, ShoulderL, 0.35f), (HipR, ShoulderR, 0.35f), (HipL, ShoulderR, 0.35f), (HipR, ShoulderL, 0.35f),
            (Neck, Head, 1f), (Head, ShoulderL, 0.2f), (Head, ShoulderR, 0.2f), (Head, Pelvis, 0.08f),
            (ShoulderL, ElbowL, 1f), (ElbowL, HandL, 1f), (ShoulderR, ElbowR, 1f), (ElbowR, HandR, 1f),
            (HipL, KneeL, 1f), (KneeL, FootL, 1f), (HipR, KneeR, 1f), (KneeR, FootR, 1f)
        };

        // never closer than this, in metres of the model: no limb inside the body, no joint folded flat
        static readonly (int a, int b, float least)[] Apart =
        {
            (ShoulderL, HandL, 0.22f), (ShoulderR, HandR, 0.22f), (HipL, FootL, 0.27f), (HipR, FootR, 0.27f),
            (KneeL, KneeR, 0.16f), (FootL, FootR, 0.15f), (KneeL, Neck, 0.34f), (KneeR, Neck, 0.34f),
            (HandL, Neck, 0.24f), (HandR, Neck, 0.24f), (HandL, Pelvis, 0.22f), (HandR, Pelvis, 0.22f),
            (ElbowL, Pelvis, 0.24f), (ElbowR, Pelvis, 0.24f), (Head, Pelvis, 0.42f)
        };

        // A big body in a wide coat: the legs do not fold up into it. In metres of the model, 0.86 is a straight leg.
        const float LegsOut = 0.74f, StretchSeconds = 0.9f;

        public readonly Vector3[] Points = new Vector3[Count];
        readonly Vector3[] before = new Vector3[Count], speed = new Vector3[Count], push = new Vector3[Count];
        readonly bool[] touched = new bool[Count];
        // against the ground a big body is as thick as its belly, against walls never wider than an ordinary one
        readonly float[] radius = new float[Count], slim = new float[Count];
        readonly Rod[] rods;
        readonly IWorld world;
        readonly float size;
        float rest, still;

        public float Age { get; private set; }
        public bool Settled { get; private set; }

        // points: where the joints are now. size: the scale of the figure. belly: the radius of a big body, 0 for the ordinary one.
        public RagdollSim(Vector3[] points, float size, IWorld world, float belly = 0f)
        {
            this.world = world;
            this.size = size;
            for (int i = 0; i < Count; i++)
            {
                Points[i] = points[i];
                radius[i] = slim[i] = Radii[i] * size;
            }
            radius[Pelvis] = Mathf.Max(radius[Pelvis], belly);
            radius[Neck] = Mathf.Max(radius[Neck], belly * 0.8f);
            bool big = belly > 0f;
            rods = new Rod[Bones.Length + Apart.Length + (big ? 2 : 0)];
            int n = 0;
            foreach (var (a, b, stiff) in Bones)
                rods[n++] = new Rod { A = a, B = b, Length = Vector3.Distance(points[a], points[b]), Stiff = stiff };
            foreach (var (a, b, least) in Apart)
            {
                // hands and what they hold stay outside of the belly
                bool arm = big && b == Pelvis && a != Head;
                rods[n++] = new Rod { A = a, B = b, Length = arm ? Mathf.Max(least * size, belly * 1.15f) : least * size, Stiff = 0.5f, Least = true, Slow = arm };
            }
            if (big)
            {
                rods[n++] = new Rod { A = FootL, B = Neck, Length = LegsOut * size, Stiff = 0.5f, Least = true, Slow = true };
                rods[n] = new Rod { A = FootR, B = Neck, Length = LegsOut * size, Stiff = 0.5f, Least = true, Slow = true };
            }
            // a hand that reaches into a wall comes out of it
            for (int i = 0; i < Count; i++)
                if (i != Pelvis && world.Sweep(Points[Pelvis], Points[i], slim[i], out Vector3 at, out _))
                    Points[i] = at;
        }

        public float RadiusOf(int point) => radius[point];

        public void SetSpeed(int point, Vector3 value) => speed[point] = Vector3.ClampMagnitude(value, MaxSpeed);

        // A shove for the whole body; more of it goes to what is near the place that was hit.
        public void Hit(Vector3 velocity, Vector3 at)
        {
            for (int i = 0; i < Count; i++)
            {
                float near = Mathf.Clamp01(1f - Vector3.Distance(Points[i], at) / (0.6f * size));
                SetSpeed(i, speed[i] + velocity * (0.6f + 0.8f * near));
            }
            Wake();
        }

        // Thrown by a blast: what is higher flies faster, so the body turns over.
        public void Throw(Vector3 velocity)
        {
            for (int i = 0; i < Count; i++)
            {
                float high = Mathf.Clamp01((Points[i].y - Points[FootL].y) / size);
                SetSpeed(i, speed[i] + velocity * (0.7f + 0.5f * high) + Vector3.up * (velocity.magnitude * 0.35f));
            }
            Wake();
        }

        void Wake()
        {
            still = 0f;
            Settled = false;
        }

        public void Tick(float dt)
        {
            if (Settled)
                return;
            rest = Mathf.Min(rest + dt, Step * MostSteps);
            while (rest >= Step && !Settled)
            {
                rest -= Step;
                Move(Step);
            }
        }

        void Move(float dt)
        {
            Age += dt;
            for (int i = 0; i < Count; i++)
            {
                before[i] = Points[i];
                speed[i] = Vector3.ClampMagnitude(speed[i] + Vector3.down * (Gravity * dt), MaxSpeed);
                Points[i] += speed[i] * dt;
                touched[i] = false;
            }

            for (int round = 0; round < Rounds; round++)
            {
                foreach (Rod rod in rods)
                    Hold(rod);
                Bend(HipL, KneeL, FootL, 1f);
                Bend(HipR, KneeR, FootR, 1f);
                Bend(ShoulderL, ElbowL, HandL, -1f);
                Bend(ShoulderR, ElbowR, HandR, -1f);
            }

            float fastest = 0f;
            for (int i = 0; i < Count; i++)
            {
                Collide(i);
                Vector3 v = (Points[i] - before[i]) / dt - push[i] / dt;
                v *= Mathf.Exp(-(touched[i] ? GroundGrip : AirDrag) * dt);
                speed[i] = Vector3.ClampMagnitude(v, MaxSpeed);
                fastest = Mathf.Max(fastest, speed[i].magnitude);
            }

            still = fastest < Still * size ? still + dt : 0f;
            if (still >= StillFor || Age >= Longest && touched[Pelvis] || Age >= Longest * 2f)
                Settled = true;
        }

        void Hold(in Rod rod)
        {
            Vector3 way = Points[rod.B] - Points[rod.A];
            float length = way.magnitude;
            float wanted = rod.Slow ? rod.Length * Mathf.Lerp(0.5f, 1f, Age / StretchSeconds) : rod.Length;
            if (length < 1e-5f || rod.Least && length >= wanted)
                return;
            Vector3 move = way * ((length - wanted) / length * 0.5f * rod.Stiff);
            Points[rod.A] += move;
            Points[rod.B] -= move;
        }

        // The way the body looks, from hips and shoulders.
        public Vector3 Forward => Vector3.Cross(Points[HipR] - Points[HipL] + Points[ShoulderR] - Points[ShoulderL], Points[Neck] - Points[Pelvis]).normalized;

        // Knees bend forwards (side 1), elbows backwards (-1).
        void Bend(int from, int joint, int end, float side)
        {
            Vector3 ahead = Forward * side;
            float wrong = -Vector3.Dot(Points[joint] - (Points[from] + Points[end]) * 0.5f, ahead);
            if (wrong <= 0f)
                return;
            Vector3 move = ahead * (wrong * 0.3f);
            Points[joint] += move;
            Points[from] -= move * 0.5f;
            Points[end] -= move * 0.5f;
        }

        void Collide(int i)
        {
            push[i] = Vector3.zero;
            // a big belly that begins in the ground grows out of it instead of jumping
            float r = Mathf.Lerp(slim[i], radius[i], Age / GrowSeconds);
            if (world.Sweep(before[i], Points[i], slim[i], out Vector3 at, out Vector3 normal))
            {
                touched[i] = true;
                // along the surface with what is left of the way
                Vector3 slide = Vector3.ProjectOnPlane(Points[i] - at, normal);
                Vector3 goal = at + slide;
                Points[i] = slide.sqrMagnitude > 1e-8f && world.Sweep(at, goal, slim[i], out Vector3 next, out _) ? next : goal;
            }
            if (world.Ground(Points[i], r + 0.25f * size, out float y) && Points[i].y < y + r)
            {
                touched[i] = true;
                float up = y + r - Points[i].y;
                Points[i].y += up;
                // lifted, not thrown: no speed from what only corrects the depth
                float fall = Mathf.Max(0f, before[i].y - (Points[i].y - up));
                push[i] = Vector3.up * Mathf.Max(0f, up - fall);
            }
        }
    }
}
