using System;
using Dustline.Raid;
using Dustline.Save;
using UnityEngine;

namespace Dustline.Coop
{
    // What everybody needs to build the same raid: the host sends it, nobody rolls anything of their own.
    [Serializable]
    public sealed class CoopStart
    {
        public string map = "";
        public int seed;
        public bool night;
        // of the host: some maps go easy on beginners
        public int level = 1;
    }

    // The group this player is in, from the invitation to the end of the raid. Lives across the scenes.
    // Alone (Raid is null) nothing in the game behaves differently.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CoopSession
    {
        public static ICoopLine Line { get; private set; }
        public static CoopOutbox Outbox { get; private set; } = new CoopOutbox();
        // the raid everybody plays together, null alone and in the camp
        public static CoopStart Raid { get; private set; }

        public static CoopRoster Roster => Line?.Roster;
        public static bool InGroup => Line != null && !Line.Closed;
        // stays known when the line is gone: a guest does not become the host by that
        public static int Me => Roster != null ? Roster.you : lastSeat;
        public static bool IsHost => Me == 0;
        public static bool InRaid => Raid != null;

        // the seats changed, the group came or went
        public static event Action Changed;
        // over for good, with the reason of the line
        public static event Action<string> Over;
        // seat, kind, content
        public static event Action<int, CoopKind, CoopReader> Heard;

        static int lastSeat;
        static readonly CoopWriter writer = new CoopWriter();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Line?.Leave();
            Line = null;
            Outbox = new CoopOutbox();
            Raid = null;
            lastSeat = 0;
            Changed = null;
            Over = null;
            Heard = null;
        }

        // Maps are opened for co-op one by one, this is where the invitations go to.
        public const string FirstMap = "valeria";
        // a reason of Over: this player has nothing to fight with
        public const string NoWeapon = "NO_WEAPON";

        // A game in the background would stand still, and the others with it.
        static void KeepRunning(bool on)
        {
            if (!Application.isEditor)
                Application.runInBackground = on;
        }

        // The level the world is built for.
        public static int LevelOf(GameState state) => Raid != null ? Raid.level : state != null ? state.Profile.Level : 1;

        public static void Enter(ICoopLine line)
        {
            Leave();
            lastSeat = 0;
            Line = line;
            KeepRunning(true);
            Outbox.Clear();
            line.RosterChanged += _ => Changed?.Invoke();
            line.Received += OnReceived;
            line.Ended += OnEnded;
            CoopPump.Wake();
            Changed?.Invoke();
        }

        public static void Leave()
        {
            if (Line == null)
                return;
            lastSeat = Me;
            ICoopLine old = Line;
            Line = null;
            KeepRunning(false);
            Outbox.Clear();
            old.Received -= OnReceived;
            old.Ended -= OnEnded;
            old.Leave();
            Changed?.Invoke();
        }

        internal static void Tick(float now)
        {
            if (Line == null)
                return;
            Line.Tick(now);
            if (Line != null)
                Outbox.Flush(Line, now);
        }

        static void OnReceived(int from, int op, byte[] data)
        {
            if (op != CoopOp.Bundle || from == Me)
                return;
            try
            {
                CoopOutbox.Read(data, (kind, reader) =>
                {
                    if (kind == CoopKind.Start)
                    {
                        if (from == 0 && Raid == null)
                            Go(JsonUtility.FromJson<CoopStart>(reader.Text()));
                    }
                    else
                        Heard?.Invoke(from, kind, reader);
                });
            }
            catch (FormatException e)
            {
                Debug.LogWarning($"[Coop] bad message from seat {from}: {e.Message}");
            }
        }

        static void OnEnded(string reason)
        {
            Debug.Log($"[Coop] over: {reason}");
            lastSeat = Me;
            Line = null;
            KeepRunning(false);
            Outbox.Clear();
            Over?.Invoke(reason);
            Changed?.Invoke();
        }

        // The host has everybody together. False: this player is not the host, or the map is not ready for co-op.
        public static bool Begin(RaidMap map, RaidTime time, GameState state)
        {
            if (!InGroup || !IsHost || Raid != null || map == null || !CanPlay(map))
                return false;
            var start = new CoopStart { map = map.Id, seed = Guid.NewGuid().GetHashCode() | 1, night = time == RaidTime.Night, level = state.Profile.Level };
            Line.Send(CoopOp.Begin, CoopOp.Others, Array.Empty<byte>(), 0);
            Outbox.Add(CoopOp.Others, CoopKind.Start, writer.Clear().Text(JsonUtility.ToJson(start)));
            Go(start);
            return true;
        }

        // Maps are opened for co-op one by one: what an event of a map does has to happen for everybody.
        public static bool CanPlay(RaidMap map) => map.Id == FirstMap;

        static void Go(CoopStart start)
        {
            RaidMap map = Array.Find(RaidMaps.All, m => m.Id == start.map);
            if (map == null || !CanPlay(map))
            {
                Leave();
                return;
            }
            if (GameSession.Current?.Equipment.Weapon == null)
            {
                Leave();
                Over?.Invoke(NoWeapon);
                return;
            }
            Raid = start;
            RaidVariants.ForcedSeed = start.seed;
            RaidTimeChoice.Current = start.night ? RaidTime.Night : RaidTime.Day;
            Contract.Take(null);
            WantedBoss.Take(null, 0);
            UI.LoadingScreen.Load(map.Scene);
        }

        // This player is through with the raid and goes home.
        public static void EndRaid()
        {
            if (Raid == null)
                return;
            Raid = null;
            RaidVariants.ForcedSeed = null;
            Leave();
            lastSeat = 0;
        }
    }

    // Keeps the line running, also while a scene loads.
    sealed class CoopPump : MonoBehaviour
    {
        static CoopPump instance;

        internal static void Wake()
        {
            if (instance != null || !Application.isPlaying)
                return;
            var go = new GameObject("Coop");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<CoopPump>();
        }

        void Update() => CoopSession.Tick(Time.realtimeSinceStartup);

        void OnApplicationQuit() => CoopSession.Leave();
    }
}
