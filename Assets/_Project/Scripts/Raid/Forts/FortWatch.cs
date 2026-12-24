using System.Collections.Generic;
using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    // Tells the player once that he comes to a stronghold, before anybody there can see him, and lets their radio play while
    // they have their peace: who hears music knows where he is.
    public sealed class FortWatch : MonoBehaviour
    {
        // a loop of this length; without the recording it stays silent
        public const string Music = "fort_radio";
        public const float MusicSeconds = 12f;
        const float MusicWithin = 40f, CheckEvery = 0.5f;

        Houses.House house;
        List<SquadBrain> squads;
        Vector3 radio;
        bool easy, warned;
        float nextCheck, nextMusic;

        public void Init(Houses.House fort, List<SquadBrain> live, Vector3 music, bool beginner)
        {
            house = fort;
            squads = live;
            radio = music + Vector3.up;
            easy = beginner;
        }

        public static string Warning(bool beginner) => beginner ? "RAIDER STRONGHOLD AHEAD! BETTER GO AROUND" : "RAIDER STRONGHOLD AHEAD";

        void Update()
        {
            if (house == null || Time.time < nextCheck)
                return;
            nextCheck = Time.time + CheckEvery;
            RaidManager manager = RaidManager.Instance;
            if (manager == null || manager.Player == null || !AnybodyLeft(out bool calm))
                return;
            float away = house.Away(manager.Player.transform.position) - FortPlanner.WallAt;
            if (!warned && away < FortPlan.WarnAt)
            {
                warned = true;
                RaidEscalation.Announce(Warning(easy));
            }
            if (!calm || away > MusicWithin || Time.time < nextMusic)
                return;
            nextMusic = Time.time + MusicSeconds;
            Audio.Sfx.Play(Music, radio, 0.55f);
        }

        bool AnybodyLeft(out bool calm)
        {
            int alive = 0;
            calm = true;
            foreach (SquadBrain squad in squads)
                if (squad != null)
                {
                    alive += squad.Alive(out bool idle);
                    calm &= idle;
                }
            return alive > 0;
        }
    }
}
