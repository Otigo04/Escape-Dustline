using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    // The raft on its rope: whoever stands on it is pulled across the river in 6 s and may shoot on the way. It comes over
    // by itself when he waits on the other bank. Enemies do not ride.
    public sealed class RopeRaft : MonoBehaviour
    {
        const float BoardWithin = 1.35f, BoardSeconds = 0.45f, Top = 0.2f;
        // waits on the wrong side: this close to its landing calls it
        const float CallWithin = 5f, CallSeconds = 0.8f;
        // of the models: the rope runs through both rollers
        const string RopeModel = "Place_RaftRope";
        const float RopeHeight = 1.09f, RopeAside = 1.4f, RollerRadius = 0.09f, SoundEvery = 2.3f;

        readonly RaftCrossing crossing = new RaftCrossing();
        Transform raft;
        readonly Transform[] rollers = new Transform[2];
        readonly Quaternion[] rollerRest = new Quaternion[2];
        Vector3 west, east;
        float stood, called, nextSound;
        // has to step off first, so nobody goes back and forth for ever
        bool mustLeave;

        public bool East => crossing.East;
        public bool Moving => crossing.Moving;

        public static RopeRaft Create(Transform parent)
        {
            Transform root = QuarryModels.Empty("Rope Raft", parent, Vector3.zero);
            var made = root.gameObject.AddComponent<RopeRaft>();
            made.Build();
            return made;
        }

        void Build()
        {
            west = CheckpointPlan.RaftWest;
            east = CheckpointPlan.RaftEast;
            raft = CheckpointModels.Make(CheckpointContent.Raft, transform, west, 0f);
            if (raft == null)
            {
                raft = QuarryModels.Empty(CheckpointContent.Raft, transform, west);
                for (int i = 0; i < 6; i++)
                    HazardParts.Box(raft, "Log", new Vector3(0f, 0.08f, -1.25f + i * 0.5f), new Vector3(3.4f, 0.2f, 0.44f), i % 2 == 0 ? QuarryModels.Rust : new Color(0.5f, 0.36f, 0.22f));
                foreach (float x in new[] { -1.4f, 1.4f })
                    HazardParts.Box(raft, "Post", new Vector3(x, 0.55f, RopeAside), new Vector3(0.12f, 1.1f, 0.12f), CheckpointModels.Steel);
            }
            raft.gameObject.AddComponent<CameraRig.StaysSolid>();
            for (int i = 0; i < 2; i++)
            {
                rollers[i] = HazardParts.Find(raft, i == 0 ? "Anim_Roller_W" : "Anim_Roller_E");
                if (rollers[i] != null)
                    rollerRest[i] = rollers[i].localRotation;
            }
            Vector3 middle = (west + east) * 0.5f + Vector3.forward * RopeAside;
            // the scene has it (CheckpointLayout.RaftRope); only without it a plain line is drawn
            var found = new List<Transform>();
            ForestModels.InScene(RopeModel, middle, 2f, found);
            if (found.Count > 0)
                return;
            LineRenderer rope = AbilityFx.Line("Rope", transform, HazardParts.Dark, 0.07f, 9);
            Vector3 aside = Vector3.forward * RopeAside, from = west + Vector3.left * 2f, to = east + Vector3.right * 2f;
            for (int i = 0; i < 9; i++)
            {
                float s = i / 8f;
                rope.SetPosition(i, Vector3.Lerp(from, to, s) + aside + Vector3.up * (RopeHeight - 0.5f * s * (1f - s)));
            }
            rope.enabled = true;
            foreach (Vector3 end in new[] { from, to })
                HazardParts.Box(transform, "Rope Post", end + aside + Vector3.up * 0.6f, new Vector3(0.18f, 1.2f, 0.18f), QuarryModels.Rust);
        }

        Vector3 Lies => Vector3.Lerp(west, east, crossing.Share);

        // The player asks to be taken along: null, or the way across.
        public OldTownTravel Tick(float dt, Health player, Vector3 feet, bool free)
        {
            bool arrived = crossing.Tick(dt);
            Vector3 at = Lies;
            // bobs in the water
            float bob = crossing.Moving ? Mathf.Sin(Time.time * 3.1f) : 0f;
            raft.SetPositionAndRotation(at + Vector3.up * (0.03f * bob), Quaternion.Euler(1.4f * bob, 0f, 1.1f * Mathf.Sin(Time.time * 2.3f) * (crossing.Moving ? 1f : 0f)));
            // they roll along the rope
            Quaternion rolled = Quaternion.AngleAxis(Mathf.Repeat((at.x - west.x) / RollerRadius * Mathf.Rad2Deg, 360f), Vector3.forward);
            for (int i = 0; i < 2; i++)
                if (rollers[i] != null)
                    rollers[i].localRotation = rolled * rollerRest[i];
            if (arrived)
                BorderSounds.Play(BorderSounds.RaftLands, at);
            if (crossing.Moving)
            {
                if (Time.time >= nextSound)
                {
                    nextSound = Time.time + SoundEvery;
                    BorderSounds.Play(BorderSounds.Raft, at, 0.6f);
                }
                return null;
            }
            float far = Flat(feet, at);
            bool level = World.Storeys.Same(feet.y, 0f);
            if (far > BoardWithin * 1.5f)
                mustLeave = false;
            stood = free && level && !mustLeave && far <= BoardWithin ? stood + dt : 0f;
            if (stood >= BoardSeconds)
            {
                stood = 0f;
                if (!OldTownPathParts.Landing(0f, East ? east : west, Shore(!East), out _))
                    return null;
                mustLeave = true;
                Go();
                return new Ride(this, feet - at);
            }
            called = level && Flat(feet, East ? west : east) < CallWithin ? called + dt : 0f;
            if (called >= CallSeconds)
            {
                called = 0f;
                Go();
            }
            return null;
        }

        void Go()
        {
            nextSound = 0f;
            crossing.Go();
        }

        // On the bank he steps off a little further in.
        Vector3 Shore(bool isEast) => isEast ? east + Vector3.right * 0.6f : west + Vector3.left * 0.6f;

        static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        // Stands on the raft where he stepped on it.
        sealed class Ride : OldTownTravel
        {
            readonly RopeRaft raft;
            readonly Vector3 stands;

            public Ride(RopeRaft raft, Vector3 stands)
            {
                this.raft = raft;
                stands.y = 0f;
                this.stands = Vector3.ClampMagnitude(stands, 0.9f);
                Feet = raft.Lies + this.stands + Vector3.up * Top;
            }

            public override bool Advance(float dt)
            {
                Feet = raft.Lies + stands + Vector3.up * Top;
                if (raft.Moving)
                    return true;
                bool east = raft.East;
                Feet = OldTownPathParts.Landing(0f, east ? raft.west : raft.east, raft.Shore(east), out Vector3 down) ? down : raft.Shore(east);
                return false;
            }
        }
    }
}
