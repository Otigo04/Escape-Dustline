using System.Collections.Generic;
using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    // Something going on for beginners in Valeria: a raider and a scavenger who have found each other. Far from the player
    // everybody rests (EnemySleep), so their fight begins when he comes near enough to hear it: he can listen, wait and take
    // what is left, or meet the winner, who is hurt. And now and then shots from beyond the village (DistantFight).
    public sealed partial class RaiderCamps
    {
        const int QuarrelFromLevel = 2, TwoQuarrelsFromLevel = 5;
        // the raider stands so far from the scavenger, in his sight
        const float QuarrelApart = 5f;
        // from everybody else, so they do not mix in
        const float QuarrelAlone = 15f;

        void PlaceQuarrels()
        {
            gameObject.AddComponent<DistantFight>();
            if (level < QuarrelFromLevel)
                return;
            var others = new List<Vector3>();
            foreach (RangedEnemy enemy in FindObjectsByType<RangedEnemy>())
                others.Add(enemy.transform.position);
            int left = level < TwoQuarrelsFromLevel ? 1 : 2;
            // two sites are at least CampPlan.Apart from each other, so one fight at a time
            foreach (CampPlan.Site site in CampPlan.Shuffled(CampPlan.Sites(map.Id), random))
            {
                if (left <= 0 || alive + 2 > rules.Most)
                    return;
                if (ArrivalPlan.Flat(site.At, start) < CampPlan.FromStart || !ArrivalPlan.ClearOf(site.At, others, QuarrelAlone) || !Free(site))
                    continue;
                Quarrel(site);
                left--;
            }
        }

        void Quarrel(in CampPlan.Site site)
        {
            Vector3 way = Quaternion.Euler(0f, site.Yaw, 0f) * Vector3.right * (QuarrelApart * 0.5f);
            RangedEnemy raider = Make(EnemyRoster.Raider, site.At + way, Quaternion.LookRotation(-way), " (Quarrel)");
            RangedEnemy scavenger = Make(EnemyRoster.Scavenger, site.At - way, Quaternion.LookRotation(way), " (Quarrel)");
            if (raider != null)
                Squad("Squad Quarrel Raider " + site.Id, site.At + way, SquadRoutine.Guard, null, new List<RangedEnemy> { raider });
            if (scavenger != null)
                Squad("Squad Quarrel Scavenger " + site.Id, site.At - way, SquadRoutine.Guard, null, new List<RangedEnemy> { scavenger });
        }
    }

    // Shots from somewhere beyond the edge of the map, a short exchange every minute or so. Only to be heard.
    public sealed class DistantFight : MonoBehaviour
    {
        const float FirstAfter = 20f, GapMin = 45f, GapMax = 110f;
        const float Away = 34f;
        static readonly string[] kinds = { "rifle", "pistol", "smg", "shotgun" };

        float next;
        int left;
        Vector3 way;
        string kind;

        void Start() => next = Time.time + FirstAfter + Random.value * GapMin;

        void Update()
        {
            if (Time.time < next)
                return;
            RaidManager manager = RaidManager.Instance;
            if (manager == null || manager.Player == null || manager.State != RaidState.Running)
                return;
            if (left <= 0)
            {
                left = Random.Range(3, 9);
                way = Quaternion.Euler(0f, Random.value * 360f, 0f) * Vector3.forward * Away;
                kind = kinds[Random.Range(0, kinds.Length)];
            }
            left--;
            Audio.Sfx.DistantShot(kind, manager.Player.transform.position + way, 0.35f);
            // the other one shoots back
            if (Random.value < 0.35f)
                kind = kinds[Random.Range(0, kinds.Length)];
            next = Time.time + (left > 0 ? Random.Range(0.15f, 1.3f) : Random.Range(GapMin, GapMax));
        }
    }
}
