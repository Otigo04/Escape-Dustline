using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    // The cable somebody stretched from the wall walk over the strip and the river, one way (LineRun). Whoever hangs on it
    // may shoot at everybody below (BorderShots); whoever dies on it falls.
    public sealed class EscapeLine : OldTownWay
    {
        const int PerLeg = 14;
        // the masts at the ends stand this far behind the place where one sets off and arrives; the one of the bend stands
        // this far outside of it (CheckpointLayout.LineMasts)
        const float PostBehind = 1.5f, MastAside = 0.9f, HoldSeconds = 0.35f, WheelRadius = 0.26f;

        readonly LineRun run;
        readonly BorderShots shots;
        readonly List<Transform> wheels = new List<Transform>();
        public LineRun Run => run;

        public EscapeLine(Transform parent, RoofThings things, BorderShots shots) : this(parent, things, shots,
            LineRun.Around(CheckpointPlan.EscapeLineFrom, CheckpointPlan.EscapeLineTo, CheckpointPlan.Eye, CheckpointPlan.EyeRadius)) { }

        // One pushes in the direction in which it leaves the wall.
        EscapeLine(Transform parent, RoofThings things, BorderShots shots, LineRun run) : base(run.From, run.Points[1], RoofJump.GapHalf, HoldSeconds)
        {
            this.run = run;
            this.shots = shots;
            IReadOnlyList<Vector3> points = run.Points;
            int last = points.Count - 1;
            Vector3 leaves = OldTownPathsMath.Way(run.From, points[1]), comes = OldTownPathsMath.Way(points[last - 1], run.To);
            var tied = new List<Vector3> { Mast(parent, things, run.From - leaves * PostBehind, leaves) };
            for (int i = 1; i < last; i++)
                tied.Add(Bend(parent, points[i], points[i - 1], points[i + 1]));
            tied.Add(Mast(parent, things, run.To + comes * PostBehind, comes));

            LineRenderer cable = AbilityFx.Line("Escape Cable", parent, HazardParts.Dark, 0.07f, PerLeg * last + 1);
            for (int i = 0; i <= PerLeg * last; i++)
            {
                int leg = Mathf.Min(i / PerLeg, last - 1);
                float share = (i - leg * PerLeg) / (float)PerLeg;
                cable.SetPosition(i, Vector3.Lerp(tied[leg], tied[leg + 1], share) + Vector3.down * LineRun.Sag(share));
            }
            cable.enabled = true;
            RoofJump.Mark(parent, things, run.From, leaves);
        }

        // The mast at an end, the cable runs along its x. Returns where the cable lies on it.
        Vector3 Mast(Transform parent, RoofThings things, Vector3 at, Vector3 way)
        {
            float yaw = Mathf.Atan2(-way.z, way.x) * Mathf.Rad2Deg;
            Transform mast = CheckpointModels.Make(CheckpointContent.CableMast, parent, at, yaw);
            if (mast == null)
            {
                mast = QuarryModels.Empty(CheckpointContent.CableMast, parent, at, yaw);
                HazardParts.Box(mast, "Pole", new Vector3(0f, LineRun.MastCable * 0.5f, 0f), new Vector3(0.24f, LineRun.MastCable, 0.24f), CheckpointModels.Steel);
                HazardParts.Box(mast, "Foot", new Vector3(0f, 0.12f, 0f), new Vector3(0.9f, 0.24f, 0.9f), CheckpointModels.Concrete);
            }
            if (at.y > 1f)
                things.Add(mast);
            OldTownPathParts.Rail(parent, "Cable Mast", at + Vector3.up * 2.5f, new Vector3(1.2f, 5f, 1.2f), yaw, true);
            return Tied(mast);
        }

        // The mast that carries the cable around The Eye. The scene has it (CheckpointLayout.LineMasts), it stands on the
        // outer side of the bend, so nobody rides into it. Only a scene without it gets one here.
        Vector3 Bend(Transform parent, Vector3 at, Vector3 before, Vector3 after)
        {
            var found = new List<Transform>();
            ForestModels.InScene(CheckpointContent.CableMast, at, 3f, found);
            if (found.Count > 0)
                return Tied(found[0]);
            Vector3 inwards = OldTownPathsMath.Way(at, before) + OldTownPathsMath.Way(at, after);
            Vector3 aside = inwards.sqrMagnitude > 0.0001f ? -inwards.normalized : Vector3.back;
            return Mast(parent, null, at + aside * MastAside, OldTownPathsMath.Way(before, after));
        }

        Vector3 Tied(Transform mast)
        {
            Transform wheel = HazardParts.Find(mast, "Anim_Wheel"), point = HazardParts.Find(mast, "Point_Cable");
            if (wheel != null)
                wheels.Add(wheel);
            return point != null ? point.position : mast.position + Vector3.up * LineRun.MastCable;
        }

        public override OldTownTravel Begin(Vector3 feet, Health player) =>
            OldTownPathParts.Landing(0f, run.Points[run.Points.Count - 2], run.To, out _) ? new Ride(this, feet) : null;

        sealed class Ride : OldTownTravel
        {
            const float SoundEvery = 2.2f;

            readonly EscapeLine owner;
            readonly Vector3 start;
            float time, nextSound, along;

            public Ride(EscapeLine owner, Vector3 feet)
            {
                this.owner = owner;
                start = feet;
                Feet = feet;
            }

            public override void Begun(Health player) => owner.shots.Hanging = true;

            public override void Over() => owner.shots.Hanging = false;

            public override OldTownTravel Fallen() => new OldTownFall(Feet);

            public override bool Advance(float dt)
            {
                time += dt;
                LineRun run = owner.run;
                Vector3 at = run.Feet(time);
                float now = run.Along(time);
                foreach (Transform wheel in owner.wheels)
                    if (wheel != null)
                        wheel.Rotate(0f, 0f, (along - now) / WheelRadius * Mathf.Rad2Deg, Space.Self);
                along = now;
                // from where he stood to the handle
                Feet = time < LineRun.HopSeconds ? at + (start - run.From) * (1f - time / LineRun.HopSeconds) : at;
                if (time >= nextSound && time < run.Seconds - 0.6f)
                {
                    nextSound = time + SoundEvery;
                    BorderSounds.Play(BorderSounds.Line, Feet, 0.75f, 1.15f);
                }
                if (time < run.Seconds)
                    return true;
                Feet = OldTownPathParts.Landing(0f, run.Points[run.Points.Count - 2], run.To, out Vector3 down) ? down : run.To;
                BorderSounds.Play(BorderSounds.LineEnd, Feet);
                QuarryPuffs.Burst(Feet, 0.5f, CheckpointModels.Dust, 5);
                Fx.CombatFx.Shake(0.2f);
                return false;
            }
        }
    }
}
