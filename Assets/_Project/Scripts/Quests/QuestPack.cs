using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Quests
{
    // What the validator may ask the game. A null function skips that check (tools, tests without catalogs).
    public class QuestChecks
    {
        // the item is in the game's catalog
        public Func<string, bool> ItemExists;
        // the item is in the economy catalog but not built yet (rewards wait for it, see QuestBook.Owed)
        public Func<string, bool> ItemPlanned;
        // the item has the category Quest
        public Func<string, bool> IsQuestItem;
        // the map id is known (RaidMaps), playable or not
        public Func<string, bool> MapExists;
    }

    // A file of quests in Resources/Quests. All files are merged into one book: places and quests of later files are added,
    // ids that come twice keep the first. JsonUtility-friendly: lists of plain classes only.
    [Serializable]
    public class QuestPack
    {
        // masterplan 14.1: crystals from all fixed quests together
        public const int CrystalCap = 110;
        public const int MaxTracked = 2;

        public int schema = 1;
        public string id = "";
        public List<QuestPlace> places = new List<QuestPlace>();
        public List<QuestDef> quests = new List<QuestDef>();
        public List<Storyline> lines = new List<Storyline>();

        public QuestDef Find(string questId)
        {
            foreach (QuestDef q in quests)
                if (q.id == questId)
                    return q;
            return null;
        }

        public QuestPlace Place(string placeId)
        {
            foreach (QuestPlace p in places)
                if (p.id == placeId)
                    return p;
            return null;
        }

        // Reads one file. Null (and the reason in errors) if it is not valid JSON. The checks run on the merged book.
        public static QuestPack Parse(string json, List<string> errors)
        {
            QuestPack pack;
            try
            {
                pack = JsonUtility.FromJson<QuestPack>(json);
            }
            catch (Exception ex)
            {
                errors?.Add("not valid JSON: " + ex.Message);
                return null;
            }

            if (pack == null)
            {
                errors?.Add("empty file");
                return null;
            }

            pack.Heal();
            return pack;
        }

        // Parses and checks one file on its own (a test or a tool with a single file).
        public static QuestPack Load(string json, QuestChecks checks, List<string> errors)
        {
            var found = new List<string>();
            QuestPack pack = Parse(json, found);
            if (pack != null)
                found.AddRange(Validate(pack, checks));
            errors?.AddRange(found);
            return found.Count == 0 ? pack : null;
        }

        public void Heal()
        {
            if (id == null) id = "";
            if (places == null) places = new List<QuestPlace>();
            if (quests == null) quests = new List<QuestDef>();
            lines ??= new List<Storyline>();
            lines.RemoveAll(l => l == null);
            foreach (Storyline l in lines)
                l.quests ??= new List<string>();
            places.RemoveAll(p => p == null);
            quests.RemoveAll(q => q == null);
            foreach (QuestDef q in quests)
            {
                q.after ??= new List<string>();
                q.maps ??= new List<string>();
                q.turnin_if ??= new List<QuestLine>();
                q.objectives ??= new List<QuestObjective>();
                q.choices ??= new List<QuestChoice>();
                q.issue ??= new List<QuestItemCount>();
                q.reward = Heal(q.reward);
                q.objectives.RemoveAll(o => o == null);
                q.choices.RemoveAll(c => c == null);
                foreach (QuestObjective o in q.objectives)
                    Heal(o);
                foreach (QuestChoice c in q.choices)
                {
                    c.objectives ??= new List<QuestObjective>();
                    c.objectives.RemoveAll(o => o == null);
                    foreach (QuestObjective o in c.objectives)
                        Heal(o);
                    c.reward = Heal(c.reward);
                }
            }
        }

        static void Heal(QuestObjective o)
        {
            o.maps ??= new List<string>();
            o.places ??= new List<string>();
            o.cond ??= new List<string>();
            o.action ??= "";
            o.thing ??= "";
        }

        static QuestReward Heal(QuestReward r)
        {
            r ??= new QuestReward();
            r.items ??= new List<QuestItemCount>();
            r.flags ??= new List<string>();
            r.deals ??= new List<QuestDeal>();
            return r;
        }

        // All files as one book. Ids that come twice keep the first.
        public static QuestPack Merge(IList<QuestPack> packs)
        {
            var merged = new QuestPack { id = "merged" };
            var questIds = new HashSet<string>();
            var placeIds = new HashSet<string>();
            foreach (QuestPack p in packs)
            {
                if (p == null)
                    continue;
                foreach (QuestPlace place in p.places)
                    if (placeIds.Add(place.id))
                        merged.places.Add(place);
                foreach (QuestDef q in p.quests)
                    if (questIds.Add(q.id))
                        merged.quests.Add(q);
                merged.lines.AddRange(p.lines);
            }
            merged.Link();
            return merged;
        }

        // Every step of a line waits for the one before it.
        public void Link()
        {
            var defs = new Dictionary<string, QuestDef>();
            foreach (QuestDef q in quests)
                defs[q.id ?? ""] = q;
            foreach (Storyline l in lines)
                for (int i = 1; i < l.quests.Count; i++)
                    if (defs.TryGetValue(l.quests[i], out QuestDef q) && !q.after.Contains(l.quests[i - 1]))
                        q.after.Add(l.quests[i - 1]);
        }

        // ----- checks -----

        // Everything that would leave a quest unplayable or break the economy rules. Empty when the book is fine.
        public static List<string> Validate(QuestPack pack, QuestChecks checks = null)
        {
            checks ??= new QuestChecks();
            var errors = new List<string>();

            var placeIds = new HashSet<string>();
            foreach (QuestPlace p in pack.places)
            {
                if (string.IsNullOrEmpty(p.id) || !placeIds.Add(p.id))
                    errors.Add($"place '{p.id}': id missing or used twice");
                if (checks.MapExists != null && !checks.MapExists(p.map))
                    errors.Add($"place '{p.id}': unknown map '{p.map}'");
                if (p.r <= 0f && (p.w <= 0f || p.d <= 0f))
                    errors.Add($"place '{p.id}': needs a radius or a size");
            }

            var ids = new HashSet<string>();
            foreach (QuestDef q in pack.quests)
                if (string.IsNullOrEmpty(q.id) || !ids.Add(q.id))
                    errors.Add($"quest '{q.id}': id missing or used twice");

            var lineIds = new HashSet<string>();
            var inLine = new HashSet<string>();
            foreach (Storyline l in pack.lines)
            {
                if (string.IsNullOrEmpty(l.id) || !lineIds.Add(l.id))
                    errors.Add($"line '{l.id}': id missing or used twice");
                if (string.IsNullOrEmpty(l.name) || l.quests.Count == 0)
                    errors.Add($"line '{l.id}': no name or no quests");
                foreach (string id in l.quests)
                {
                    QuestDef q = pack.Find(id);
                    if (q == null || q.giver != l.giver || q.secret)
                        errors.Add($"line '{l.id}': '{id}' is unknown, secret or the quest of somebody else");
                    if (!inLine.Add(id))
                        errors.Add($"line '{l.id}': '{id}' stands in two lines");
                }
            }

            var flagsSet = new HashSet<string>();
            foreach (QuestDef q in pack.quests)
            {
                flagsSet.UnionWith(q.reward.flags);
                foreach (QuestChoice c in q.choices)
                    flagsSet.UnionWith(c.reward.flags);
            }

            int crystals = 0;
            foreach (QuestDef q in pack.quests)
            {
                string at = $"quest '{q.id}'";
                if (Array.IndexOf(QuestKinds.Givers, q.giver) < 0)
                    errors.Add($"{at}: unknown giver '{q.giver}'");
                if (string.IsNullOrEmpty(q.name))
                    errors.Add($"{at}: name missing");
                if (!q.IsStory && (q.Rank < 1 || q.Rank > 5))
                    errors.Add($"{at}: rank must be 1 to 5");
                if (q.IsStory && q.act <= 0)
                    errors.Add($"{at}: a story quest needs an act");
                if (q.secret && q.auto)
                    errors.Add($"{at}: a secret quest is never automatic");
                if (q.raid_minutes > 0 && !q.one_raid)
                    errors.Add($"{at}: a time limit needs one_raid");

                foreach (string after in q.after)
                    if (!ids.Contains(after) || after == q.id)
                        errors.Add($"{at}: unknown quest '{after}' in after");
                foreach (string map in q.maps)
                    if (checks.MapExists != null && !checks.MapExists(map))
                        errors.Add($"{at}: unknown map '{map}'");

                if (q.objectives.Count == 0 && q.choices.Count == 0 && q.reward.IsEmpty)
                    errors.Add($"{at}: asks for nothing and gives nothing");
                foreach (QuestObjective o in q.objectives)
                    CheckObjective(pack, q, o, at, checks, errors);

                var choiceIds = new HashSet<string>();
                int bestChoice = 0;
                foreach (QuestChoice c in q.choices)
                {
                    if (string.IsNullOrEmpty(c.id) || !choiceIds.Add(c.id))
                        errors.Add($"{at}: choice id missing or used twice");
                    if (string.IsNullOrEmpty(c.label))
                        errors.Add($"{at}: choice '{c.id}' needs a label");
                    foreach (QuestObjective o in c.objectives)
                        CheckObjective(pack, q, o, $"{at} choice '{c.id}'", checks, errors);
                    CheckReward(c.reward, $"{at} choice '{c.id}'", checks, errors);
                    bestChoice = Math.Max(bestChoice, c.reward.crystals);
                }
                if (q.choices.Count == 1)
                    errors.Add($"{at}: a choice needs at least two options");

                foreach (QuestItemCount give in q.issue)
                    if (checks.ItemExists != null && !checks.ItemExists(give.item))
                        errors.Add($"{at}: issued item '{give.item}' is not in the game");

                foreach (QuestLine line in q.turnin_if)
                    if (!flagsSet.Contains(line.flag))
                        errors.Add($"{at}: no quest sets flag '{line.flag}'");

                CheckReward(q.reward, at, checks, errors);
                crystals += q.reward.crystals + bestChoice;
            }

            if (crystals > CrystalCap)
                errors.Add($"crystals from quests: {crystals}, more than {CrystalCap}");

            if (HasCycle(pack, out string loop))
                errors.Add($"quest '{loop}' waits for itself (after)");
            return errors;
        }

        static void CheckObjective(QuestPack pack, QuestDef q, QuestObjective o, string at, QuestChecks checks, List<string> errors)
        {
            string where = $"{at} {o.kind}";
            if (Array.IndexOf(QuestKinds.All, o.kind) < 0)
            {
                errors.Add($"{at}: unknown objective '{o.kind}'");
                return;
            }
            if (o.count <= 0)
                errors.Add($"{where}: count must be at least 1");

            foreach (string map in o.maps)
                if (checks.MapExists != null && !checks.MapExists(map))
                    errors.Add($"{where}: unknown map '{map}'");
            foreach (string c in o.cond)
                if (Array.IndexOf(QuestKinds.Conditions, c) < 0 && QuestKinds.ConditionItem(c) == null && QuestKinds.BlastsOf(c) == 0 && QuestKinds.BellsOf(c) == 0 && QuestKinds.LandingOf(c) == null &&
                    !(c.StartsWith("dist:", StringComparison.Ordinal) && float.TryParse(c.Substring(5), System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out _)))
                    errors.Add($"{where}: unknown condition '{c}'");
            foreach (string c in o.cond)
            {
                string named = QuestKinds.ConditionItem(c);
                if (named != null && checks.ItemExists != null && !checks.ItemExists(named))
                    errors.Add($"{where}: unknown item in condition '{c}'");
                if (!QuestKinds.Heeds(o.kind, c))
                    errors.Add($"{where}: condition '{c}' is never looked at");
            }

            bool needsItem = o.kind == QuestKinds.Fetch || o.kind == QuestKinds.HandIn || o.kind == QuestKinds.Deliver || o.kind == QuestKinds.Place ||
                             o.kind == QuestKinds.Use;
            if (needsItem && string.IsNullOrEmpty(o.item))
                errors.Add($"{where}: item missing");
            else if (needsItem && checks.ItemExists != null && !checks.ItemExists(o.item))
                errors.Add($"{where}: item '{o.item}' is not in the game");
            if (o.kind == QuestKinds.Fetch && checks.IsQuestItem != null && checks.ItemExists != null && checks.ItemExists(o.item) && !checks.IsQuestItem(o.item))
                errors.Add($"{where}: '{o.item}' is no quest item");
            if (o.kind == QuestKinds.HandIn && checks.IsQuestItem != null && checks.ItemExists != null && checks.ItemExists(o.item) && checks.IsQuestItem(o.item))
                errors.Add($"{where}: quest items are delivered, not handed in");
            if (o.kind == QuestKinds.Fetch && o.places.Count == 0)
                errors.Add($"{where}: no place where '{o.item}' lies");
            if (o.kind == QuestKinds.Deliver && !string.IsNullOrEmpty(o.to) && Array.IndexOf(QuestKinds.Givers, o.to) < 0)
                errors.Add($"{where}: unknown trader '{o.to}'");
            if ((o.kind == QuestKinds.Visit || o.kind == QuestKinds.Place) && string.IsNullOrEmpty(o.place))
                errors.Add($"{where}: place missing");
            if (o.action != "" && (!QuestActions.Known(o.action) || o.kind != QuestKinds.Visit && o.kind != QuestKinds.Place))
                errors.Add($"{where}: action '{o.action}' is unknown or never looked at");
            if (o.thing != "" && (o.kind != QuestKinds.Visit || o.action == ""))
                errors.Add($"{where}: thing is only looked at for a VISIT with an action");
            if (o.hold > 0f && (o.ByHand || o.kind != QuestKinds.Visit))
                errors.Add($"{where}: hold is only looked at for a VISIT without an action");
            // nobody works for 15 seconds on something that moves, or while the clock strikes for 14
            if (o.ByHand)
                foreach (string c in o.cond)
                    if (c == QuestKinds.OnTrain || c == QuestKinds.OnSled || c == QuestKinds.OnRopeway || c == QuestKinds.OnBoat || c == QuestKinds.BellRings)
                        errors.Add($"{where}: an action does not go with '{c}'");
            if (o.kind == QuestKinds.State && Array.IndexOf(QuestKinds.States, o.item) < 0)
                errors.Add($"{where}: unknown state '{o.item}'");
            if (o.kind == QuestKinds.Boss && Array.IndexOf(QuestKinds.Bosses, o.target) < 0)
                errors.Add($"{where}: unknown boss '{o.target}'");
            if ((o.kind == QuestKinds.Kill || o.kind == QuestKinds.Streak || o.kind == QuestKinds.Raids) && Array.IndexOf(QuestKinds.Targets, o.target) < 0)
                errors.Add($"{where}: unknown target '{o.target}'");

            var spots = new List<string>(o.places);
            if (!string.IsNullOrEmpty(o.place))
                spots.Add(o.place);
            foreach (string id in spots)
            {
                QuestPlace place = pack.Place(id);
                if (place == null)
                    errors.Add($"{where}: unknown place '{id}'");
                else if (o.maps.Count > 0 && !o.maps.Contains(place.map))
                    errors.Add($"{where}: place '{id}' is not on its maps");
                else if (q.maps.Count > 0 && !q.maps.Contains(place.map))
                    errors.Add($"{where}: place '{id}' lies on '{place.map}', which the quest does not list");
            }
        }

        static void CheckReward(QuestReward r, string at, QuestChecks checks, List<string> errors)
        {
            if (r.coins < 0 || r.crystals < 0 || r.xp < 0)
                errors.Add($"{at}: rewards cannot be negative");
            if (!QuestKinds.KnownTier(r.xp_tier))
                errors.Add($"{at}: unknown XP tier '{r.xp_tier}'");
            foreach (QuestItemCount item in r.items)
                if (item.count <= 0 || (checks.ItemExists != null && !checks.ItemExists(item.item) && (checks.ItemPlanned == null || !checks.ItemPlanned(item.item))))
                    errors.Add($"{at}: reward item '{item.item}' is neither in the game nor in the economy catalog");
            foreach (QuestDeal deal in r.deals)
            {
                if (Array.IndexOf(QuestKinds.Givers, deal.trader) < 0 || deal.trader == QuestKinds.Mara)
                    errors.Add($"{at}: deal of unknown trader '{deal.trader}'");
                if (checks.ItemExists != null && !checks.ItemExists(deal.item))
                    errors.Add($"{at}: deal item '{deal.item}' is not in the game");
            }
        }

        static bool HasCycle(QuestPack pack, out string questId)
        {
            var state = new Dictionary<string, int>();
            foreach (QuestDef q in pack.quests)
                if (Visit(pack, q.id, state))
                {
                    questId = q.id;
                    return true;
                }
            questId = null;
            return false;
        }

        // 1 = on the path, 2 = done
        static bool Visit(QuestPack pack, string id, Dictionary<string, int> state)
        {
            if (state.TryGetValue(id, out int s))
                return s == 1;
            state[id] = 1;
            QuestDef q = pack.Find(id);
            if (q != null)
                foreach (string after in q.after)
                    if (Visit(pack, after, state))
                        return true;
            state[id] = 2;
            return false;
        }
    }
}
