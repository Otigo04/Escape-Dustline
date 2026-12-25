using UnityEngine;

namespace Dustline.Raid
{
    // How much darker than usual the mine is right now: 0 as always, 1 almost black. The boss (Eternal Death) and the event
    // LampsOut ask for it, each under its own name; MineAmbience puts the darkest wish on lamps and ambient light.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class MineGloom
    {
        static readonly System.Collections.Generic.Dictionary<string, float> wishes = new System.Collections.Generic.Dictionary<string, float>();

        public static float Wanted
        {
            get
            {
                float most = 0f;
                foreach (float wish in wishes.Values)
                    most = Mathf.Max(most, wish);
                return most;
            }
        }

        // amount 0 takes the wish back
        public static void Ask(string who, float amount)
        {
            if (amount <= 0f)
                wishes.Remove(who);
            else
                wishes[who] = Mathf.Clamp01(amount);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset() => wishes.Clear();
    }
}
