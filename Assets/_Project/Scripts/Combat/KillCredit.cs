using UnityEngine;

namespace Dustline.Combat
{
    // Something that hurts on behalf of whoever set it off: a barrel the player shot, a bomber the player killed. Its blast
    // is the player's kill only if the player started the chain.
    public interface IKillCreditRelay
    {
        bool CreditsPlayer { get; }
        // Which player, null if it does not know: then the player of this device gets it.
        Health Creditor => null;
    }

    // Who brought an enemy down: only the player's own bullets, grenades and the blasts the player set off give kills, XP,
    // kill streaks and quest progress. A raider shot by a scavenger, or a bomber that blows itself up, does not.
    public static class KillCredit
    {
        public enum SourceKind
        {
            // no source object (old code, tests, a source that was destroyed): decided by the team alone
            None,
            Player,
            // a barrel or vest: credit as it says
            Relay,
            // an enemy, or anything else that is not the player
            Other
        }

        // The pure rule behind IsPlayerKill.
        public static bool Decide(SourceKind kind, Team sourceTeam, bool relayCreditsPlayer)
        {
            switch (kind)
            {
                case SourceKind.Player: return true;
                case SourceKind.Relay: return relayCreditsPlayer;
                case SourceKind.Other: return false;
                default: return sourceTeam == Team.Player;
            }
        }

        // True if this hit (the killing blow, Health.LastDamage) counts as the player's.
        public static bool IsPlayerKill(in DamageInfo info)
        {
            GameObject source = info.Source;
            if (source == null)
                return Decide(SourceKind.None, info.SourceTeam, false);
            if (source.TryGetComponent(out IKillCreditRelay relay))
                return Decide(SourceKind.Relay, info.SourceTeam, relay.CreditsPlayer);
            if (source.TryGetComponent(out Health health) && health.Team == Team.Player)
                return Decide(SourceKind.Player, info.SourceTeam, false);
            return Decide(SourceKind.Other, info.SourceTeam, false);
        }

        // Whose hit it was, null if it was no player's or if nobody knows which.
        public static Health Killer(in DamageInfo info)
        {
            if (info.Source == null || !IsPlayerKill(info))
                return null;
            return info.Source.TryGetComponent(out IKillCreditRelay relay) ? relay.Creditor : info.Source.GetComponent<Health>();
        }

        public static bool IsPlayerKill(Health victim) => victim != null && IsPlayerKill(victim.LastDamage);
    }
}
