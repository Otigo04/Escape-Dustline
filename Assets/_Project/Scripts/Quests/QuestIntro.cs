namespace Dustline.Quests
{
    // How far the short introduction to the quests is. Saved as a number, so only add new steps at the end.
    public enum QuestIntroStep
    {
        // Mara has not said anything about quests yet
        Tell,
        // she has: arrows lead to a first quest and its Accept button
        Take,
        // a quest was taken, or the introduction was dismissed
        Over
    }

    // What the camp shows for it right now.
    public enum QuestIntroCue
    {
        None,
        // Mara's words
        Tell,
        // the Character button in the camp
        CharacterButton,
        // on the Character screen: the way to the open quests, the card of the first quest, its Accept button
        QuestsPage,
        OpenQuests,
        QuestCard,
        Accept
    }

    // What the player is looking at.
    public struct QuestIntroView
    {
        // walking in the camp, no window open
        public bool Camp;
        // and that for a moment already, so Mara never talks right on top of something that just closed
        public bool Calm;
        // the Character screen is open, on its Quests page, on the open quests, with the suggested quest picked
        public bool CharacterScreen;
        public bool QuestsPage;
        public bool OpenQuests;
        public bool Picked;
    }

    // The rules of the introduction to the quests after the first real raid, without any UI (HubGuide shows it).
    public static class QuestIntro
    {
        // Out of the tutorial raid leads only one extraction, so a second one is from a real raid. For saves from before
        // the game wrote down the first real raid.
        public static bool RaidDone(bool noted, int extractions) => noted || extractions >= 2;

        // A number from the save file; anything unknown counts as over.
        public static QuestIntroStep Read(int saved) =>
            saved >= 0 && saved < (int)QuestIntroStep.Over ? (QuestIntroStep)saved : QuestIntroStep.Over;

        // Whoever took a quest, now or long ago, knows how it works.
        public static QuestIntroStep Advance(QuestIntroStep step, bool taken) => taken ? QuestIntroStep.Over : step;

        // Nothing before the first real raid, without a quest to take, or while the player does something else.
        public static QuestIntroCue Cue(QuestIntroStep step, bool raidDone, bool hasQuest, QuestIntroView view)
        {
            if (step == QuestIntroStep.Over || !raidDone || !hasQuest)
                return QuestIntroCue.None;
            if (step == QuestIntroStep.Tell)
                return view.Camp && view.Calm ? QuestIntroCue.Tell : QuestIntroCue.None;

            if (view.Camp)
                return QuestIntroCue.CharacterButton;
            if (!view.CharacterScreen)
                return QuestIntroCue.None;
            if (!view.QuestsPage)
                return QuestIntroCue.QuestsPage;
            if (!view.OpenQuests)
                return QuestIntroCue.OpenQuests;
            return view.Picked ? QuestIntroCue.Accept : QuestIntroCue.QuestCard;
        }

        // Whether the player ever took a quest. Story steps and secrets that start by themselves do not count.
        public static bool AnyTaken(QuestBook book)
        {
            if (book == null)
                return false;
            foreach (SavedQuest saved in book.Save.quests)
            {
                QuestDef q = book.Def(saved.id);
                if (q == null || (!q.auto && !q.secret))
                    return true;
            }
            return false;
        }

        // The quest to start with: a trader's quest for the raid, else any quest for the raid, else the first open one.
        // Null when there is none.
        public static QuestDef Suggest(QuestBook book)
        {
            if (book == null)
                return null;
            QuestDef raid = null, any = null;
            foreach (QuestDef q in book.Journal(QuestStatus.Available))
            {
                any ??= q;
                if (!book.HasRaidWork(q))
                    continue;
                if (!q.IsStory)
                    return q;
                raid ??= q;
            }
            return raid ?? any;
        }
    }
}
