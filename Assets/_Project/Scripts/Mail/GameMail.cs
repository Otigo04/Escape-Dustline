using System;
using Dustline.Pass;
using Dustline.Save;
using UnityEngine;

namespace Dustline.Mail
{
    // The mailbox of the running game: one Mailbox for the current GameState. Letters come from the mail files in
    // Resources/Mail (welcome letters, news shipped with the app), from cheats, and later from a server or a news file
    // (docs/liveops-konzept.md 3.8). Every source goes through Send, so a letter id arrives only once.
    // A broken file is skipped with a warning, never a crash.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GameMail
    {
        public const string Folder = "Mail";

        static Mailbox box;
        static GameState owner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            box = null;
            owner = null;
        }

        // The mailbox of the running game, or null before a game is loaded.
        public static Mailbox Current
        {
            get
            {
                GameState state = GameSession.Current;
                if (state == null)
                    return null;
                if (owner != state)
                {
                    owner = state;
                    box = For(state);
                    box.Prune();
                    DeliverFiles(box);
                }
                return box;
            }
        }

        public static Mailbox For(GameState state) =>
            new Mailbox(state.MailSave, new GameStateRewards(state), () => UnixSeconds(state.Clock.NowUtc), state.NotifyStatsChanged);

        public static long UnixSeconds(DateTime utc) => (long)(utc - DateTime.UnixEpoch).TotalSeconds;

        // Hands one letter to the current mailbox. False without a game or when the id arrived before.
        public static bool Send(MailMessage letter)
        {
            Mailbox current = Current;
            return current != null && current.Deliver(letter);
        }

        static void DeliverFiles(Mailbox target)
        {
            foreach (TextAsset file in Resources.LoadAll<TextAsset>(Folder))
            {
                MailFile parsed;
                try
                {
                    parsed = JsonUtility.FromJson<MailFile>(file.text);
                }
                catch (ArgumentException e)
                {
                    Debug.LogWarning($"Mail file {file.name} skipped: {e.Message}");
                    continue;
                }
                if (parsed?.mails == null)
                    continue;
                foreach (MailMessage letter in parsed.mails)
                    target.Deliver(letter);
            }
        }
    }
}
