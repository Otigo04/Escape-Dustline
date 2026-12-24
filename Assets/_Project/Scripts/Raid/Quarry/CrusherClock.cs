using UnityEngine;

namespace Dustline.Raid
{
    public enum CrusherPhase { Rest, Warn, Run, Pause }

    // The beat of the crusher: somebody pulls the lever, the lamp warns for 2 s, belt and jaws run for 30 s, and the lever is
    // dead for 20 s after that.
    public sealed class CrusherClock
    {
        public const float WarnSeconds = 2f, RunSeconds = 30f, PauseSeconds = 20f;
        public const float BlowEvery = 0.8f;
        public const float BeltSpeed = 3f * Dustline.World.Pace.Walk;
        public const float BlowDamage = 60f;
        // the part of the belt where the jaws reach
        const float JawsFrom = 55.2f, JawsTo = 59f;

        float left, blow;

        public CrusherPhase Phase { get; private set; }
        public float Left => left;
        public bool Runs => Phase == CrusherPhase.Run;
        // 0 open, 1 shut
        public float Shut => Runs ? Mathf.Pow(1f - Mathf.Clamp01(blow / BlowEvery), 3f) : 0f;

        // False unless it rests.
        public bool Pull()
        {
            if (Phase != CrusherPhase.Rest)
                return false;
            Phase = CrusherPhase.Warn;
            left = WarnSeconds;
            return true;
        }

        // True when the jaws strike now.
        public bool Tick(float dt)
        {
            if (Phase == CrusherPhase.Rest)
                return false;
            left -= dt;
            if (left <= 0f)
            {
                Phase = Phase == CrusherPhase.Warn ? CrusherPhase.Run : Phase == CrusherPhase.Run ? CrusherPhase.Pause : CrusherPhase.Rest;
                left = Phase == CrusherPhase.Run ? RunSeconds : Phase == CrusherPhase.Pause ? PauseSeconds : 0f;
                blow = BlowEvery;
                return false;
            }
            if (!Runs)
                return false;
            blow -= dt;
            if (blow > 0f)
                return false;
            blow += BlowEvery;
            return true;
        }

        public static bool OnBelt(Vector3 p, float feet) =>
            p.x >= QuarryPlan.BeltFrom.x && p.x <= JawsTo && Mathf.Abs(p.z - QuarryPlan.BeltFrom.z) <= QuarryPlan.BeltWidth * 0.5f && feet < 1.5f;

        public static bool InJaws(Vector3 p, float feet) => p.x >= JawsFrom && OnBelt(p, feet);
    }
}
