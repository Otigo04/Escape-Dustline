using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.Enemies
{
    // One row the Reaper cuts through the ground: a red line first, then the cut runs along it. It passes under bales and
    // bags and only ends at something as high as a wall.
    public sealed class ReaperRow
    {
        // what is lower than this does not stop it
        const float Over = 1.9f;
        const float ChaffEvery = 1.6f;
        static readonly Color Earth = new Color(0.62f, 0.46f, 0.24f);

        readonly GroundMark mark;
        Vector3 from, direction, line;
        float length, gone, nextChaff;

        public bool Runs { get; private set; }

        public ReaperRow(GroundMark lane) => mark = lane;

        public void Aim(Vector3 ground, Vector3 way, bool overCrop, float cropTop)
        {
            from = ground;
            direction = way;
            line = overCrop ? ground + Vector3.up * cropTop : ground;
            length = Mathf.Max(1.5f, AbilityFx.FreeWay(ground + Vector3.up * Over, way, ReaperMath.RowLength, 0.2f));
        }

        public void Warn(float filled) => mark.ShowLane(line, direction, ReaperMath.RowWidth, length, filled);

        public void Go()
        {
            Runs = true;
            gone = nextChaff = 0f;
        }

        public void Stop()
        {
            Runs = false;
            mark.Hide();
        }

        // hit: who was already cut by this set.
        public void Tick(float dt, float damage, GameObject source, Faction faction, List<Health> hit)
        {
            if (!Runs)
                return;
            float now = Mathf.Min(length, gone + ReaperMath.RowSpeed * dt);
            Vector3 a = from + direction * gone, b = from + direction * now;
            for (int i = Health.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Health.Active.Count)
                    continue;
                Health victim = Health.Active[i];
                if (victim.gameObject == source || hit.Contains(victim) || !BossMath.InLane(a, direction, victim.transform.position, now - gone, ReaperMath.RowWidth * 0.5f))
                    continue;
                if (AbilityFx.Hurt(victim, a, damage, source, faction, 5f))
                    hit.Add(victim);
            }
            Wheat.CutStrip(a, b, ReaperMath.RowWidth);
            while (nextChaff <= now)
            {
                CombatFx.Splinters(from + direction * nextChaff + Vector3.up * 0.15f, DestructibleKind.Sandbag, Earth);
                nextChaff += ChaffEvery;
            }
            gone = now;
            Warn(1f);
            if (gone >= length)
                Stop();
        }
    }
}
