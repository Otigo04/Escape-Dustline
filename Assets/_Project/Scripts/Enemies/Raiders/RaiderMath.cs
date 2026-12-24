using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Enemies
{
    // The rules of the raiders' specialists as plain numbers, so they can be tested without a scene.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class RaiderMath
    {
        // ----- medic -----

        public const float MedicReach = 10f;
        // whoever has more than this left does not need him
        public const float WoundedBelow = 0.75f;
        // share of the full health per second
        public const float HealPerSecond = 0.09f;

        // The one with the least health left, among those in reach. -1: nobody needs him.
        public static int PickPatient(IReadOnlyList<float> healthShare, IReadOnlyList<float> distance)
        {
            int best = -1;
            for (int i = 0; i < healthShare.Count; i++)
                if (healthShare[i] > 0f && healthShare[i] < WoundedBelow && distance[i] <= MedicReach && (best < 0 || healthShare[i] < healthShare[best]))
                    best = i;
            return best;
        }

        // ----- grenadier -----

        public const int Shells = 3;
        // from one ring to the next; a ring is smaller than that is wide, so there is always a gap to stand in to the side
        public const float ShellStep = 2.6f;
        public const float ShellRadius = 1.7f;

        // Where the shells come down: in a line that walks over the player, the first one short of him. way: from the
        // grenadier to the player, flat and of length 1.
        public static Vector3 ShellSpot(Vector3 player, Vector3 way, int shell) => player + way * ((shell - 1) * ShellStep);

        // ----- calling squads -----

        public readonly struct Hearer
        {
            public readonly Vector3 Home;
            public readonly bool Free;

            public Hearer(Vector3 home, bool free)
            {
                Home = home;
                Free = free;
            }
        }

        // Which squads come when somebody calls (indexes): the nearest ones that are free, at most so many. Whoever is as
        // near as next to the caller hears it anyway and does not count.
        public static List<int> WhoComes(IReadOnlyList<Hearer> squads, Vector3 caller, float reach, int most)
        {
            var come = new List<int>();
            for (int i = 0; i < squads.Count; i++)
                if (squads[i].Free && BossMath.FlatDistance(squads[i].Home, caller) <= reach)
                    come.Add(i);
            come.Sort((a, b) => BossMath.FlatDistance(squads[a].Home, caller).CompareTo(BossMath.FlatDistance(squads[b].Home, caller)));
            if (come.Count > most)
                come.RemoveRange(Mathf.Max(0, most), come.Count - Mathf.Max(0, most));
            return come;
        }

        // ----- machine gunner -----

        // How far his gun turns in so many seconds of fire, in degrees: less than a player who walks across at 5 m/s
        // needs at ten metres, so walking to the side always gets out of it.
        public const float SweepDegreesPerSecond = 22f;
    }

    public enum SweepStep { Ready, SetUp, Fire, Hot }

    // The machine gunner's rhythm: sets the gun up (the cone shows), fires, then the barrel is too hot and he is open.
    public sealed class SweepState
    {
        readonly float setUp, fire, hot;
        float left;

        public SweepState(float setUp, float fire, float hot)
        {
            this.setUp = setUp;
            this.fire = fire;
            this.hot = hot;
        }

        public SweepStep Step { get; private set; }

        // how far the running step is, 0 to 1
        public float Progress => Step == SweepStep.Ready ? 0f : 1f - Mathf.Clamp01(left / Mathf.Max(0.01f, LengthOf(Step)));

        float LengthOf(SweepStep step) => step == SweepStep.SetUp ? setUp : step == SweepStep.Fire ? fire : hot;

        public bool Begin()
        {
            if (Step != SweepStep.Ready)
                return false;
            Go(SweepStep.SetUp);
            return true;
        }

        // Stopped in the middle: a gun that has fired still has to cool down.
        public void Stop() => Go(Step == SweepStep.Fire || Step == SweepStep.Hot ? SweepStep.Hot : SweepStep.Ready);

        void Go(SweepStep step)
        {
            if (step == SweepStep.Hot && Step == SweepStep.Hot)
                return;
            Step = step;
            left = LengthOf(step);
        }

        public void Tick(float dt)
        {
            if (Step == SweepStep.Ready)
                return;
            left -= dt;
            if (left > 0f)
                return;
            Step = Step == SweepStep.SetUp ? SweepStep.Fire : Step == SweepStep.Fire ? SweepStep.Hot : SweepStep.Ready;
            left = LengthOf(Step);
        }
    }
}
