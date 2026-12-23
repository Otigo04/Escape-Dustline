using Dustline.Combat;
using UnityEngine;

namespace Dustline.Raid
{
    // Run at the marked edge and leap over the alley. One of these per direction. Only the player jumps.
    public sealed class RoofJump : OldTownWay
    {
        public const float GapHalf = 1.1f;

        public RoofJump(Transform parent, RoofThings things, Vector3 from, Vector3 to) : base(from, to, GapHalf, 0.06f)
        {
            Vector3 way = OldTownPathsMath.Way(from, to);
            Mark(parent, things, from, way);
            OldTownPathParts.Rail(parent, "Jump Edge", from + way * (OldTownPathsMath.ToEdge - 0.1f) + Vector3.up * 0.45f, new Vector3(2.4f, 0.9f, 0.12f), OldTownPathParts.YawOf(way));
        }

        // The painted edge with the footprints. The model jumps to -z, its edge is 0.75 m before its middle.
        public static void Mark(Transform parent, RoofThings things, Vector3 from, Vector3 way)
        {
            Vector3 at = from + way * 0.45f + Vector3.up * 0.012f;
            float yaw = OldTownPathParts.YawOf(way);
            Transform mark = OldTownModels.Make(OldTownContent.JumpMark, parent, at, yaw + 180f);
            if (mark == null)
            {
                mark = QuarryModels.Empty(OldTownContent.JumpMark, parent, at, yaw);
                HazardParts.Box(mark, "Line", new Vector3(0f, 0.005f, 0.4f), new Vector3(2f, 0.01f, 0.16f), OldTownPathParts.Cream);
                for (int i = 0; i < 4; i++)
                    HazardParts.Box(mark, "Step", new Vector3(i % 2 == 0 ? -0.16f : 0.16f, 0.005f, -0.75f + i * 0.27f), new Vector3(0.13f, 0.01f, 0.24f), OldTownPathParts.Cream);
            }
            things.Add(mark);
        }

        public override OldTownTravel Begin(Vector3 feet, Health player)
        {
            float aside = OldTownPathsMath.Aside(feet, From, OldTownPathsMath.Way(From, To));
            return OldTownPathParts.Landing(aside, From, To, out Vector3 at) ? new Leap(feet, at) : null;
        }

        sealed class Leap : OldTownTravel
        {
            readonly Vector3 from, to;
            float time;

            public Leap(Vector3 from, Vector3 to)
            {
                this.from = from;
                this.to = to;
                Feet = from;
            }

            public override void Begun(Health player) => OldTownPathSounds.Play(OldTownPathSounds.Leap, from, 0.8f);

            public override bool Advance(float dt)
            {
                time += dt;
                Feet = OldTownPathsMath.Jump(from, to, time / OldTownPathsMath.JumpSeconds);
                if (time < OldTownPathsMath.JumpSeconds)
                    return true;
                OldTownPathSounds.Play(OldTownPathSounds.Land, to);
                QuarryPuffs.Burst(to, 0.4f, QuarryPuffs.Dust, 5, 0.6f);
                return false;
            }
        }
    }
}
