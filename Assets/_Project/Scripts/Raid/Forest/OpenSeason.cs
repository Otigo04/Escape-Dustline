using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // Open season: a flare goes up over the player, and two squads come for him. They know where the flare was, from there on
    // only his footprints lead them; on a way, on the ice or in a storm they lose him. Whoever beats them gets their cash box.
    public sealed class OpenSeason
    {
        public const float LeadSeconds = 60f, Seconds = 120f;
        const float From = 34f, To = 90f, ThinkEvery = 1.5f, TrailRadius = 14f;
        const float FlareSeconds = 7f, FlareHeight = 9f;

        readonly Transform flare;
        readonly Light light;
        readonly List<SquadBrain> squads = new List<SquadBrain>();
        float t, nextThink;
        Vector3 last;

        public bool Running { get; private set; }
        public Vector3 Place { get; private set; }

        public OpenSeason(Transform parent)
        {
            flare = new GameObject("Season Flare").transform;
            flare.SetParent(parent, false);
            HazardParts.Box(flare, "Flare", Vector3.zero, Vector3.one * 0.35f, new Color(1f, 0.32f, 0.2f), true);
            if (Profile.GraphicsApplier.Knobs.EffectLights != Profile.EffectLights.None)
                light = ForestModels.Lamp(flare, "Flare Light", Vector3.zero, new Color(1f, 0.35f, 0.22f), 22f, 0f);
            flare.gameObject.SetActive(false);
        }

        public bool Begin(Vector3 player, System.Random random)
        {
            squads.Clear();
            int first = random.Next(ForestLayout.ReinforcementSpots.Length);
            for (int i = 0; i < ForestLayout.ReinforcementSpots.Length && squads.Count < 2; i++)
            {
                Vector3 at = ForestModels.Ground(ForestLayout.ReinforcementSpots[(first + i) % ForestLayout.ReinforcementSpots.Length]);
                float far = (at - player).magnitude;
                if (far < From || far > To || AbilityFx.OnScreen(at))
                    continue;
                string[] who = squads.Count == 0 ? new[] { EnemyRoster.Marksman, EnemyRoster.Rifleman, EnemyRoster.Raider } : new[] { EnemyRoster.Shotgunner, EnemyRoster.Rifleman, EnemyRoster.Raider };
                SquadBrain squad = EventSquads.Spawn("Squad (Open Season)", who, at, 0.6f, SquadRoutine.Guard, null);
                if (squad == null)
                    continue;
                squad.SendTo(player);
                squads.Add(squad);
                Place = last = at;
            }
            if (squads.Count == 0)
                return false;
            Running = true;
            t = 0f;
            nextThink = 8f;
            flare.position = player;
            flare.gameObject.SetActive(true);
            ForestSounds.Play("season_flare", player);
            ForestSounds.PlayFlat("season_horn", 0.6f);
            return true;
        }

        public void Tick(float dt, Health player, EventLoot loot)
        {
            t += dt;
            Burn();
            int alive = 0;
            bool placed = false;
            bool think = t >= nextThink && t < LeadSeconds;
            if (think)
                nextThink = t + ThinkEvery;
            foreach (SquadBrain squad in squads)
            {
                if (squad == null)
                    continue;
                RangedEnemy leader = null;
                foreach (RangedEnemy member in squad.Members)
                {
                    if (member == null || member.Health == null || member.Health.IsDead)
                        continue;
                    alive++;
                    leader = leader != null ? leader : member;
                }
                if (leader == null)
                    continue;
                if (!placed)
                    Place = last = new Vector3(leader.transform.position.x, 0f, leader.transform.position.z);
                placed = true;
                if (think && !leader.IsEngaged)
                    Lead(squad, leader);
            }
            if (alive == 0)
            {
                loot.Make(EventLoot.Weapons, last, Quaternion.LookRotation(Vector3.back), null);
                CombatFx.Sparkle(last + Vector3.up * 0.6f);
                Stop();
            }
            else if (t >= Seconds)
                Stop();
        }

        // Along the prints when there are some close by, otherwise to the nearest ones they could come across.
        static void Lead(SquadBrain squad, RangedEnemy leader)
        {
            SnowTracks tracks = SnowTracks.Current;
            if (tracks == null)
                return;
            Vector3 at = leader.transform.position;
            if (tracks.TryFollow(at, TrackKind.Player, TrailRadius, out Vector3 next))
            {
                squad.SendTo(next);
                tracks.Report();
                tracks.Shout(leader);
                return;
            }
            int print = tracks.Log.Nearest(at.x, at.z, TrackKind.Player, Time.time);
            if (print >= 0 && tracks.Log.Sqr(print, at.x, at.z) > TrailRadius * TrailRadius)
                squad.SendTo(new Vector3(tracks.Log[print].X, 0f, tracks.Log[print].Z));
        }

        void Burn()
        {
            if (!flare.gameObject.activeSelf)
                return;
            if (t > FlareSeconds)
            {
                flare.gameObject.SetActive(false);
                return;
            }
            // up quickly, then it sinks slowly
            float high = t < 1f ? FlareHeight * Mathf.Sin(t * Mathf.PI * 0.5f) : FlareHeight - (t - 1f) * 0.6f;
            flare.position = new Vector3(flare.position.x, high, flare.position.z);
            if (light != null)
                light.intensity = Mathf.Min(1f, FlareSeconds - t) * (3f + Mathf.Sin(t * 31f) * 0.5f);
        }

        void Stop()
        {
            Running = false;
            flare.gameObject.SetActive(false);
        }
    }
}
