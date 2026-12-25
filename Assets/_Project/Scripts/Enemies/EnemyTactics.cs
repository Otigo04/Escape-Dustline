using System.Collections.Generic;
using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // Scavengers against raiders: which side a squad is on. Plain C#, used by SquadBrain and RangedEnemy.
    public static class EnemyFactions
    {
        public static Faction FromRank(EnemyRank rank) => rank == EnemyRank.Scavenger ? Faction.Scavenger : Faction.Raider;

        // A squad is what most of its members are; a draw goes to the raiders (a raider leads a mixed squad).
        public static Faction OfSquad(IReadOnlyList<EnemyRank> ranks)
        {
            int scavengers = 0, raiders = 0;
            for (int i = 0; i < ranks.Count; i++)
            {
                if (ranks[i] == EnemyRank.Scavenger)
                    scavengers++;
                else
                    raiders++;
            }

            if (scavengers + raiders == 0)
                return Faction.None;
            return scavengers > raiders ? Faction.Scavenger : Faction.Raider;
        }

        // Infighting is on in the raid maps (RaidMaps), not in the tutorial and not in the cheat arena.
        public static bool ActiveIn(string sceneName) =>
            Dustline.Raid.RaidMaps.ForScene(sceneName) != null && !Dustline.Cheats.ArenaSession.Active;
    }

    // How a squad goes round the player: part of it stays and shoots (suppress), part of it walks to the player's side
    // over the NavMesh (flank), so the player is shot at from two directions. Plain C#, used by SquadBrain.
    public static class FlankPlanner
    {
        public const float FlankDistance = 6.5f;
        // how long a flanker walks before it gives up and fights where it is
        public const float FlankSeconds = 6.5f;
        public const float SuppressSeconds = 7.5f;
        // a new plan only after the last one has played out
        public const float PlanEvery = 8.5f;

        // Of this many members fighting the player, how many go round: none alone, one of two or three, two of four or five, then every third.
        public static int FlankerCount(int engaged) => engaged < 2 ? 0 : engaged < 4 ? 1 : Mathf.Max(2, engaged / 3);

        // Bosses, tanks, marksmen and bombers keep their own way of fighting; gunners and stormers go round.
        public static bool CanFlank(EnemyRole role, EnemyRank rank) => rank != EnemyRank.Boss && (role == EnemyRole.Gunner || role == EnemyRole.Stormer);

        // Who goes round first: stormers, then gunners that like to circle anyway (EnemyDefinition.FlankChance).
        public static float Suitability(EnemyRole role, float flankChance) => role == EnemyRole.Stormer ? 2f : 1f + flankChance;

        // The side (+1 or -1) of the line squad -> player that the flanker already stands on: the shorter way round.
        public static int PickSide(Vector3 player, Vector3 squadCentre, Vector3 flanker)
        {
            Vector3 toSquad = Flat(squadCentre - player);
            Vector3 right = Vector3.Cross(Vector3.up, toSquad);
            float side = Vector3.Dot(Flat(flanker - player), right);
            return side < 0f ? -1 : 1;
        }

        // A point at the player's side, at right angles to the line from the squad, a little towards the squad.
        public static Vector3 FlankPoint(Vector3 player, Vector3 squadCentre, int side, float distance = FlankDistance)
        {
            Vector3 toSquad = Flat(squadCentre - player);
            toSquad = toSquad.sqrMagnitude > 0.0001f ? toSquad.normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, toSquad) * (side < 0 ? -1f : 1f);
            Vector3 point = player + (right * 0.85f + toSquad * 0.35f).normalized * distance;
            point.y = player.y;
            return point;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }

    // Enemies reload too: after a few volleys they stop shooting for the weapon's reload time and shout it, a window for
    // the player to push or to run.
    public static class EnemyReload
    {
        // Volleys (a burst counts once) between two reloads, 2 to 6.
        public static int Volleys(int magazine, int burst) => Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(1, magazine) / (float)Mathf.Max(1, burst)), 2, 6);
    }

    // Who throws grenades: every type that has one (raider at cover, the bosses), plus veteran and champion gunners and
    // stormers of the raiders, who carry the raiders' grenade. Scavengers never do.
    public static class EnemyGrenades
    {
        // a veteran's grenade comes less often than a raider's own
        public const float VeteranCooldownScale = 1.4f;

        public static bool Carries(bool hasOwn, EnemyRank rank, EnemyRole role, EnemyTier tier) =>
            hasOwn || (rank == EnemyRank.Raider && tier != EnemyTier.Standard && (role == EnemyRole.Gunner || role == EnemyRole.Stormer));

        // The same men throw a flashbang now and then, on hard maps and above: rarely, one in the whole raid at a time, and
        // with the arc and the shout of every other grenade. Smoke they do not use.
        public const float FlashChance = 0.35f;
        public const float FlashPause = 25f;

        public static bool CarriesFlash(Raid.RaidDifficulty? difficulty, EnemyRank rank, EnemyRole role, EnemyTier tier) =>
            difficulty >= Raid.RaidDifficulty.Hard && Carries(false, rank, role, tier);

        // From the item, so no enemy asset has to point at it. Null until "Dustline > Build Gadgets" has run.
        public static GrenadeDefinition Flashbang()
        {
            Loot.ItemCatalog catalog = Resources.Load<Loot.ItemCatalog>("ItemCatalog");
            return catalog != null && catalog.TryGet("flashbang", out Loot.ItemDefinition item) && item != null ? item.Grenade : null;
        }
    }

    // The fight between factions the raid sets up now and then: a squad that is doing nothing walks over to a hostile
    // squad nearby, not too close to the player (so he finds a fight going on, it does not start on his head).
    public static class FeudPlanner
    {
        public const float MinApart = 16f;
        public const float MaxApart = 80f;
        public const float PlayerClear = 22f;

        public struct Squad
        {
            public Faction Faction;
            public Vector3 Position;
            public int Alive;
            // nobody in it is fighting, alarmed or searching
            public bool Idle;
        }

        // The distance to the closest of the players.
        static float Away(Vector3 at, IReadOnlyList<Vector3> players)
        {
            float away = float.MaxValue;
            for (int i = 0; i < players.Count; i++)
                away = Mathf.Min(away, Flat(at - players[i]).magnitude);
            return away;
        }

        public static bool Pick(IReadOnlyList<Squad> squads, Vector3 player, out int attacker, out int defender) =>
            Pick(squads, new[] { player }, out attacker, out defender);

        // The pair to send: attacker goes to defender. The pair closest to a player that keeps PlayerClear away from all.
        public static bool Pick(IReadOnlyList<Squad> squads, IReadOnlyList<Vector3> players, out int attacker, out int defender)
        {
            attacker = defender = -1;
            float best = float.MaxValue;
            for (int a = 0; a < squads.Count; a++)
            {
                Squad sa = squads[a];
                if (!sa.Idle || sa.Alive == 0 || sa.Faction == Faction.None)
                    continue;
                // a squad right next to the player stays where it is (he is about to meet it himself)
                if (Away(sa.Position, players) < PlayerClear * 0.6f)
                    continue;
                for (int b = 0; b < squads.Count; b++)
                {
                    Squad sb = squads[b];
                    if (a == b || !sb.Idle || sb.Alive == 0 || !Factions.Hostile(sa.Faction, sb.Faction))
                        continue;
                    // the bigger squad attacks (a raid party, not a suicide run)
                    if (sa.Alive < sb.Alive)
                        continue;

                    float apart = Flat(sa.Position - sb.Position).magnitude;
                    if (apart < MinApart || apart > MaxApart)
                        continue;
                    // where they will meet: at the defender, and the way there should not lead past the player either
                    float fromPlayer = Away(sb.Position, players);
                    float midFromPlayer = Away((sa.Position + sb.Position) * 0.5f, players);
                    if (fromPlayer < PlayerClear || midFromPlayer < PlayerClear * 0.6f)
                        continue;

                    if (fromPlayer < best)
                    {
                        best = fromPlayer;
                        attacker = a;
                        defender = b;
                    }
                }
            }

            return attacker >= 0;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
