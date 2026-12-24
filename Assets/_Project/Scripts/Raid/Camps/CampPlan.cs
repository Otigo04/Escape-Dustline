using System.Collections.Generic;
using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    // Where the raiders may have a camp on each map, and the long rounds of their patrols. More places than a raid needs, so it
    // is another one every time. Found on the NavMesh of each scene: level, free ground of the size the camp needs
    // (CampKits.Ground), away from the starts, the exits, the boss, quest places, the map's own squads, roads, rails and
    // whatever runs or rolls. RaiderCampTests checks them against the layouts and, in the editor, against the NavMesh. The
    // rounds go in straight lines over open ground, so nobody has to look for a way.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CampPlan
    {
        // a camp is never this close to where the raid starts, and two camps are never closer than this to each other
        public const float FromStart = 34f, Apart = 30f;
        // for beginners: from the next squad (BeginnerValeria.Apart is from squad to squad)
        public const float FromOthers = 20f;
        // no patrol begins this close to the start, and no round leads by there
        public const float PatrolFromStart = 40f, RoundFromStart = 25f;
        // more guards than this make a fight nobody wins
        public const int MostGuards = 4;

        public readonly struct Site
        {
            public readonly string Id;
            public readonly Vector3 At;
            public readonly CampSize Size;
            // where it opens to
            public readonly float Yaw;

            public Site(string id, float x, float y, float z, CampSize size, float yaw)
            {
                Id = id;
                At = new Vector3(x, y, z);
                Size = size;
                Yaw = yaw;
            }
        }

        static readonly Site[] noSites = new Site[0];
        static readonly Vector3[][] noRounds = new Vector3[0][];

        static readonly Dictionary<string, Site[]> sites = new Dictionary<string, Site[]>
        {
            { "valeria", new[]
                {
                    new Site("south_field", -0.4f, 0f, -31.6f, CampSize.Small, 0f),
                    new Site("well", 23.6f, 0f, 16.4f, CampSize.Small, 180f),
                    new Site("north_field", -28.9f, 0f, 37f, CampSize.Small, 180f)
                } },
            { "suburbs", new[]
                {
                    new Site("field_edge", 22.7f, 0f, -60.5f, CampSize.Medium, 0f),
                    new Site("west_gardens", -37.1f, 0f, -73.4f, CampSize.Medium, 0f),
                    new Site("church_green", -6.4f, 0f, -5.1f, CampSize.Medium, 180f)
                } },
            { "fields", new[]
                {
                    new Site("threshing_floor", -20.4f, 0f, -59.9f, CampSize.Large, 0f),
                    new Site("north_meadow", -4.9f, 0f, 70.4f, CampSize.Medium, 180f),
                    new Site("west_barns", -31.1f, 0f, 53.9f, CampSize.Medium, 180f),
                    new Site("east_rise", 44.4f, 0f, 28.6f, CampSize.Medium, 270f),
                    new Site("far_west", -67.6f, 0f, 44.9f, CampSize.Small, 90f),
                    new Site("ditch", -61.6f, 0f, -44.9f, CampSize.Small, 90f),
                    new Site("meadow_middle", -9.1f, 0f, 41.4f, CampSize.Small, 180f)
                } },
            { "industrial", new[]
                {
                    new Site("coal_side", -15.9f, 0.1f, 76.4f, CampSize.Small, 180f),
                    new Site("south_gate", -16.1f, 0.1f, -84.1f, CampSize.Small, 0f),
                    new Site("yard_north", 17.1f, 0.1f, 82.9f, CampSize.Small, 180f),
                    new Site("ore_side", 84.4f, 0.1f, 38.4f, CampSize.Small, 270f)
                } },
            { "depot", new[]
                {
                    new Site("mail_yard", -28.9f, 0f, -61.9f, CampSize.Large, 0f),
                    new Site("west_sidings", -60.9f, 0f, -39.6f, CampSize.Medium, 90f),
                    new Site("north_east", 68.6f, 0f, 82.4f, CampSize.Medium, 180f),
                    new Site("north_west", -76.6f, 0f, 82.4f, CampSize.Small, 180f),
                    new Site("coal_road", -37.4f, 0f, 33.4f, CampSize.Small, 90f),
                    new Site("platform_north", 21.6f, 0f, 30.1f, CampSize.Small, 180f),
                    new Site("freight_south", -8.9f, 0f, -38.9f, CampSize.Small, 0f)
                } },
            { "quarry", new[]
                {
                    new Site("pit_west", -25.1f, 0f, 1.6f, CampSize.Large, 0f),
                    new Site("rim_north", -1.9f, 8f, 81.4f, CampSize.Medium, 180f),
                    new Site("rim_west", -39.9f, 8f, 82.1f, CampSize.Medium, 180f),
                    new Site("lake_side", 0.4f, 0f, -49.6f, CampSize.Medium, 0f),
                    new Site("rim_east", 77.1f, 8f, -10.1f, CampSize.Small, 270f),
                    new Site("rim_corner", 28.1f, 8f, 78.1f, CampSize.Small, 180f)
                } },
            { "harbor", new[]
                {
                    new Site("west_quay", -45.6f, 0f, 21.1f, CampSize.Large, 90f),
                    new Site("box_square", 14.1f, 0f, 20.6f, CampSize.Medium, 0f),
                    new Site("fish_yard", 9.9f, 0f, -37.9f, CampSize.Medium, 180f),
                    new Site("street_end", -31.4f, 0f, -40.1f, CampSize.Medium, 180f),
                    new Site("box_north", 49.9f, 0f, 43.1f, CampSize.Medium, 0f),
                    new Site("north_east", 85.1f, 0f, 43.6f, CampSize.Medium, 270f),
                    new Site("tank_north", 40.1f, 0f, 89.4f, CampSize.Small, 180f),
                    new Site("jungle_edge", 65.4f, 0f, -14.6f, CampSize.Small, 90f)
                } },
            { "oldtown", new[]
                {
                    new Site("tram_loop", 14.1f, 0f, -46.1f, CampSize.Large, 0f),
                    new Site("gate_square", -51.4f, 0f, -48.6f, CampSize.Large, 0f),
                    new Site("tram_nine", -22.1f, 0f, -48.6f, CampSize.Large, 0f),
                    new Site("theatre_side", 73.4f, 0f, -41.1f, CampSize.Medium, 270f),
                    new Site("ticket_office", 40.6f, 0f, -41.1f, CampSize.Small, 0f),
                    new Site("south_wall", -14.1f, 0f, -67.1f, CampSize.Small, 0f)
                } },
            { "forest", new[]
                {
                    new Site("market_wood", 19.6f, 0f, -49.6f, CampSize.Small, 0f),
                    new Site("den_side", -69.1f, 0.1f, 30.1f, CampSize.Small, 90f),
                    new Site("middle", 33.1f, 0f, 0.4f, CampSize.Small, 0f),
                    new Site("lift", 64.6f, 0f, 6.1f, CampSize.Small, 270f),
                    new Site("ice_edge", -22.4f, 0f, 5.9f, CampSize.Small, 180f),
                    new Site("shore", -61.4f, 0f, 2.1f, CampSize.Small, 90f)
                } },
            { "checkpoint", new[]
                {
                    new Site("hall_field", -68.6f, 0.1f, 31.6f, CampSize.Large, 90f),
                    new Site("village", 123.4f, 0.1f, -52.4f, CampSize.Medium, 270f),
                    new Site("hall_north", -69.1f, 0.1f, 59.6f, CampSize.Medium, 180f),
                    new Site("queue_side", -65.9f, 0.1f, -30.1f, CampSize.Medium, 90f),
                    new Site("bridge_bank", 71.9f, 0.1f, 20.4f, CampSize.Medium, 270f),
                    new Site("impound_field", -72.6f, 0.1f, -55.4f, CampSize.Medium, 0f),
                    new Site("cells", -36.4f, 0.1f, 58.9f, CampSize.Medium, 180f),
                    new Site("eye_north", 28.6f, 0.1f, 57.9f, CampSize.Medium, 180f)
                } },
        };

        static readonly Dictionary<string, Vector3[][]> rounds = new Dictionary<string, Vector3[][]>
        {
            { "suburbs", new[]
                {
                    Round(0.1f, 22.6f, -54.1f, -19.9f, -56.1f, -5.1f, -66.6f, 40.1f, -61.1f),
                    Round(0.1f, -15.9f, -56.6f, -41.6f, -56.4f, -42.9f, -26.6f, -39.6f, -71.6f),
                    Round(0f, 7.6f, -13.1f, 35.4f, -12.4f, -12.1f, -15.4f, -2.4f, -1.9f)
                } },
            { "fields", new[]
                {
                    Round(0f, -8.6f, -20.9f, 37.1f, -9.6f, 31.9f, 37.4f, -13.4f, 25.6f),
                    Round(0f, 16.9f, -24.4f, 53.6f, -55.1f, 42.4f, -10.6f, 4.1f, 16.1f),
                    Round(0f, -29.9f, 17.6f, 1.1f, -3.9f, -4.4f, 28.1f, -37.4f, 54.6f),
                    Round(0f, -29.4f, -37.1f, -13.6f, -22.4f, 33.9f, -24.6f, -4.6f, -3.9f),
                    Round(0f, 31.4f, 33.6f, 63.4f, 26.9f, 65.4f, 5.6f, 30.6f, 3.9f),
                    Round(0f, 59.6f, -64.9f, 25.1f, -46.6f, 55.6f, -18.4f, 44.6f, -45.6f)
                } },
            { "industrial", new[]
                {
                    Round(0.1f, 8.6f, -59.9f, 7.6f, -82.6f, 50.6f, -80.9f, 51.9f, -53.6f),
                    Round(0.1f, 8.4f, -24.9f, 45.6f, -24.4f, 46.1f, -0.4f, 8.6f, -0.4f),
                    Round(0.1f, -8.1f, -21.6f, -6.9f, -56.1f, 18.4f, -60.6f, 12.1f, -18.1f),
                    Round(0.1f, -97.9f, -59.6f, -53.6f, -60.9f, -25.4f, -53.1f, -72.9f, -57.4f),
                    Round(0.1f, 57.1f, 31.6f, 56.1f, 53.9f, 77.4f, 66.4f, 71.9f, 28.6f),
                    Round(0.1f, -40.9f, -58.9f, 1.6f, -56.4f, -12.9f, -52.6f, -58.9f, -55.6f)
                } },
            { "depot", new[]
                {
                    Round(0f, 30.9f, -16.9f, 41.1f, -0.6f, -5.9f, -0.4f, -9.9f, -16.6f),
                    Round(0f, -49.6f, 48.4f, -71.6f, 60.1f, -83.9f, 36.9f, -51.1f, 25.6f),
                    Round(0f, -26.1f, -83.4f, -27.4f, -52.1f, -44.6f, -53.1f, -48.4f, -80.1f),
                    Round(0f, 50.9f, -24.9f, 71.4f, -29.4f, 35.1f, -28.1f, 3.4f, -24.9f)
                } },
            { "quarry", new[]
                {
                    Round(0f, -52.6f, -4.6f, -31.1f, -6.6f, -14.9f, -48.9f, -5.9f, -7.1f),
                    Round(0f, 11.6f, -51.6f, -2.1f, -46.4f, -17.6f, -50.6f, -5.1f, -6.9f),
                    Round(8f, -2.1f, 61.4f, 15.9f, 65.6f, 23.6f, 78.4f, 35.1f, 62.9f)
                } },
            { "harbor", new[]
                {
                    Round(0f, -26.1f, 60.9f, 6.1f, 60.6f, 5.1f, 20.4f, -23.4f, 19.6f),
                    Round(0f, 39.6f, 41.4f, 41.1f, 59.4f, 24.9f, 70.6f, 23.4f, 23.6f),
                    Round(0f, -63.9f, 17.1f, -43.9f, 18.4f, -1.9f, 20.6f, -30.6f, 25.6f),
                    Round(0f, 13.9f, 17.6f, 28.6f, 26.9f, -10.6f, 20.1f, 35.9f, 14.6f),
                    Round(0f, -58.6f, -54.1f, -45.4f, -45.4f, -11.4f, -52.1f, -25.4f, -52.9f)
                } },
            { "oldtown", new[]
                {
                    Round(0f, -8.9f, -49.4f, -39.6f, -44.6f, 6.6f, -32.6f, 33.9f, -34.1f),
                    Round(0f, -40.4f, -43.9f, 5.9f, -45.4f, -28.6f, -32.9f, -65.9f, -58.6f),
                    Round(0f, 16.9f, 0.6f, -11.1f, -7.6f, 32.6f, -2.9f, 63.6f, 0.4f),
                    Round(0f, 59.4f, -31.1f, 14.9f, -30.9f, 33.9f, -38.6f, 76.4f, -38.4f),
                    Round(0f, -33.6f, 24.6f, -54.4f, 22.1f, -13.6f, 20.1f, 11.6f, 22.9f),
                    Round(0f, -20.6f, -23.9f, 17.1f, 2.1f, 0.9f, -5.1f, -18.9f, -7.4f)
                } },
            { "forest", new[]
                {
                    Round(0f, 57.1f, -76.1f, 51.6f, -33.9f, 12.4f, -39.6f, 51.6f, -33.9f),
                    Round(0f, 31.6f, 14.4f, 55.6f, -9.6f, 54.4f, 27.1f, 55.6f, -9.6f),
                    Round(0f, -18.4f, -24.1f, -33.1f, -9.9f, 1.1f, -43.1f, -33.1f, -9.9f),
                    Round(0f, -32.6f, -18.4f, -14.6f, -5.9f, -8.6f, 36.6f, -14.6f, -5.9f),
                    Round(0f, -72.4f, 45.6f, -77.6f, 28.1f, -61.1f, 69.6f, -77.6f, 28.1f),
                    Round(0f, -49.9f, -72.9f, -8.6f, -70.4f, -24.9f, -74.6f, -8.6f, -70.4f)
                } },
            { "checkpoint", new[]
                {
                    Round(0.1f, -6.9f, -7.1f, 35.1f, 7.6f, 73.1f, -0.6f, 27.9f, -4.9f),
                    Round(0.1f, 110.1f, 18.1f, 74.1f, 22.9f, 71.6f, 2.9f, 92.9f, -2.4f),
                    Round(0.1f, -52.6f, -63.6f, -68.6f, -54.4f, -79.9f, -36.9f, -35.9f, -49.9f),
                    Round(0.1f, 7.6f, -39.9f, -6.6f, -40.1f, 14.1f, -54.6f, 45.9f, -44.4f),
                    Round(0.1f, 43.1f, 58.6f, 11.4f, 63.9f, 42.4f, 42.4f, 45.4f, 26.1f),
                    Round(0.1f, -6.4f, 45.4f, 15.6f, 56.9f, 10.9f, 76.1f, -5.6f, 76.1f)
                } },
        };

        // ground height, then x and z of every corner
        static Vector3[] Round(float y, params float[] xz)
        {
            var round = new Vector3[xz.Length / 2];
            for (int i = 0; i < round.Length; i++)
                round[i] = new Vector3(xz[i * 2], y, xz[i * 2 + 1]);
            return round;
        }

        public static IReadOnlyList<Site> Sites(string mapId) => mapId != null && sites.TryGetValue(mapId, out Site[] list) ? list : noSites;

        public static IReadOnlyList<Vector3[]> Rounds(string mapId) => mapId != null && rounds.TryGetValue(mapId, out Vector3[][] list) ? list : noRounds;

        // The sites that fit this raid in a random order: whoever wants fewer camps takes the first ones.
        public static List<Site> Choose(IReadOnlyList<Site> from, Vector3 start, IReadOnlyList<Vector3> others, System.Random random)
        {
            var chosen = new List<Site>();
            foreach (Site site in Shuffled(from, random))
                if (ArrivalPlan.Flat(site.At, start) >= FromStart && ArrivalPlan.ClearOf(site.At, others, FromOthers) && !chosen.Exists(c => ArrivalPlan.Flat(c.At, site.At) < Apart))
                    chosen.Add(site);
            return chosen;
        }

        public static List<Vector3[]> ChooseRounds(IReadOnlyList<Vector3[]> from, Vector3 start, System.Random random)
        {
            List<Vector3[]> chosen = Shuffled(from, random);
            chosen.RemoveAll(round => System.Array.Exists(round, p => ArrivalPlan.Flat(p, start) < RoundFromStart) || ArrivalPlan.Flat(round[StartOf(round, start)], start) < PatrolFromStart);
            return chosen;
        }

        // The corner of the round furthest from the start.
        public static int StartOf(Vector3[] round, Vector3 start)
        {
            int best = 0;
            for (int i = 1; i < round.Length; i++)
                if (ArrivalPlan.Flat(round[i], start) > ArrivalPlan.Flat(round[best], start))
                    best = i;
            return best;
        }

        public static List<T> Shuffled<T>(IReadOnlyList<T> from, System.Random random)
        {
            var list = new List<T>(from);
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
            return list;
        }

        // ----- who -----

        // Who guards a camp, the chief first. Small two, Medium three, Large four, more where the difficulty says so, but never
        // over MostGuards. A chief leads the bigger ones where camps have an alarm for more than one squad or guards on top.
        public static List<string> Guards(CampSize size, DifficultyRules.Row rules, System.Random random)
        {
            var guards = new List<string>();
            int count = Mathf.Min(MostGuards, 2 + (int)size + rules.CampGuards);
            if (size != CampSize.Small && rules.CampGuards > 0)
                guards.Add(EnemyRoster.CampChief);
            Fill(guards, count, rules, random);
            return guards;
        }

        public static List<string> Patrol(DifficultyRules.Row rules, System.Random random)
        {
            var men = new List<string>();
            Fill(men, rules.PatrolSize, rules, random);
            return men;
        }

        // So many raiders, whoever they are.
        public static List<string> Men(int count, DifficultyRules.Row rules, System.Random random)
        {
            var men = new List<string>();
            Fill(men, count, rules, random);
            return men;
        }

        // Specialists by their share, none twice in a group, at least one plain man.
        static void Fill(List<string> group, int count, DifficultyRules.Row rules, System.Random random)
        {
            bool plain = false;
            while (group.Count < count)
            {
                bool last = group.Count == count - 1;
                string special = (plain || !last) && random.NextDouble() < rules.Specialists ? EnemyRoster.PickSpecialist(rules.Danger, group, random) : null;
                plain |= special == null;
                group.Add(special ?? Regular(rules, random));
            }
        }

        // Somebody of the common roster, but no scavenger: they are the other side.
        public static string Regular(DifficultyRules.Row rules, System.Random random)
        {
            for (int i = 0; i < 6; i++)
            {
                string kind = EnemyRoster.Pick(rules.Danger, random).prefab;
                if (kind != EnemyRoster.Scavenger)
                    return kind;
            }
            return EnemyRoster.Raider;
        }
    }
}
