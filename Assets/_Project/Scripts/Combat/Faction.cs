namespace Dustline.Combat
{
    // Which side an enemy is on inside Team.Enemy. Scavengers and raiders hate each other: they shoot each other when they
    // meet, so the player can come across a fight and join in. None (the player, props, enemies outside the raid maps)
    // is hostile to nobody by faction, only by team.
    public enum Faction
    {
        None,
        Scavenger,
        Raider
    }

    public static class Factions
    {
        // A bullet of one faction hits a member of the other at half damage, so a fight between squads lasts long enough
        // for the player to find it (and the survivors are worn down, not dead).
        public const float InfightDamage = 0.5f;

        public static bool Hostile(Faction a, Faction b) => a != Faction.None && b != Faction.None && a != b;

        // May damage from this side hurt that one? Other team always, the same team only between hostile factions.
        public static bool CanHurt(Team sourceTeam, Faction sourceFaction, Team targetTeam, Faction targetFaction) =>
            sourceTeam != targetTeam || Hostile(sourceFaction, targetFaction);

        // Damage factor for a hit that landed: infighting (same team, hostile factions) is weaker.
        public static float DamageFactor(Team sourceTeam, Team targetTeam) => sourceTeam == targetTeam ? InfightDamage : 1f;
    }
}
