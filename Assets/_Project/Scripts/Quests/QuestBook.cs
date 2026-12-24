using System;
using System.Collections.Generic;
using System.Linq;

namespace Dustline.Quests
{
    // What the quest book may read and change in the game. The game passes GameState through QuestWorld, tests a fake.
    public interface IQuestWorld
    {
        // pieces in storage
        int Stored(string itemId);
        // pieces anywhere the player keeps things: storage, backpack and safe container
        int Owned(string itemId);
        // takes pieces from storage; false (and nothing taken) if there are not enough
        bool Take(string itemId, int count);
        // puts pieces into storage; returns how many did not fit
        int Give(string itemId, int count);
        bool ItemExists(string itemId);
        // handed out or found for a quest, no goods of the player: whatever is left over is thrown away with the quest
        bool IsQuestItem(string itemId);
        string ItemName(string itemId);
        // 0 when the trader is not built
        int TraderRank(string traderId);
        bool TraderBuilt(string traderId);
        bool MapAvailable(string mapId);
        bool TutorialDone { get; }
        bool CampDone { get; }
        int PlayerLevel { get; }
        void Grant(int coins, int crystals, int xp);
        // true if the cosmetic exists and was given
        bool GiveCosmetic(string cosmeticId);
        // goods given to a trader (the progress bus counts them for orders and the pass)
        void HandedIn(string itemId, int count);
    }

    public enum QuestStatus
    {
        // not shown: its map is not in the game yet, or a secret not found yet
        Hidden,
        Locked,
        Available,
        Active,
        Ready,
        Done
    }

    public enum QuestResult
    {
        Ok,
        Unknown,
        NotAvailable,
        NotActive,
        NotDone,
        StorageFull,
        MissingItems,
        NoChoice
    }

    // The quests of one save (questline masterplan): which are open, what counts, what they pay. Plain C#, so the
    // state machine runs in tests: Locked -> Available -> (Accept) Active -> Ready -> (Claim) Done. Raids report through
    // ApplyRaid once they end; goods, ranks and the tutorial are read live from the world.
    // What is open (Orhan, feedback 0.6.1): every person tells stories, a line of quests each (Storyline). Turning a quest in
    // opens the next step of its line at once, and a line of somebody else that waited for exactly this quest. A step that
    // needs a higher level or rank pauses its line; it goes on by itself when there is room. Mara always has a step of her
    // story open if there is one. New lines start only when one open quest is left (the old rule of the waves), then up to
    // WaveSize are open again. Never more than MaxOpen at once, MaxPerGiver of one person and one of a line.
    // A save from before that keeps every quest it was offered or has taken; nothing new comes until there is room again.
    public class QuestBook
    {
        // so many are open after new lines have started
        public const int WaveSize = 3;
        // offered and running together, at any time (the open quests of an old save can be more)
        public const int MaxOpen = 5;
        public const int MaxPerGiver = 2;

        public QuestPack Pack { get; }
        public SavedQuests Save { get; }

        readonly IQuestWorld world;
        readonly Action changed;
        readonly Action<string> emit;
        readonly Dictionary<string, QuestDef> defs = new Dictionary<string, QuestDef>();
        readonly List<QuestDef> order;
        // the level the maps of a quest are open from
        readonly Dictionary<string, int> mapLevels = new Dictionary<string, int>();
        // the givers in the order of the journal: the main story first
        readonly List<string> givers = new List<string>();
        readonly List<Storyline> lines;
        readonly Dictionary<string, Storyline> lineOf = new Dictionary<string, Storyline>();

        // changed: the save has to be written. emit: progress bus (quest_done).
        public QuestBook(QuestPack pack, SavedQuests save, IQuestWorld world, Action changed = null, Action<string> emit = null)
        {
            Pack = pack;
            Save = save;
            this.world = world;
            this.changed = changed;
            this.emit = emit;
            Save.Heal();
            foreach (QuestDef q in pack.quests)
                if (!string.IsNullOrEmpty(q.id) && !defs.ContainsKey(q.id))
                    defs.Add(q.id, q);
            order = QuestLines.Build(pack);
            foreach (QuestDef q in order)
                mapLevels.Add(q.id, QuestLines.MapLevel(q));
            givers.Add(QuestKinds.Mara);
            foreach (string giver in QuestKinds.Givers)
                if (giver != QuestKinds.Mara)
                    givers.Add(giver);
            foreach (QuestDef q in pack.quests)
                if (!givers.Contains(q.giver))
                    givers.Add(q.giver);
            lines = QuestLines.Lines(pack, order);
            foreach (Storyline line in lines)
                foreach (string id in line.quests)
                    lineOf[id] = line;
        }

        public IQuestWorld World => world;

        public QuestDef Def(string questId) => questId != null && defs.TryGetValue(questId, out QuestDef q) ? q : null;

        // ----- status -----

        public QuestStatus Status(QuestDef q)
        {
            if (q == null)
                return QuestStatus.Hidden;
            SavedQuest saved = Save.Find(q.id);
            if (saved != null && saved.state == QuestState.Done)
                return QuestStatus.Done;
            if (!MapsReady(q))
                return QuestStatus.Hidden;
            if (saved != null)
            {
                bool complete = IsComplete(q, saved);
                if (q.secret && !complete)
                    return QuestStatus.Hidden;
                return complete ? QuestStatus.Ready : QuestStatus.Active;
            }

            if (q.secret)
                return QuestStatus.Hidden;
            return Offered(q) ? QuestStatus.Available : QuestStatus.Locked;
        }

        bool MapsReady(QuestDef q)
        {
            foreach (string map in q.maps)
                if (!world.MapAvailable(map))
                    return false;
            return true;
        }

        public QuestStatus Status(string questId) => Status(Def(questId));

        // ----- what is open -----

        // Every quest in the order they come (QuestLines).
        public IReadOnlyList<QuestDef> Order => order;

        // Every line in the order of its first quest. A quest that stands in no file is a line of its own.
        public IReadOnlyList<Storyline> Lines => lines;

        // The line of a quest, null for secret ones.
        public Storyline LineOf(string questId) => questId != null && lineOf.TryGetValue(questId, out Storyline line) ? line : null;

        bool IsRunning(SavedQuest s, out QuestDef q)
        {
            q = s.state == QuestState.Active ? Def(s.id) : null;
            return q != null && !q.secret && MapsReady(q);
        }

        // Quests taken and not turned in yet.
        public int RunningCount()
        {
            int n = 0;
            foreach (SavedQuest s in Save.quests)
                if (IsRunning(s, out _))
                    n++;
            return n;
        }

        bool Offered(QuestDef q)
        {
            UpdateOpen();
            return Save.wave.Contains(q.id) && IsOpen(q);
        }

        // Is this quest of the open ones there to be done? One that cannot be taken any more (its trader was torn down) takes
        // no room. What it waited for is not asked again: a quest offered once stays, whatever a later version links it to.
        bool IsOpen(QuestDef q)
        {
            if (q == null || !MapsReady(q))
                return false;
            SavedQuest saved = Save.Find(q.id);
            return saved != null ? saved.state != QuestState.Done : RankReason(q) == null && LevelReason(q) == null;
        }

        // Open quests there is something to do for out there or at a trader. "Three stalls in the camp" runs on the side.
        int WorkCount()
        {
            int n = 0;
            foreach (string id in Save.wave)
                if (Def(id) is QuestDef q && !InCamp(q) && IsOpen(q))
                    n++;
            return n;
        }

        // Open quests of a giver (null = all).
        int OpenCount(string giver = null)
        {
            int n = 0;
            foreach (string id in Save.wave)
                if (Def(id) is QuestDef q && (giver == null || q.giver == giver) && IsOpen(q))
                    n++;
            return n;
        }

        // The step a line stands at: its first quest that is not done. Null at its end.
        public QuestDef StepOf(Storyline line)
        {
            foreach (string id in line.quests)
                if (!IsDone(id))
                    return Def(id);
            return null;
        }

        public bool IsStarted(Storyline line) => line.quests.Exists(id => Save.Find(id) != null);

        bool HasOpen(Storyline line) => line.quests.Exists(id => Save.wave.Contains(id) && IsOpen(Def(id)));

        // The quest a line could open now, null while one of its quests is open or it waits for something.
        QuestDef Startable(Storyline line)
        {
            QuestDef q = StepOf(line);
            return q == null || q.auto || Save.Find(q.id) != null || Save.wave.Contains(q.id) || !MapsReady(q) || Requirement(q) != null || HasOpen(line) ? null : q;
        }

        // Opens the next step of a line if it can and there is room.
        bool TryOpen(Storyline line)
        {
            QuestDef q = line != null && OpenCount() < MaxOpen ? Startable(line) : null;
            if (q == null || OpenCount(q.giver) >= MaxPerGiver)
                return false;
            Save.wave.Add(q.id);
            return true;
        }

        // what the last look for new quests was based on, so nobody looks again before something changed
        int lastLook;

        void UpdateOpen()
        {
            if (Look() == lastLook)
                return;
            // quests of an old save, and automatic ones: they take room as well
            foreach (SavedQuest s in Save.quests)
                if (IsRunning(s, out _) && !Save.wave.Contains(s.id))
                    Save.wave.Add(s.id);

            // turned in: the same person goes on, then those who waited for it
            List<string> finished = Save.wave.FindAll(IsDone);
            Save.wave.RemoveAll(IsDone);
            foreach (string id in finished)
                TryOpen(LineOf(id));
            foreach (string id in finished)
                foreach (Storyline line in lines)
                    if (Def(line.quests[0]).after.Contains(id))
                        TryOpen(line);

            // Mara's story: work in the camp that runs on the side does not hold it up
            if (!Save.wave.Exists(id => Def(id) is QuestDef q && q.IsStory && IsOpen(q) && !InCamp(q)))
                foreach (Storyline line in lines)
                    if (line.giver == QuestKinds.Mara && TryOpen(line))
                        break;
            // lines that paused
            foreach (Storyline line in lines)
                if (IsStarted(line))
                    TryOpen(line);
            // only one left, or the very first quests (at the start only one trader is built)
            if (WorkCount() <= 1 || WorkCount() < WaveSize && !Save.quests.Exists(s => s.state == QuestState.Done && Def(s.id) is QuestDef q && !q.auto))
                foreach (QuestDef q in NewLines(WaveSize - WorkCount()))
                    TryOpen(LineOf(q.id));
            lastLook = Look();
        }

        // Nothing but a state of the camp to reach (three stalls): it comes along with everything else.
        static bool InCamp(QuestDef q) => q.objectives.Count > 0 && q.objectives.TrueForAll(o => o.kind == QuestKinds.State);

        // Changes with everything that can open a quest: the level, the ranks, what is taken and done.
        int Look()
        {
            int hash = 17;
            unchecked
            {
                hash = hash * 31 + world.PlayerLevel;
                foreach (string giver in givers)
                    hash = hash * 31 + (giver == QuestKinds.Mara ? 0 : world.TraderRank(giver));
                int done = 0;
                foreach (SavedQuest s in Save.quests)
                    if (s.state == QuestState.Done)
                        done++;
                hash = hash * 31 + Save.quests.Count;
                hash = hash * 31 + done;
                hash = hash * 31 + Save.wave.Count;
            }
            return hash == 0 ? 1 : hash;
        }

        // The first quests of lines that could start now, at most so many: people without an open quest who had the fewest so
        // far, one each, on the map there is work on already if they have some there.
        List<QuestDef> NewLines(int most)
        {
            var picked = new List<QuestDef>();
            var open = new List<QuestDef>();
            foreach (Storyline line in lines)
                if (Startable(line) is QuestDef q)
                    open.Add(q);

            string map = "";
            foreach (string id in Save.wave)
                if (map.Length == 0 && IsOpen(Def(id)))
                    map = QuestLines.MapOf(Def(id));
            if (map.Length == 0 && open.Count > 0)
                map = QuestLines.MapOf(open[0]);

            var served = new Dictionary<string, int>();
            foreach (string giver in givers)
                served[giver] = OpenCount(giver) * 1000;
            foreach (SavedQuest s in Save.quests)
                if (Def(s.id) is QuestDef had)
                    served[had.giver]++;
            foreach (string giver in givers.OrderBy(g => served[g]))
            {
                if (picked.Count >= most)
                    break;
                List<QuestDef> his = open.FindAll(q => q.giver == giver);
                QuestDef next = his.Find(q => QuestLines.MapOf(q) == map || QuestLines.MapOf(q).Length == 0) ?? (his.Count > 0 ? his[0] : null);
                if (next == null)
                    continue;
                picked.Add(next);
                open.Remove(next);
            }
            // fewer people than places: a second one of the same
            foreach (QuestDef q in open)
                if (picked.Count < most)
                    picked.Add(q);
            return picked;
        }

        // ----- where a line stands, for the journal -----

        // The step after this quest in its line, null at the end.
        public QuestDef NextStep(QuestDef q)
        {
            Storyline line = LineOf(q.id);
            int i = line != null ? line.quests.IndexOf(q.id) : -1;
            return i >= 0 && i + 1 < line.quests.Count ? Def(line.quests[i + 1]) : null;
        }

        // The lines whose first quest waits for this one.
        public List<Storyline> Opens(QuestDef q) => lines.FindAll(l => Def(l.quests[0]).after.Contains(q.id) && !IsStarted(l));

        // Lines the player has started that cannot go on yet: they need a level, a rank or the quest of somebody else.
        public List<QuestDef> Paused(string giver = null)
        {
            UpdateOpen();
            var list = new List<QuestDef>();
            foreach (Storyline line in lines)
                if ((giver == null || line.giver == giver) && IsStarted(line) && !HasOpen(line) && StepOf(line) is QuestDef q && !q.auto && MapsReady(q))
                    list.Add(q);
            return list;
        }

        // What the lines that start next begin with (when only one quest is left). Nothing if every line runs already.
        public List<QuestDef> Teaser()
        {
            UpdateOpen();
            return NewLines(WaveSize - 1);
        }

        // The next quest of this giver that is neither offered nor taken, for his page. Null at the end of his lines.
        public QuestDef Upcoming(string giver)
        {
            UpdateOpen();
            QuestDef next = null;
            foreach (Storyline line in lines)
                if (line.giver == giver && !HasOpen(line) && StepOf(line) is QuestDef q && !q.auto && MapsReady(q))
                {
                    if (Requirement(q) == null)
                        return q;
                    next ??= q;
                }
            return next;
        }

        // Why a quest is not offered yet, null when it is.
        public string LockReason(QuestDef q)
        {
            string reason = Requirement(q);
            return reason ?? (Offered(q) ? null : "After your open quests");
        }

        // The level, the trader rank or the quest it still waits for, null when it only waits for room.
        public string WaitsFor(QuestDef q) => RankReason(q) ?? LevelReason(q) ?? Requirement(q);

        // The one line under a story that cannot go on yet.
        public string PauseText(QuestDef q)
        {
            string rank = RankReason(q);
            if (rank != null)
                return "Goes on: " + rank;
            foreach (string after in q.after)
                if (!IsDone(after) && Def(after) is QuestDef before)
                    return before.giver == q.giver ? $"Goes on after \"{before.name}\"" : $"Goes on after \"{before.name}\" ({QuestKinds.GiverName(before.giver)})";
            string level = LevelReason(q);
            if (level == null)
                return "Goes on when you have room";
            bool map = !q.secret && QuestLines.MapLevel(q) >= q.level && QuestLines.MapOf(q).Length > 0 && QuestLines.MapLevel(q) > 1;
            return map ? $"Goes on in {QuestLines.MapShort(QuestLines.MapOf(q))}: {level}" : "Goes on: " + level;
        }

        // What the quest itself asks for before it can be offered, null when all of that is met.
        // done: quests that count as done already.
        string Requirement(QuestDef q, ICollection<string> done = null)
        {
            string rank = RankReason(q);
            if (rank != null)
                return rank;
            foreach (string after in q.after)
            {
                if (!IsDone(after) && (done == null || !done.Contains(after)))
                {
                    QuestDef before = Def(after);
                    return "After \"" + (before != null ? before.name : after) + "\"";
                }
            }
            return LevelReason(q);
        }

        string RankReason(QuestDef q)
        {
            if (q.IsStory)
                return null;
            if (!world.TraderBuilt(q.giver))
                return $"Build the {QuestKinds.GiverName(q.giver)}";
            return world.TraderRank(q.giver) < q.Rank ? $"{QuestKinds.GiverName(q.giver)} rank {q.Rank}" : null;
        }

        // its own level, and never a map that is still locked (secret quests are not offered, they keep to their own level)
        string LevelReason(QuestDef q)
        {
            int level = q.secret || !mapLevels.TryGetValue(q.id, out int map) ? q.level : Math.Max(q.level, map);
            return world.PlayerLevel < level ? $"Level {level}" : null;
        }

        public bool IsDone(string questId)
        {
            SavedQuest s = Save.Find(questId);
            return s != null && s.state == QuestState.Done;
        }

        public List<QuestObjective> Objectives(QuestDef q)
        {
            SavedQuest saved = Save.Find(q.id);
            return q.Objectives(saved != null ? saved.choice : null);
        }

        // Progress of one objective: stored for raid work, read live for goods, ranks and the tutorial.
        public int Progress(QuestDef q, int index)
        {
            SavedQuest saved = Save.Find(q.id);
            List<QuestObjective> list = q.Objectives(saved != null ? saved.choice : null);
            if (index < 0 || index >= list.Count)
                return 0;
            if (saved != null && saved.state == QuestState.Done)
                return list[index].count;
            return Math.Min(list[index].count, Count(list[index], saved, index));
        }

        int Count(QuestObjective o, SavedQuest saved, int index)
        {
            switch (o.kind)
            {
                case QuestKinds.HandIn: return world.Stored(o.item);
                case QuestKinds.State: return StateCount(o.item);
                default: return saved != null ? saved.Count(index) : 0;
            }
        }

        int StateCount(string what)
        {
            switch (what)
            {
                case "tutorial": return world.TutorialDone ? 1 : 0;
                case "camp": return world.CampDone ? 1 : 0;
                case "built":
                case "rank2":
                {
                    int n = 0;
                    foreach (string giver in QuestKinds.Givers)
                        if (giver != QuestKinds.Mara && (what == "built" ? world.TraderBuilt(giver) : world.TraderRank(giver) >= 2))
                            n++;
                    return n;
                }
                default: return 0;
            }
        }

        bool IsComplete(QuestDef q, SavedQuest saved)
        {
            if (q.choices.Count > 0 && string.IsNullOrEmpty(saved.choice))
                return false;
            List<QuestObjective> list = q.Objectives(saved.choice);
            for (int i = 0; i < list.Count; i++)
                if (Math.Min(list[i].count, Count(list[i], saved, i)) < list[i].count)
                    return false;
            return true;
        }

        // Quests of one giver (or the story) the player can see, by chapter or act (the quests of a map have a file of
        // their own), else in the order of the files.
        public List<QuestDef> Visible(string giver)
        {
            var list = new List<QuestDef>();
            foreach (QuestDef q in Pack.quests)
                if (q.giver == giver && Status(q) != QuestStatus.Hidden)
                    list.Add(q);
            return list.OrderBy(q => q.IsStory ? q.act : q.chapter).ToList();
        }

        // Quests that wait for a delivery at this trader (DELIVER to someone other than the giver).
        public List<QuestDef> DeliveriesTo(string traderId)
        {
            var list = new List<QuestDef>();
            foreach (QuestDef q in Journal(QuestStatus.Active))
            {
                List<QuestObjective> objectives = Objectives(q);
                for (int i = 0; i < objectives.Count; i++)
                    if (objectives[i].kind == QuestKinds.Deliver && DeliverTo(q, objectives[i]) == traderId && Progress(q, i) < objectives[i].count)
                    {
                        list.Add(q);
                        break;
                    }
            }
            return list;
        }

        // Whom a delivery goes to: the named trader, or the giver while that trader is not built (masterplan 7.1, Q-WD-01-03).
        public string DeliverTo(QuestDef q, QuestObjective o)
        {
            if (string.IsNullOrEmpty(o.to) || o.to == q.giver)
                return q.giver;
            return o.to == QuestKinds.Mara || world.TraderBuilt(o.to) ? o.to : q.giver;
        }

        public int Count(QuestStatus status)
        {
            int n = 0;
            foreach (QuestDef q in Pack.quests)
                if (Status(q) == status)
                    n++;
            return n;
        }

        // Quests finished and waiting for their reward, of one giver (null = all).
        public int ReadyCount(string giver = null)
        {
            int n = 0;
            foreach (SavedQuest s in Save.quests)
            {
                QuestDef q = s.state == QuestState.Active ? Def(s.id) : null;
                if (q != null && (giver == null || q.giver == giver) && Status(q) == QuestStatus.Ready)
                    n++;
            }
            return n;
        }

        // ----- actions -----

        public QuestResult Accept(string questId)
        {
            QuestDef q = Def(questId);
            if (q == null)
                return QuestResult.Unknown;
            if (Status(q) != QuestStatus.Available)
                return QuestResult.NotAvailable;
            if (!Issue(q.issue))
                return QuestResult.StorageFull;

            Save.quests.Add(new SavedQuest { id = q.id });
            if (Save.tracked.Count < QuestPack.MaxTracked && !q.secret && HasRaidWork(q))
                Save.tracked.Add(q.id);
            changed?.Invoke();
            return QuestResult.Ok;
        }

        // Puts issued items into storage, all or nothing. A quest item that is still in the backpack from an abandoned quest
        // counts, so nobody gets a second one.
        bool Issue(List<QuestItemCount> items)
        {
            var given = new List<QuestItemCount>();
            foreach (QuestItemCount give in items)
            {
                int spare = world.IsQuestItem(give.item) && !StillNeeded(give.item) ? world.Owned(give.item) : 0;
                int count = give.count - spare;
                if (count <= 0)
                    continue;
                int left = world.Give(give.item, count);
                given.Add(new QuestItemCount { item = give.item, count = count - left });
                if (left > 0)
                {
                    foreach (QuestItemCount back in given)
                        if (back.count > 0)
                            world.Take(back.item, back.count);
                    return false;
                }
            }
            return true;
        }

        // Picks an option of a decision. An option without objectives finishes the quest right away.
        public QuestResult Choose(string questId, string choiceId)
        {
            QuestDef q = Def(questId);
            SavedQuest saved = q != null ? Save.Find(questId) : null;
            if (q == null || saved == null)
                return QuestResult.Unknown;
            if (saved.state != QuestState.Active || !string.IsNullOrEmpty(saved.choice))
                return QuestResult.NotActive;
            if (q.Choice(choiceId) == null)
                return QuestResult.NoChoice;

            saved.choice = choiceId;
            changed?.Invoke();
            return Status(q) == QuestStatus.Ready ? Claim(questId) : QuestResult.Ok;
        }

        // Hands a quest item to the trader of a DELIVER objective.
        public QuestResult Deliver(string questId, int index)
        {
            QuestDef q = Def(questId);
            SavedQuest saved = q != null ? Save.Find(questId) : null;
            if (q == null || saved == null || saved.state != QuestState.Active)
                return QuestResult.NotActive;
            List<QuestObjective> list = q.Objectives(saved.choice);
            if (index < 0 || index >= list.Count || list[index].kind != QuestKinds.Deliver)
                return QuestResult.Unknown;

            QuestObjective o = list[index];
            int missing = o.count - saved.Count(index);
            if (missing <= 0)
                return QuestResult.Ok;
            int have = Math.Min(missing, world.Stored(o.item));
            if (have <= 0 || !world.Take(o.item, have))
                return QuestResult.MissingItems;
            saved.Set(index, saved.Count(index) + have);
            changed?.Invoke();
            return QuestResult.Ok;
        }

        // How many issued items are missing (lost in a raid): the trader hands out new ones (masterplan 4.4).
        public int MissingIssued(QuestDef q, out string itemId)
        {
            itemId = null;
            SavedQuest saved = Save.Find(q.id);
            if (saved == null || saved.state != QuestState.Active)
                return 0;
            List<QuestObjective> list = q.Objectives(saved.choice);
            foreach (QuestItemCount give in q.issue)
            {
                int used = 0;
                for (int i = 0; i < list.Count; i++)
                    if ((list[i].kind == QuestKinds.Place || list[i].kind == QuestKinds.Deliver) && list[i].item == give.item)
                        used += Math.Min(list[i].count, saved.Count(i));
                int missing = give.count - used - world.Owned(give.item);
                if (missing > 0)
                {
                    itemId = give.item;
                    return missing;
                }
            }
            return 0;
        }

        public QuestResult Reissue(string questId)
        {
            QuestDef q = Def(questId);
            if (q == null)
                return QuestResult.Unknown;
            int missing = MissingIssued(q, out string item);
            if (missing <= 0)
                return QuestResult.NotAvailable;
            int left = world.Give(item, missing);
            changed?.Invoke();
            return left > 0 ? QuestResult.StorageFull : QuestResult.Ok;
        }

        public QuestResult Claim(string questId)
        {
            QuestDef q = Def(questId);
            if (q == null)
                return QuestResult.Unknown;
            if (Status(q) != QuestStatus.Ready)
                return QuestResult.NotDone;

            SavedQuest saved = Save.Find(q.id);
            List<QuestObjective> list = q.Objectives(saved.choice);
            // goods leave the storage first, so nothing is paid for goods that are gone
            foreach (QuestObjective o in list)
                if (o.kind == QuestKinds.HandIn && world.Stored(o.item) < o.count)
                    return QuestResult.MissingItems;
            foreach (QuestObjective o in list)
                if (o.kind == QuestKinds.HandIn && world.Take(o.item, o.count))
                    world.HandedIn(o.item, o.count);

            saved.state = QuestState.Done;
            saved.counts.Clear();
            Save.tracked.Remove(q.id);
            // the found quest items go to the trader; spare copies no open quest needs are thrown away. Goods a quest asked to
            // put down somewhere (candles, grenades, silver) are the player's own: what is left of them stays in the storage
            foreach (QuestObjective o in list)
                if (o.kind == QuestKinds.Fetch)
                    world.Take(o.item, Math.Min(o.count, world.Stored(o.item)));
            foreach (QuestObjective o in list)
                if ((o.kind == QuestKinds.Fetch || o.kind == QuestKinds.Place || o.kind == QuestKinds.Deliver) && world.IsQuestItem(o.item) && !StillNeeded(o.item))
                    world.Take(o.item, world.Stored(o.item));
            foreach (QuestItemCount give in q.issue)
                if (world.IsQuestItem(give.item) && !StillNeeded(give.item))
                    world.Take(give.item, world.Stored(give.item));

            Pay(q.reward);
            QuestChoice choice = q.Choice(saved.choice);
            if (choice != null)
                Pay(choice.reward);
            changed?.Invoke();
            emit?.Invoke("quest_done");
            return QuestResult.Ok;
        }

        // Whether a running quest can be given up: not the main story, not a found secret, not one that runs by itself,
        // and not one that is done and only waits to be turned in.
        public bool CanAbandon(QuestDef q) =>
            q != null && !q.IsStory && !q.secret && !q.auto && Status(q) == QuestStatus.Active;

        // Gives a running quest up: its progress is gone, it is open to take again. Handed-out items and found quest items
        // no other quest needs go back, so taking it again never doubles them.
        public QuestResult Abandon(string questId)
        {
            QuestDef q = Def(questId);
            if (q == null)
                return QuestResult.Unknown;
            if (!CanAbandon(q))
                return QuestResult.NotActive;

            SavedQuest saved = Save.Find(q.id);
            List<QuestObjective> list = q.Objectives(saved.choice);
            Save.quests.Remove(saved);
            Save.tracked.Remove(q.id);
            // it stays open, also one of an old save that no line would offer yet
            if (!Save.wave.Contains(q.id))
                Save.wave.Add(q.id);
            foreach (QuestItemCount give in q.issue)
                if (!StillNeeded(give.item))
                    world.Take(give.item, Math.Min(give.count, world.Stored(give.item)));
            foreach (QuestObjective o in list)
                if (o.kind == QuestKinds.Fetch && !StillNeeded(o.item))
                    world.Take(o.item, world.Stored(o.item));
            changed?.Invoke();
            return QuestResult.Ok;
        }

        // ----- the journal -----

        // A new quest the player has not looked at yet (the journal badge and the goal line's NEW).
        public bool IsNew(QuestDef q) => q != null && Status(q) == QuestStatus.Available && !Save.seen.Contains(q.id);

        // Marks new quests as looked at. True if any was new.
        public bool MarkSeen(IEnumerable<QuestDef> quests)
        {
            bool any = false;
            foreach (QuestDef q in quests)
                if (IsNew(q))
                {
                    Save.seen.Add(q.id);
                    any = true;
                }
            if (any)
                changed?.Invoke();
            return any;
        }

        // What waits in the journal: quests to turn in and new quests not looked at yet.
        public int Waiting()
        {
            int n = ReadyCount();
            foreach (QuestDef q in Offers())
                if (!Save.seen.Contains(q.id))
                    n++;
            return n;
        }

        // All quests in one state across every giver, for the journal: the main story first, then the traders in their
        // usual order, each in the order of the files.
        public List<QuestDef> Journal(QuestStatus status)
        {
            if (status == QuestStatus.Available)
                return Offers();
            var list = new List<QuestDef>();
            bool touched = status == QuestStatus.Active || status == QuestStatus.Ready || status == QuestStatus.Done;
            foreach (string giver in givers)
            {
                foreach (QuestDef q in Pack.quests)
                    if (q.giver == giver && (!touched || Save.Find(q.id) != null) && Status(q) == status)
                        list.Add(q);
            }
            return list;
        }

        // The new quests to take, the main story first.
        List<QuestDef> Offers()
        {
            UpdateOpen();
            var list = new List<QuestDef>();
            foreach (string giver in givers)
                foreach (string id in Save.wave)
                    if (Def(id) is QuestDef q && q.giver == giver && Status(q) == QuestStatus.Available)
                        list.Add(q);
            return list;
        }

        bool StillNeeded(string itemId)
        {
            foreach (SavedQuest s in Save.quests)
            {
                if (s.state != QuestState.Active)
                    continue;
                QuestDef q = Def(s.id);
                if (q == null)
                    continue;
                foreach (QuestObjective o in q.Objectives(s.choice))
                    if (o.item == itemId && (o.kind == QuestKinds.Fetch || o.kind == QuestKinds.Place || o.kind == QuestKinds.Deliver))
                        return true;
                foreach (QuestItemCount give in q.issue)
                    if (give.item == itemId)
                        return true;
            }
            return false;
        }

        void Pay(QuestReward r)
        {
            world.Grant(r.coins, r.crystals, r.Xp);
            foreach (QuestItemCount item in r.items)
                Owe(item.item, item.count);
            if (!string.IsNullOrEmpty(r.title) && !Save.titles.Contains(r.title))
                Save.titles.Add(r.title);
            if (!string.IsNullOrEmpty(r.cosmetic) && !world.GiveCosmetic(r.cosmetic) && !Save.cosmetics.Contains(r.cosmetic))
                Save.cosmetics.Add(r.cosmetic);
            foreach (string flag in r.flags)
                if (!Save.flags.Contains(flag))
                    Save.flags.Add(flag);
            foreach (QuestDeal deal in r.deals)
            {
                string key = deal.trader + ":" + deal.item;
                if (!Save.deals.Contains(key))
                    Save.deals.Add(key);
            }
            PayOwed();
        }

        void Owe(string itemId, int count)
        {
            foreach (SavedOwed o in Save.owed)
                if (o.item == itemId)
                {
                    o.count += count;
                    return;
                }
            Save.owed.Add(new SavedOwed { item = itemId, count = count });
        }

        // Rewards that were promised and never built. Who still waits for one gets what the quest pays today.
        static string Instead(string itemId) => itemId == "lockpick_set" ? "smoke_grenade" : itemId.StartsWith("stash_map_", StringComparison.Ordinal) ? "flashbang" : null;

        // Gives what is owed and fits: items the game knows now (a later build) and storage room. True if anything moved.
        // A debt is struck off before it is paid: storing the item tells the camp's windows, those ask for the quests, and that
        // comes back in here. With the debt still open every reward was paid again and again until the storage was full.
        public bool PayOwed()
        {
            bool moved = false;
            foreach (SavedOwed o in Save.owed)
                if (!world.ItemExists(o.item) && Instead(o.item) is string other && world.ItemExists(other))
                    o.item = other;
            foreach (SavedOwed o in new List<SavedOwed>(Save.owed))
            {
                if (!world.ItemExists(o.item) || !Save.owed.Remove(o) || o.count <= 0)
                    continue;
                int left = world.Give(o.item, o.count);
                moved |= left < o.count;
                if (left > 0)
                    Owe(o.item, left);
            }
            return moved;
        }

        public bool HasFlag(string flag) => Save.flags.Contains(flag);

        public bool DealOpen(string traderId, string itemId) => Save.deals.Contains(traderId + ":" + itemId);

        // The turn-in line, with the variant of a set flag (masterplan 6.4, Q-QM-04-04).
        public string TurnInText(QuestDef q)
        {
            foreach (QuestLine line in q.turnin_if)
                if (HasFlag(line.flag))
                    return line.text;
            SavedQuest saved = Save.Find(q.id);
            QuestChoice choice = saved != null ? q.Choice(saved.choice) : null;
            return choice != null && !string.IsNullOrEmpty(choice.turnin) ? choice.turnin : q.turnin;
        }

        // ----- tracking -----

        public bool IsTracked(string questId) => Save.tracked.Contains(questId);

        public void Track(string questId, bool on)
        {
            if (on && !Save.tracked.Contains(questId))
            {
                if (Save.tracked.Count >= QuestPack.MaxTracked)
                    Save.tracked.RemoveAt(0);
                Save.tracked.Add(questId);
            }
            else if (!on)
                Save.tracked.Remove(questId);
            changed?.Invoke();
        }

        // The quests the HUD shows: the tracked ones that are still running, else the first running ones with raid work.
        public List<QuestDef> TrackedOrRunning()
        {
            var list = new List<QuestDef>();
            foreach (string id in Save.tracked)
            {
                QuestDef q = Def(id);
                if (q != null && Status(q) == QuestStatus.Active)
                    list.Add(q);
            }
            if (list.Count > 0)
                return list;
            foreach (SavedQuest s in Save.quests)
            {
                QuestDef q = Def(s.id);
                if (q != null && Status(q) == QuestStatus.Active && HasRaidWork(q) && list.Count < QuestPack.MaxTracked)
                    list.Add(q);
            }
            return list;
        }

        // What the raid HUD shows on this map: the tracked quests with something left to do here, else the first running ones
        // that have. A quest of another map would only be in the way.
        public List<QuestDef> ShownOn(string map)
        {
            var here = new List<QuestDef>();
            foreach ((QuestDef quest, int _, QuestObjective _) in RaidWork(map))
                if (!here.Contains(quest))
                    here.Add(quest);
            List<QuestDef> tracked = here.FindAll(q => IsTracked(q.id));
            if (tracked.Count > 0)
                return tracked;
            here.RemoveAll(q => q.secret);
            if (here.Count > QuestPack.MaxTracked)
                here.RemoveRange(QuestPack.MaxTracked, here.Count - QuestPack.MaxTracked);
            return here;
        }

        // Whether a quest has something to do in a raid (only those show in the raid HUD).
        public bool HasRaidWork(QuestDef q)
        {
            foreach (QuestObjective o in q.Objectives(null))
                if (QuestKinds.InRaid(o.kind))
                    return true;
            foreach (QuestChoice c in q.choices)
                foreach (QuestObjective o in c.objectives)
                    if (QuestKinds.InRaid(o.kind))
                        return true;
            return false;
        }

        // ----- upkeep -----

        // Automatic story steps, secrets that open by themselves, owed items. Safe to call often.
        public void Refresh()
        {
            bool dirty = PayOwed();
            if (Save.raidLost)
            {
                BreakStreaks();
                Save.raidLost = false;
                dirty = true;
            }
            foreach (QuestDef q in Pack.quests)
            {
                if (!q.auto && !q.secret)
                    continue;
                if (Save.Find(q.id) == null)
                {
                    // neither waits for a line
                    if (MapsReady(q) && Requirement(q) == null)
                    {
                        Save.quests.Add(new SavedQuest { id = q.id });
                        dirty = true;
                    }
                }
                if (q.auto && Status(q) == QuestStatus.Ready && q.reward.IsEmpty)
                {
                    SavedQuest saved = Save.Find(q.id);
                    saved.state = QuestState.Done;
                    saved.counts.Clear();
                    Save.tracked.Remove(q.id);
                    dirty = true;
                }
            }
            if (dirty)
                changed?.Invoke();
        }

        // A raid the app was closed in counts as a death (GameState.ResolveAbandonedRaid), so it breaks every running series.
        void BreakStreaks()
        {
            foreach (SavedQuest s in Save.quests)
            {
                QuestDef q = s.state == QuestState.Active ? Def(s.id) : null;
                if (q == null)
                    continue;
                List<QuestObjective> list = q.Objectives(s.choice);
                for (int i = 0; i < list.Count; i++)
                    if (list[i].kind == QuestKinds.Streak && s.Count(i) < list[i].count)
                        s.Set(i, 0);
            }
        }

        // ----- raids -----

        // The quests that count in a raid on this map, and their objectives (for the director that places items and zones).
        public IEnumerable<(QuestDef quest, int index, QuestObjective objective)> RaidWork(string map)
        {
            foreach (SavedQuest s in Save.quests)
            {
                if (s.state != QuestState.Active)
                    continue;
                QuestDef q = Def(s.id);
                if (q == null)
                    continue;
                if (!MapsReady(q))
                    continue;
                List<QuestObjective> list = q.Objectives(s.choice);
                for (int i = 0; i < list.Count; i++)
                {
                    QuestObjective o = list[i];
                    if (!QuestKinds.InRaid(o.kind) || s.Count(i) >= o.count || !OnMap(o, map))
                        continue;
                    if (o.kind == QuestKinds.Visit || o.kind == QuestKinds.Place)
                    {
                        QuestPlace place = Pack.Place(o.place);
                        if (place == null || place.map != map)
                            continue;
                    }
                    yield return (q, i, o);
                }
            }
        }

        static bool OnMap(QuestObjective o, string map) => o.maps.Count == 0 || o.maps.Contains(map);

        // Credits the end of a raid to every running quest. Returns a line per objective that moved ("Night Watch: 5/8").
        // givers: gets the giver of every line, for his face beside it.
        public List<string> ApplyRaid(RaidReport report, List<string> givers = null)
        {
            var lines = new List<string>();
            bool dirty = false;
            foreach (SavedQuest s in Save.quests)
            {
                if (s.state != QuestState.Active)
                    continue;
                QuestDef q = Def(s.id);
                if (q == null)
                    continue;
                List<QuestObjective> list = q.Objectives(s.choice);
                SavedQuest after = Applied(q, s, report);
                for (int i = 0; i < list.Count; i++)
                {
                    if (after.Count(i) == s.Count(i))
                        continue;
                    dirty = true;
                    if (after.Count(i) > s.Count(i) && !q.secret)
                    {
                        lines.Add($"{q.name}: {QuestText.Objective(list[i], Pack, world.ItemName)} {Math.Min(after.Count(i), list[i].count)}/{list[i].count}");
                        givers?.Add(q.giver);
                    }
                }
                s.counts = after.counts;
            }
            if (dirty)
                changed?.Invoke();
            return lines;
        }

        // What the objectives of a running quest would show if the raid ended now with this report (the HUD tracker). A quest
        // for one raid shows what this raid has done so far, although it only counts once everything is done.
        public List<int> Preview(QuestDef q, RaidReport report)
        {
            var counts = new List<int>();
            SavedQuest s = Save.Find(q.id);
            if (s == null)
                return counts;
            SavedQuest after = s.state == QuestState.Active ? Applied(q, s, report) : s;
            List<QuestObjective> list = q.Objectives(s.choice);
            float limit = q.raid_minutes > 0 ? q.raid_minutes * 60f : float.MaxValue;
            for (int i = 0; i < list.Count; i++)
            {
                int n = Count(list[i], after, i);
                if (q.one_raid && s.state == QuestState.Active && QuestKinds.InRaid(list[i].kind))
                    n = Math.Max(n, Delta(q, list[i], i, report, limit));
                counts.Add(Math.Min(list[i].count, n));
            }
            return counts;
        }

        // The saved progress of one quest after the raid, on a copy.
        SavedQuest Applied(QuestDef q, SavedQuest s, RaidReport r)
        {
            SavedQuest copy = s.Copy();
            List<QuestObjective> list = q.Objectives(s.choice);
            float limit = q.raid_minutes > 0 ? q.raid_minutes * 60f : float.MaxValue;

            if (q.one_raid)
            {
                // everything in this one raid (within the time), or nothing of it counts
                bool all = true;
                var fresh = new int[list.Count];
                for (int i = 0; i < list.Count; i++)
                {
                    if (!QuestKinds.InRaid(list[i].kind))
                        continue;
                    fresh[i] = Math.Min(list[i].count, Delta(q, list[i], i, r, limit));
                    all &= fresh[i] >= list[i].count;
                }
                if (all)
                    for (int i = 0; i < list.Count; i++)
                        if (QuestKinds.InRaid(list[i].kind))
                            copy.Set(i, list[i].count);
                return copy;
            }

            for (int i = 0; i < list.Count; i++)
            {
                QuestObjective o = list[i];
                if (!QuestKinds.InRaid(o.kind) || copy.Count(i) >= o.count)
                    continue;
                if (o.kind == QuestKinds.Streak)
                {
                    // a death anywhere breaks the series; a good raid on its maps adds one
                    if (!r.Extracted)
                        copy.Set(i, 0);
                    else if (OnMap(o, r.Map) && RaidConditions(o, r, r.Worn) && KillsMatching(o, r, limit) >= o.min_kills)
                        copy.Set(i, copy.Count(i) + 1);
                    continue;
                }
                copy.Set(i, Math.Min(o.count, copy.Count(i) + Delta(q, o, i, r, limit)));
            }
            return copy;
        }

        // What one raid adds to one objective.
        int Delta(QuestDef q, QuestObjective o, int index, RaidReport r, float limit)
        {
            if (!OnMap(o, r.Map))
                return 0;
            switch (o.kind)
            {
                case QuestKinds.Kill: return KillsMatching(o, r, limit);
                case QuestKinds.Boss:
                {
                    int n = 0;
                    foreach (KillRecord k in r.Kills)
                        if (k.Boss && k.Time <= limit && (string.IsNullOrEmpty(o.target) || o.target == "any" || o.target == k.BossId) && Conditions(o, k, r))
                            n++;
                    return n;
                }
                case QuestKinds.Search:
                {
                    int n = 0;
                    foreach (OpenRecord open in r.Opened)
                        if (open.Time <= limit && RaidConditions(o, r, open.Worn) && Moment(o, false, open.Storm, open.OnTrain, false, false, open.OnRoof, false) && ContainerMatches(o, open) && InPlace(o.place, open.X, open.Z) && InAnyPlace(o.places, open.X, open.Z))
                            n++;
                    return n;
                }
                case QuestKinds.Heal: return r.Heals;
                case QuestKinds.Use: return r.UsedOf(o.item);
                case QuestKinds.Extract: return r.Extracted && r.Seconds <= limit && RaidConditions(o, r, r.Worn) && InPlace(o.place, r.EndX, r.EndZ) &&
                                                 (r.Left415 || !o.cond.Contains(QuestKinds.The415)) && (r.LeftGondola || !o.cond.Contains(QuestKinds.LastGondola)) &&
                                                 QuestKinds.BlastsReached(o.cond, r.Blasts) && QuestKinds.BellsReached(o.cond, r.Bells) &&
                                                 (r.RodeTram || !o.cond.Contains(QuestKinds.RodeTram)) ? 1 : 0;
                case QuestKinds.Raids: return r.Extracted && RaidConditions(o, r, r.Worn) && KillsMatching(o, r, limit) >= o.min_kills ? 1 : 0;
                case QuestKinds.Fetch: return r.Extracted && r.Seconds <= limit ? r.BroughtOf(o.item) : 0;
                case QuestKinds.Visit:
                {
                    if (!r.Extracted)
                        return 0;
                    // the visit of another quest to the same place may have been a shorter one
                    foreach (SpotRecord v in r.Visited)
                        if (v.Place == o.place && (string.IsNullOrEmpty(v.Quest) || (v.Quest == q.id && v.Objective == index)) && v.Time <= limit && RaidConditions(o, r, v.Worn) && Moment(o, v.InWheat, v.Storm, v.OnTrain, v.OnSled, v.OnRopeway, v.OnRoof, v.BellRings) && (v.OnBoat || !o.cond.Contains(QuestKinds.OnBoat)) &&
                            QuestKinds.BlastsReached(o.cond, v.Blasts) && QuestKinds.BellsReached(o.cond, v.Bells))
                            return 1;
                    return 0;
                }
                case QuestKinds.Place:
                {
                    int n = 0;
                    foreach (SpotRecord p in r.Placed)
                        if (p.Quest == q.id && p.Objective == index && p.Time <= limit)
                            n += Math.Max(1, p.Count);
                    return n;
                }
                default: return 0;
            }
        }

        int KillsMatching(QuestObjective o, RaidReport r, float limit)
        {
            int n = 0;
            foreach (KillRecord k in r.Kills)
                if (k.Time <= limit && TargetMatches(o.target, k) && InPlace(o.place, k.X, k.Z) && Conditions(o, k, r))
                    n++;
            return n;
        }

        static bool TargetMatches(string target, KillRecord k)
        {
            switch (target)
            {
                case "raider": return k.Raider;
                case "scavenger": return !k.Raider && !k.Boss;
                case "elite": return k.Elite;
                default: return true;
            }
        }

        bool InPlace(string placeId, float x, float z)
        {
            if (string.IsNullOrEmpty(placeId))
                return true;
            QuestPlace place = Pack.Place(placeId);
            return place != null && place.Contains(x, z);
        }

        // no places = anywhere
        bool InAnyPlace(List<string> placeIds, float x, float z)
        {
            foreach (string id in placeIds)
                if (InPlace(id, x, z))
                    return true;
            return placeIds.Count == 0;
        }

        static bool ContainerMatches(QuestObjective o, OpenRecord open)
        {
            if (string.IsNullOrEmpty(o.container))
                return !open.Body;
            if (o.container == "body")
                return open.Body;
            // the quests write WeaponCase, the container's own id is weapon_case
            return !open.Body && open.Kind != null && open.Kind.Replace("_", "").IndexOf(o.container, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // Night, day, worn gear and what happened at Checkpoint Zero and Rust Harbor, for everything that is no kill. worn: the gear on at that
        // moment.
        static bool RaidConditions(QuestObjective o, RaidReport r, string[] worn)
        {
            foreach (string c in o.cond)
            {
                if (c == "night" && !r.Night) return false;
                if (c == "day" && r.Night) return false;
                if (c == QuestKinds.Visa && !r.Visa) return false;
                if (c == QuestKinds.RodeBelt && !r.RodeBelt) return false;
                if (c == QuestKinds.Alarm && !r.Alarm) return false;
                if (c == QuestKinds.NoAlarm && !r.NoAlarm) return false;
                if (c == QuestKinds.CrossedLine && !r.CrossedLine) return false;
                if (c == QuestKinds.TankBurst && !r.TankBurst) return false;
                if (c == QuestKinds.LampLit && !r.LampLit) return false;
                if (c.StartsWith(QuestKinds.Landed, StringComparison.Ordinal) && !r.Landed.Contains(c.Substring(QuestKinds.Landed.Length))) return false;
                if (c.StartsWith(QuestKinds.Wear, StringComparison.Ordinal) && !Has(worn, c.Substring(QuestKinds.Wear.Length))) return false;
            }
            return true;
        }

        // Hidden in the crop, in the dust storm (Harvest Fields), riding a train (Tungelheim Depot) the sled (Blackpine Forest) or
        // the ropeway (Kestrel Quarry), on a roof, at the stroke of the clock (Old Tungelheim).
        static bool Moment(QuestObjective o, bool inWheat, bool storm, bool onTrain, bool onSled, bool onRopeway, bool onRoof, bool bellRings) =>
            (inWheat || !o.cond.Contains(QuestKinds.InWheat)) && (storm || !o.cond.Contains(QuestKinds.Storm)) &&
            (onTrain || !o.cond.Contains(QuestKinds.OnTrain)) && (onSled || !o.cond.Contains(QuestKinds.OnSled)) &&
            (onRopeway || !o.cond.Contains(QuestKinds.OnRopeway)) && (onRoof || !o.cond.Contains(QuestKinds.OnRoof)) &&
            (bellRings || !o.cond.Contains(QuestKinds.BellRings));

        static bool Has(string[] ids, string id) => ids != null && Array.IndexOf(ids, id) >= 0;

        static bool Conditions(QuestObjective o, KillRecord k, RaidReport r)
        {
            if (!Moment(o, k.InWheat, k.Storm, k.OnTrain, k.OnSled, k.OnRopeway, k.OnRoof, k.BellRings) || (!k.RingStands && o.cond.Contains(QuestKinds.RingStands)) ||
                !QuestKinds.BlastsReached(o.cond, k.Blasts) || !QuestKinds.BellsReached(o.cond, k.Bells))
                return false;
            foreach (string c in o.cond)
            {
                if (c == "night" && !r.Night) return false;
                if (c == "day" && r.Night) return false;
                if (c.StartsWith(QuestKinds.Wear, StringComparison.Ordinal) && !Has(k.Worn, c.Substring(QuestKinds.Wear.Length))) return false;
                if (c.StartsWith(QuestKinds.Buff, StringComparison.Ordinal) && !Has(k.Buffs, c.Substring(QuestKinds.Buff.Length))) return false;
                if (c == "pistol" && k.WeaponClass != "pistol") return false;
                if (c == "rifle" && k.WeaponClass != "rifle") return false;
                if (c == "energy" && !k.Energy) return false;
                if (c == QuestKinds.WallGun && !k.WallGun) return false;
                if (c == QuestKinds.OnBoat && !k.OnBoat) return false;
                if (c == QuestKinds.Harpoon && !k.Harpoon) return false;
                if (c == QuestKinds.Drowned && !k.Drowned) return false;
                if (c == QuestKinds.FishNet && !k.FishNet) return false;
                if (c.StartsWith("weapon:", StringComparison.Ordinal) && k.WeaponId != c.Substring(7)) return false;
                if (c.StartsWith("dist:", StringComparison.Ordinal) && float.TryParse(c.Substring(5), System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out float meters) && k.Distance < meters)
                    return false;
            }
            return true;
        }
    }
}
