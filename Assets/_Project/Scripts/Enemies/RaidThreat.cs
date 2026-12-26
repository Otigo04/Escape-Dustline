using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Raid;
using Dustline.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Enemies
{
    // How dangerous the enemies of a map are. The guns of a raider are the same everywhere, but the armor of the player
    // grows with the maps (up to 60 %): without this the last maps hurt less than the first one. So every map has its own
    // factor on what enemies do to the player, takes a little off the time they aim, and has them shoot a bit faster and lead better.
    // Only what people do: storm, gas, machines and mines hurt as before. Never through a wall, never without the usual
    // warning, and one blow never takes more than MostPerHit of the full health because of it.
    // Neutral in the camp, the tutorial, the cheat arena and in tests. Beginners in Valeria (BeginnerValeria) are eased in.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class RaidThreat
    {
        public readonly struct Level
        {
            // factor on the damage ordinary enemies and bosses do to the player
            public readonly float Damage, Boss;
            // factor on the seconds an enemy takes aim (never under ShortestWindup), and on how fast it shoots and reloads
            public readonly float Windup, Pace;
            // added to the aim lead of everybody who leads at all
            public readonly float Lead;
            // added to the difficulty of a squad's spot when veterans and champions are rolled (SquadTiers)
            public readonly float Elite;

            public Level(float damage, float boss, float windup, float pace, float lead, float elite)
            {
                Damage = damage;
                Boss = boss;
                Windup = windup;
                Pace = pace;
                Lead = lead;
                Elite = elite;
            }
        }

        public static readonly Level Neutral = new Level(1f, 1f, 1f, 1f, 0f, 0f);
        // Valeria for beginners: the first three levels as it was (the Warlord is dangerous enough by himself), then a little more.
        static readonly Level firstRaids = new Level(1f, 1f, 1f, 1f, 0f, 0f);
        static readonly Level beginner = new Level(1.2f, 1.15f, 1f, 1f, 0f, 0f);

        // tuned with tools/combat/threat-sim.js against the armor that fits the map
        static readonly Dictionary<string, Level> maps = new Dictionary<string, Level>
        {
            { "valeria", new Level(1.3f, 1.25f, 0.95f, 1.05f, 0.04f, 0.05f) },
            { "suburbs", new Level(1.35f, 1.35f, 0.93f, 1.08f, 0.06f, 0.05f) },
            { "fields", new Level(1.4f, 1.6f, 0.92f, 1.1f, 0.07f, 0.08f) },
            { "industrial", new Level(1.5f, 1.65f, 0.9f, 1.12f, 0.08f, 0.1f) },
            { "depot", new Level(1.55f, 1.9f, 0.89f, 1.14f, 0.09f, 0.12f) },
            { "quarry", new Level(1.65f, 2f, 0.88f, 1.15f, 0.1f, 0.14f) },
            { "harbor", new Level(1.7f, 2.1f, 0.87f, 1.16f, 0.11f, 0.16f) },
            { "oldtown", new Level(1.75f, 2.2f, 0.86f, 1.17f, 0.12f, 0.18f) },
            { "forest", new Level(1.85f, 2.3f, 0.85f, 1.18f, 0.13f, 0.2f) },
            { "mine", new Level(1.92f, 2.35f, 0.84f, 1.19f, 0.14f, 0.21f) },
            { "checkpoint", new Level(2f, 2.4f, 0.83f, 1.2f, 0.15f, 0.22f) }
        };

        public const float ShortestWindup = 0.3f;
        public const float MostPerHit = 0.7f;

        public static Level Current { get; private set; } = Neutral;
        // of the raid map that is loaded, null everywhere else (camp, arena, tests)
        public static RaidDifficulty? Difficulty { get; private set; }

        static void Enter(string scene)
        {
            Current = Of(scene);
            RaidMap map = Cheats.ArenaSession.Active ? null : RaidMaps.ForScene(scene);
            Difficulty = map != null ? map.Difficulty : (RaidDifficulty?)null;
        }

        public static Level For(string mapId, int playerLevel)
        {
            if (mapId == null || !maps.TryGetValue(mapId, out Level level))
                return Neutral;
            if (BeginnerValeria.AppliesTo(mapId, playerLevel))
                return playerLevel <= BeginnerValeria.LastFirstLevel ? firstRaids : beginner;
            return level;
        }

        // For a scene, right now: neutral in everything that is not a raid map.
        public static Level Of(string scene)
        {
            RaidMap map = RaidMaps.ForScene(scene);
            if (map == null || Cheats.ArenaSession.Active)
                return Neutral;
            GameState state = GameSession.Current;
            return For(map.Id, state != null ? Coop.CoopSession.LevelOf(state) : int.MaxValue);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Hook()
        {
            Current = Neutral;
            Difficulty = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // Play pressed in a raid scene.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void First() => Enter(SceneManager.GetActiveScene().name);

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single)
                Enter(scene.name);
        }

        // What a hit on this body really takes: amount after armor and everything else.
        public static float Raise(in DamageInfo info, Team victim, float amount, float fullHealth)
        {
            if (victim != Team.Player || info.SourceTeam != Team.Enemy)
                return amount;
            RangedEnemy shooter = null;
            bool person = info.Source != null && info.Source.TryGetComponent(out shooter) || info.SourceFaction != Faction.None;
            if (!person)
                return amount;
            bool boss = shooter != null && shooter.Definition != null && shooter.Definition.Rank == EnemyRank.Boss;
            return Raise(amount, boss ? Current.Boss : Current.Damage, fullHealth);
        }

        public static float Raise(float amount, float factor, float fullHealth) =>
            factor <= 1f ? amount : Mathf.Min(amount * factor, Mathf.Max(amount, fullHealth * MostPerHit));

        // Seconds an enemy aims here. The long warnings of bosses are their own and stay as they are.
        public static float Windup(float seconds, EnemyRank rank) =>
            rank == EnemyRank.Boss ? seconds : Mathf.Max(Mathf.Min(seconds, ShortestWindup), seconds * Current.Windup);
    }
}
