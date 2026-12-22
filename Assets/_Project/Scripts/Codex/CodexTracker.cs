using System;
using Dustline.Economy;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Save;
using UnityEngine;

namespace Dustline.Codex
{
    // The codex of the running game: one CodexBook for the current GameState. The raid reports loot and kills here.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CodexTracker
    {
        // the name of something entered for the first time
        public static event Action<string> NewEntry;

        static CodexCatalog catalog;
        static CodexBook book;
        static GameState owner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            catalog = null;
            book = null;
            owner = null;
            NewEntry = null;
        }

        public static void Found(ItemDefinition item)
        {
            if (item != null)
                Current?.Found(item);
        }

        public static void Defeated(EnemyDefinition enemy)
        {
            if (enemy != null)
                Current?.Defeated(enemy);
        }

        // only while the game runs: an edit mode test of the raid must not load the player's save
        static CodexBook Current => Application.isPlaying ? Of(GameSession.Current) : null;

        // The book of this state, null without one. The first use enters what is owned already.
        public static CodexBook Of(GameState state)
        {
            if (state == null)
                return null;
            if (owner == state)
                return book;

            catalog ??= CodexCatalog.FromGame();
            book = For(state, catalog, name => NewEntry?.Invoke(name));
            // set before the sweep: its change event may ask for the book again
            owner = state;
            book.Sweep(state);
            return book;
        }

        public static CodexBook For(GameState state, CodexCatalog entries, Action<string> newEntry = null) =>
            new CodexBook(entries, state.CodexSave,
                coins => state.Wallet.Add(Currency.Coins, coins),
                title =>
                {
                    // the same list the quest titles are in
                    if (!state.QuestsSave.titles.Contains(title))
                        state.QuestsSave.titles.Add(title);
                },
                state.NotifyStatsChanged, newEntry);
    }
}
