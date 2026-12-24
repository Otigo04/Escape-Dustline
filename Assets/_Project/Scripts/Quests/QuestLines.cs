using System;
using System.Collections.Generic;
using Dustline.Raid;
using Dustline.Trading;

namespace Dustline.Quests
{
    // What a quest is about, for the filter of the journal. A quest with several tasks is of every kind it asks for.
    [Flags]
    public enum QuestSort
    {
        None = 0,
        // goods to hand in, parcels to deliver, things to find and bring back
        Bring = 1,
        // enemies and bosses
        Fight = 2,
        // places, containers, exits, decisions
        Explore = 4
    }

    // The order of all quests. It follows the maps as they open: first everything the maps of the first levels have, then what
    // the next map brings, and so on; within one step map by map. A quest never stands before one it waits for (after).
    // QuestBook starts the lines of the givers (Storyline) in it. Pure logic over the quest files, so nobody has to keep
    // hundreds of "after" fields.
    public static class QuestLines
    {
        // levels per step once every map is open
        const int LateStep = 4;

        // Every quest that can be offered, in its order. Secret quests are found, they stand in no line.
        public static List<QuestDef> Build(QuestPack pack)
        {
            var defs = new Dictionary<string, QuestDef>();
            foreach (QuestDef q in pack.quests)
                if (!string.IsNullOrEmpty(q.id) && !defs.ContainsKey(q.id))
                    defs.Add(q.id, q);

            var levels = new Dictionary<string, int>();
            var keys = new Dictionary<string, (int step, int map, int level, int chapter, int file)>();
            var sorted = new List<QuestDef>();
            for (int i = 0; i < pack.quests.Count; i++)
            {
                QuestDef q = pack.quests[i];
                if (q.secret || string.IsNullOrEmpty(q.id) || keys.ContainsKey(q.id))
                    continue;
                int level = OfferLevel(q, defs, levels);
                keys.Add(q.id, (Step(level), MapStep(q, level), level, q.IsStory ? q.act : q.chapter, i));
                sorted.Add(q);
            }
            sorted.Sort((a, b) => keys[a.id].CompareTo(keys[b.id]));

            var order = new List<QuestDef>();
            var placed = new HashSet<string>();
            foreach (QuestDef q in sorted)
                Place(q, defs, order, placed);
            return order;
        }

        // The storylines in the order of their first quest; what stands in none is a line of one quest.
        public static List<Storyline> Lines(QuestPack pack, List<QuestDef> order)
        {
            var of = new Dictionary<string, Storyline>();
            foreach (Storyline line in pack.lines)
                foreach (string id in line.quests)
                    of[id] = line;
            var lines = new List<Storyline>();
            foreach (QuestDef q in order)
            {
                if (!of.TryGetValue(q.id, out Storyline line))
                    line = new Storyline { id = q.id, giver = q.giver, name = q.name, quests = { q.id } };
                if (!lines.Contains(line))
                    lines.Add(line);
            }
            return lines;
        }

        // the quests it waits for go first
        static void Place(QuestDef q, Dictionary<string, QuestDef> defs, List<QuestDef> order, HashSet<string> placed)
        {
            if (!placed.Add(q.id))
                return;
            foreach (string after in q.after)
                if (defs.TryGetValue(after, out QuestDef before) && !before.secret)
                    Place(before, defs, order, placed);
            order.Add(q);
        }

        // The lowest player level a quest can be offered at: its own, the one its trader's rank asks for, its maps and the
        // quests before it.
        static int OfferLevel(QuestDef q, Dictionary<string, QuestDef> defs, Dictionary<string, int> known)
        {
            if (known.TryGetValue(q.id, out int level))
                return level;
            level = Math.Max(MapLevel(q), q.level);
            // a circle in "after" is an error of the file (QuestPack.Validate), it must not hang here
            known[q.id] = level;
            if (!q.IsStory)
                level = Math.Max(level, TraderLevelGates.For(q.giver, q.Rank));
            foreach (string after in q.after)
                if (defs.TryGetValue(after, out QuestDef before))
                    level = Math.Max(level, OfferLevel(before, defs, known));
            return known[q.id] = level;
        }

        // The level all maps this quest sends the player to are open from. Of a task that names several maps one is enough.
        public static int MapLevel(QuestDef q)
        {
            int level = 1;
            foreach (string map in q.maps)
                level = Math.Max(level, UnlockLevel(map));
            foreach (QuestObjective o in q.objectives)
            {
                if (o.maps.Count == 0)
                    continue;
                int first = int.MaxValue;
                foreach (string map in o.maps)
                    first = Math.Min(first, UnlockLevel(map));
                level = Math.Max(level, first);
            }
            return level;
        }

        static int UnlockLevel(string map)
        {
            foreach (RaidMap m in RaidMaps.All)
                if (m.Id == map)
                    return m.UnlockLevel;
            return 1;
        }

        // How many playable maps are open at a level; after the last one a step is a few levels long.
        static int Step(int level)
        {
            int open = 0, last = 1;
            foreach (RaidMap m in RaidMaps.All)
            {
                if (!m.Available)
                    continue;
                last = Math.Max(last, m.UnlockLevel);
                if (m.UnlockLevel <= level)
                    open++;
            }
            return level <= last ? open : open + (level - last) / LateStep;
        }

        // The place of its map in the order they open; work for any map counts as work for the newest one.
        static int MapStep(QuestDef q, int level)
        {
            int own = MapIndex(MapOf(q));
            if (own < RaidMaps.All.Length)
                return own;
            int newest = 0;
            for (int i = 0; i < RaidMaps.All.Length; i++)
                if (RaidMaps.All[i].Available && RaidMaps.All[i].UnlockLevel <= level)
                    newest = i;
            return newest;
        }

        // ----- groups for the journal -----

        // The map a quest belongs to: the first it names, else the only one its tasks name. Empty for work in the camp or
        // on any map.
        public static string MapOf(QuestDef q)
        {
            if (q.maps.Count > 0)
                return q.maps[0];
            string only = "";
            foreach (QuestObjective o in q.objectives)
                foreach (string map in o.maps)
                {
                    if (only.Length > 0 && only != map)
                        return "";
                    only = map;
                }
            return only;
        }

        // The place of a map in the order they open; everything without a map comes last.
        public static int MapIndex(string map)
        {
            int i = Array.FindIndex(RaidMaps.All, m => m.Id == map);
            return i >= 0 ? i : RaidMaps.All.Length;
        }

        public static string MapTitle(string map)
        {
            int i = MapIndex(map);
            return i < RaidMaps.All.Length ? RaidMaps.All[i].Name : "Any map & camp";
        }

        // for buttons and the small line of a card
        public static string MapShort(string map)
        {
            int i = MapIndex(map);
            return i < RaidMaps.All.Length ? RaidMaps.All[i].Short : "Any map";
        }

        public static QuestSort SortOf(QuestDef q)
        {
            QuestSort sort = QuestSort.None;
            foreach (QuestObjective o in q.objectives)
                sort |= SortOf(o);
            foreach (QuestChoice c in q.choices)
                foreach (QuestObjective o in c.objectives)
                    sort |= SortOf(o);
            return sort == QuestSort.None ? QuestSort.Explore : sort;
        }

        static QuestSort SortOf(QuestObjective o)
        {
            switch (o.kind)
            {
                case QuestKinds.HandIn:
                case QuestKinds.Deliver:
                case QuestKinds.Fetch: return QuestSort.Bring;
                case QuestKinds.Kill:
                case QuestKinds.Boss: return QuestSort.Fight;
                case QuestKinds.Streak:
                case QuestKinds.Raids: return o.min_kills > 0 ? QuestSort.Fight : QuestSort.Explore;
                default: return QuestSort.Explore;
            }
        }

        public static string SortTitle(QuestSort sort)
        {
            switch (sort)
            {
                case QuestSort.Bring: return "Bring items";
                case QuestSort.Fight: return "Fight";
                case QuestSort.Explore: return "Explore";
                default: return "All kinds";
            }
        }
    }
}
