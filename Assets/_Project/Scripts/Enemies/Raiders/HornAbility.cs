using Dustline.Combat;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Hornblower fights little and runs well. Once he has seen the player he stops and blows his horn: when he gets to
    // the end of it, squads from around come. He stands still for it and can be stopped: kill him, or hurt him enough.
    public class HornAbility : EnemyAbility
    {
        [SerializeField, Min(0.5f)] float blowSeconds = 2.8f;
        [SerializeField, Min(1f)] float every = 30f;
        [SerializeField, Min(5f)] float reach = 45f;
        // this share of his health in one go and he loses his breath
        [SerializeField, Range(0.05f, 1f)] float stopShare = 0.35f;

        GroundMark mark;
        float startedAt, next = float.PositiveInfinity, healthBefore;

        protected override bool Act(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            if (float.IsPositiveInfinity(next))
                next = now + 1.2f;

            if (!Busy)
            {
                if (now < next || !AbilityFx.OnScreen(transform.position))
                    return false;
                Busy = true;
                startedAt = now;
                healthBefore = Body.Current;
                mark ??= Keep(GroundMark.Disc(AbilityFx.Order));
                Flash?.Flash(AbilityFx.Order, blowSeconds);
                AbilityFx.Shout(Self, "HOOOORN!", AbilityFx.Order);
                Audio.Sfx.Play("season_horn", transform.position, 0.8f, 1.25f);
            }

            if (healthBefore - Body.Current >= Body.Max * stopShare)
            {
                Break();
                AbilityFx.Shout(Self, "Kch... my horn!", AbilityFx.Order);
                return true;
            }

            Hold(target.transform.position, 0.4f, dt);
            float done = (now - startedAt) / blowSeconds;
            mark.ShowDisc(AbilityFx.GroundUnder(transform), 2.4f, done);
            if (done < 1f)
                return true;

            Busy = false;
            mark.Hide();
            next = now + every;
            RaidMap map = RaidMaps.ForScene(gameObject.scene.name);
            // one squad anywhere, more only where the difficulty sends more to an alarm
            int come = RaiderCalls.Call(transform.position, target.transform.position, reach, Mathf.Max(1, DifficultyRules.Of(map).AlarmSquads - 1), Self.Faction);
            if (come > 0)
                RaidEscalation.Announce("THE HORN WAS HEARD. THEY ARE COMING");
            return true;
        }

        protected override void Interrupt() => next = Time.time + 6f;
    }
}
