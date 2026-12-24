using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Raid;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // On a squad the raiders keep outside of the map's own ones: the guards of a camp and the patrols (RaiderCamps).
    public sealed class RoamingSquad : MonoBehaviour { }

    // Calls squads that are on the map already to a spot: the horn and the alarm of a camp. Nobody new is made, so what is
    // cleared stays cleared. Bosses and their guards never come. Where everybody stays in his house, his section or his
    // ship (FactionFeud.AllowedOn), only camps and patrols answer.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class RaiderCalls
    {
        static readonly List<RaiderMath.Hearer> hearers = new List<RaiderMath.Hearer>();

        // Returns how many squads are on their way.
        public static int Call(Vector3 caller, Vector3 to, float reach, int most, Faction side)
        {
            if (most <= 0 || SquadBrain.All.Count == 0)
                return 0;
            IReadOnlyList<SquadBrain> all = SquadBrain.All;
            bool everybody = FactionFeud.AllowedOn(RaidMaps.ForScene(all[0].gameObject.scene.name));
            hearers.Clear();
            for (int i = 0; i < all.Count; i++)
                hearers.Add(new RaiderMath.Hearer(all[i].Home, Comes(all[i], caller, side, everybody)));
            List<int> come = RaiderMath.WhoComes(hearers, caller, reach, most);
            foreach (int i in come)
                all[i].SendTo(to);
            return come.Count;
        }

        static bool Comes(SquadBrain squad, Vector3 caller, Faction side, bool everybody)
        {
            if (squad.Faction != side || squad.Stays || !everybody && !squad.TryGetComponent(out RoamingSquad _) || !Storeys.Same(squad.Home, caller))
                return false;
            foreach (RangedEnemy member in squad.Members)
                if (member != null && member.Definition != null && member.Definition.Rank == EnemyRank.Boss)
                    return false;
            return squad.Alive(out bool idle) > 0 && idle;
        }
    }
}
