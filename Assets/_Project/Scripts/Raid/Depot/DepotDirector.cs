using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Quests;
using Dustline.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // Runs Tungelheim Depot: the trains of the timetable, riding on them, the warnings, the board, the shunter, the
    // turntable and the two events of a raid (DepotEventPlan, see DepotDirector.Events). Creates itself in that scene.
    // Trains stand where the raid clock says. Everything that moves is moved here, before the player and the enemies do.
    [DefaultExecutionOrder(-60)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed partial class DepotDirector : MonoBehaviour
    {
        const float ExpressDamage = 1000f, FreightDamage = 60f, SlowDamage = 40f;
        const float AvoidEvery = 1f;
        // a jump of the clock (cheats), not a slow frame
        const float Jump = 1f;

        static DepotDirector current;
        public static DepotDirector Current => current;

        // an event begins (true) or ends (false) at a place, for the minimap
        public event System.Action<DepotEvent, Vector3, bool> Changed;

        readonly List<DepotTrain> trains = new List<DepotTrain>();
        // the first run of each service that is not on its way yet
        readonly int[] next = new int[3];
        readonly List<Departure> departures = new List<Departure>();
        // every wagon floor one can stand on right now
        internal readonly List<DepotCar> Decks = new List<DepotCar>();
        ExtractionZone[] exits = new ExtractionZone[0];
        ExtractionZone exit415;
        DepotTimetable timetable;
        DepotStock stock;
        TrackWarning warning;
        DepotBoard board;
        DepotShunter shunter;
        DepotTurntable turntable;
        TrainRide ride;
        HazardZone striker;
        EventLoot loot;
        System.Random random;
        int nextShunt;
        float lastNow, nextWrite, nextAvoid;
        bool ready, storeys, leftWith415;

        public DepotTimetable Timetable => timetable;
        public IReadOnlyList<DepotTrain> Trains => trains;
        // the next trains for the HUD, and whether one of them is dangerous right now
        public string HudLine { get; private set; } = "";
        public bool HudAlarm { get; private set; }

        // ---------- life ----------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Create(SceneManager.GetActiveScene());
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Create(scene);

        static void Create(Scene scene)
        {
            RaidMap map = RaidMaps.ForScene(scene.name);
            if (map == null || map.Id != DepotPlan.MapId || Cheats.ArenaSession.Active)
                return;
            if (FindAnyObjectByType<RaidManager>() == null || FindAnyObjectByType<DepotDirector>() != null)
                return;
            var go = new GameObject("Depot Director");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<DepotDirector>();
        }

        // Static, so the quests may still ask when the director is gone.
        static bool OnMovingTrain() => current != null && current.ride != null && current.ride.OnMovingWagon;

        static bool In415() => current != null && current.Aboard415;

        // On the train, or in its exit. Stays true while the raid ends with it.
        bool Aboard415 => leftWith415 || exit415 != null && exit415.PlayerInside || ride != null && ServiceOf(ride.PlayerCar) == DepotService.The415;

        void Awake()
        {
            current = this;
            QuestRaidDirector.OnTrainNow = OnMovingTrain;
            QuestRaidDirector.In415Now = In415;
            ride = gameObject.AddComponent<TrainRide>();
        }

        // wagons and the platform are one meter high: shots lean, feet are where they are
        void OnEnable()
        {
            if (!storeys)
                Storeys.Register();
            storeys = true;
        }

        void OnDisable()
        {
            if (storeys)
                Storeys.Unregister();
            storeys = false;
        }

        void Start()
        {
            // a root of its own: what fades out in front of the camera is grouped by the children of a root
            Transform trainRoot = new GameObject("Depot Trains").transform;
            var hand = new GameObject("Train Striker");
            hand.transform.SetParent(transform, false);
            striker = hand.AddComponent<HazardZone>();

            loot = new EventLoot(transform);
            exits = FindObjectsByType<ExtractionZone>();
            foreach (ExtractionZone exit in exits)
                if (exit.Rule == ExitRule.Train)
                    exit415 = exit;

            int seed = RaidVariants.LastSeed;
            random = new System.Random(seed ^ 0x2B1D);
            RaidClock clock = RaidEscalation.Current != null ? RaidEscalation.Current.Clock : null;
            float duration = clock != null ? clock.Duration : 1080f;
            float stopX = exit415 != null ? Mathf.Clamp(exit415.transform.position.x, -20f, 20f) : 0f;
            timetable = DepotTimetable.Roll(seed, duration + 900f, stopX);

            stock = new DepotStock(trainRoot);
            // before the first own trains are made, they have the same names as wagons of the scene
            shunter = new DepotShunter(trainRoot, stock, striker, seed);
            Prepare();
            warning = new TrackWarning(transform);
            board = new DepotBoard(transform);
            turntable = DepotTurntable.Create(transform, stock, striker);
            PlanEvents(seed, duration);
            Decks.AddRange(shunter.Decks);
            lastNow = RaidEscalation.Elapsed;
            ready = true;
        }

        // Built now, so the first trains do not cost a frame in the middle of a fight.
        void Prepare()
        {
            foreach (string model in new[] { DepotContent.Express, DepotContent.FreightLoco, DepotContent.Loco415, DepotContent.Gondola, DepotContent.BoxcarA, DepotContent.BoxcarB, DepotContent.Tanker, DepotContent.Hopper, DepotContent.Rolling })
                stock.Prepare(model, 1);
            stock.Prepare(DepotContent.ExpressCoach, 3);
            stock.Prepare(DepotContent.Flat, 2);
            stock.Prepare(DepotContent.Coach415, 2);
        }

        void OnDestroy()
        {
            warning?.Destroy();
            board?.Destroy();
            shunter?.Destroy();
            EndEvents();
            if (current != this)
                return;
            current = null;
            HazardParts.Release();
        }

        // ---------- every frame ----------

        void Update()
        {
            RaidManager manager = RaidManager.Instance;
            if (!ready || manager == null || manager.State != RaidState.Running || manager.TutorialRun || manager.Player == null)
                return;

            float now = RaidEscalation.Elapsed, dt = Time.deltaTime;
            if (dt <= 0f)
                return;
            if (now - lastNow > Jump + dt)
                Skip(now, now - lastNow);
            lastNow = now;
            Health player = manager.Player;

            Schedule(now);
            TickEventClock(now);
            foreach (DepotTrain train in trains)
                train.Drive(now);
            while (nextShunt < timetable.Shunts.Count && now >= timetable.Shunts[nextShunt])
            {
                nextShunt++;
                shunter.Begin();
            }
            shunter.Tick(dt, player);
            // the wagons are where they belong now, for every question about what is where
            Physics.SyncTransforms();
            bool moved = ride.Carry(Decks);
            moved |= turntable.Tick(dt, player);
            if (moved)
                Physics.SyncTransforms();

            foreach (DepotTrain train in trains)
                if (train.Moving(now))
                    train.Sweep(striker, player, ride.Hopping);
            TickEvents(now, dt, player);
            ride.Hop(Decks);

            Warn(now, dt, player.transform.position);
            foreach (DepotTrain train in trains)
                Sounds(train, now, player.transform.position);
            if (Leave415(now, manager))
                return;
            if (Time.time >= nextWrite)
            {
                nextWrite = Time.time + 0.5f;
                WriteBoard(now);
            }
            board.Tick(player.transform.position, now);
        }

        // The clock was set forward: trains on their way go on where they are, those that would have come are left out.
        // Only the 4:15 is always where the clock says, its exit is, too.
        void Skip(float now, float by)
        {
            foreach (DepotTrain train in trains)
                if (train.Service != DepotService.The415 || train.Extra)
                    train.Start += by;
            for (int s = 0; s < next.Length; s++)
            {
                IReadOnlyList<DepotRun> runs = timetable.Runs((DepotService)s);
                bool byClock = (DepotService)s == DepotService.The415;
                while (next[s] < runs.Count && (byClock ? runs[next[s]].End < now : runs[next[s]].Enter - DepotTimetable.WarnSeconds < now))
                    next[s]++;
            }
            while (nextShunt < timetable.Shunts.Count && timetable.Shunts[nextShunt] < now)
                nextShunt++;
            SkipEvents(by);
        }

        // ---------- the timetable ----------

        void Schedule(float now)
        {
            for (int s = 0; s < next.Length; s++)
            {
                IReadOnlyList<DepotRun> runs = timetable.Runs((DepotService)s);
                if (next[s] >= runs.Count)
                    continue;
                DepotRun run = runs[next[s]];
                if (now < Mathf.Min(run.Start, run.Enter - DepotTimetable.WarnSeconds))
                    continue;
                next[s]++;
                if (!Cancelled(run))
                    trains.Add(Make(run));
            }

            for (int i = trains.Count - 1; i >= 0; i--)
                if (now > trains[i].End)
                    Remove(i);
        }

        // Another train has the track: one that an event sent, or one the clock was moved for.
        bool Cancelled(DepotRun run)
        {
            foreach (DepotTrain train in trains)
                if (train.Track == run.Track && train.Overlaps(run.Start, run.End))
                    return true;
            return false;
        }

        DepotTrain Make(DepotRun run)
        {
            var train = new DepotTrain
            {
                Service = run.Service, Track = run.Track, Start = run.Start, West = run.West, Motion = run.Motion, Label = DepotDepartures.NameOf(run.Service)
            };
            switch (run.Service)
            {
                case DepotService.Express:
                    train.Damage = ExpressDamage;
                    Couple(train, DepotContent.Express, DepotContent.ExpressCoach, DepotContent.ExpressCoach, DepotContent.ExpressCoach);
                    break;
                case DepotService.The415:
                    train.Damage = SlowDamage;
                    Couple(train, DepotContent.Loco415, DepotContent.Coach415, DepotContent.Coach415);
                    break;
                default:
                    BuildFreight(train, run.Number, run.Crate);
                    break;
            }
            return train;
        }

        // Every freight is as long as DepotTimetable says. The two flat wagons and the gondola can be ridden.
        void BuildFreight(DepotTrain train, int number, bool crate)
        {
            train.Damage = FreightDamage;
            bool even = number % 2 == 0;
            Couple(train, DepotContent.FreightLoco, DepotContent.Flat, DepotContent.Gondola, even ? DepotContent.BoxcarA : DepotContent.BoxcarB,
                DepotContent.Flat, even ? DepotContent.Tanker : DepotContent.Hopper);
            if (crate)
                PutCrate(train.Cars[2], EventLoot.Crate, "Point_Crate", new Vector3(0.45f, 1f, -2.9f));
        }

        // Two guards on a wagon, taken from the far ends of the map (EnemyRange.MakeRoom). They belong to no squad and ride with it; whoever was never met leaves the map again.
        void Man(DepotCar car, string first, string second, float difficulty)
        {
            int room = EnemyRange.MakeRoom(2);
            if (room == 0)
                return;
            car.KeepsCrew = true;
            // the wagon has to be there before somebody can stand on it
            car.Root.gameObject.SetActive(true);
            Physics.SyncTransforms();
            Vector3 up = Vector3.up * (DepotParts.Middle + 0.05f);
            EnemyRoster.Spawn(first, EnemyTiers.Roll(difficulty, random), DepotStock.PointOf(car, "Point_Guard_A", new Vector3(0f, 1f, 3.2f)) + up, Quaternion.Euler(0f, 180f, 0f));
            if (room > 1)
                EnemyRoster.Spawn(second, EnemyTiers.Roll(difficulty, random), DepotStock.PointOf(car, "Point_Guard_B", new Vector3(0f, 1f, -3.2f)) + up, Quaternion.Euler(0f, 180f, 0f));
        }

        void Couple(DepotTrain train, params string[] models)
        {
            foreach (string model in models)
            {
                DepotCar car = stock.Take(model);
                train.Add(car);
                if (car.Deck)
                    Decks.Add(car);
            }
        }

        // A normal container that hangs on the wagon and leaves with it. It stands at a point the model
        // names, or at this place in the space of the wagon.
        void PutCrate(DepotCar car, string id, string point, Vector3 otherwise)
        {
            LootContainer crate = loot.Make(id, DepotStock.PointOf(car, point, otherwise), car.Root.rotation * Quaternion.Euler(0f, 270f, 0f), car.Root);
            if (crate != null)
                car.Cargo.Add(crate.transform);
        }

        void Remove(int index)
        {
            DepotTrain train = trains[index];
            trains.RemoveAt(index);
            foreach (DepotCar car in train.Cars)
            {
                Decks.Remove(car);
                // a gun keeps its damage, the next one is new
                if (car.Model == DepotContent.ArmoredGun)
                    Destroy(car.Root.gameObject);
                else
                    stock.Return(car);
            }
        }

        DepotService? ServiceOf(DepotCar car)
        {
            if (car != null)
                foreach (DepotTrain train in trains)
                    if (!train.Extra && train.Has(car))
                        return train.Service;
            return null;
        }

        // Whoever sits in the 4:15 when it pulls out is gone.
        bool Leave415(float now, RaidManager manager)
        {
            if (manager.Player.IsDead || ServiceOf(ride.PlayerCar) != DepotService.The415)
                return false;
            foreach (DepotTrain train in trains)
                if (train.Has(ride.PlayerCar) && now - train.Start > train.Motion.LeaveTime + 0.25f)
                {
                    leftWith415 = true;
                    manager.Extract();
                    return true;
                }
            return false;
        }

        // ---------- warnings ----------

        void Warn(float now, float dt, Vector3 player)
        {
            float seconds = SignalsDead ? DepotTimetable.BlindWarnSeconds : DepotTimetable.WarnSeconds;
            warning.Clear();
            HudAlarm = false;
            foreach (DepotTrain train in trains)
            {
                train.Announced |= now >= train.Enter - seconds;
                if (!train.Announced)
                    continue;
                bool danger = train.Dangerous(now, seconds);
                warning.Mark(train.Track, danger);
                HudAlarm |= danger && !SignalsDead;
            }
            warning.Tick(SignalsDead, dt, player);

            if (Time.time < nextAvoid)
                return;
            nextAvoid = Time.time + AvoidEvery;
            foreach (DepotTrain train in trains)
                if (warning.IsDangerous(train.Track))
                    ClearTrack(train.Z);
        }

        // Enemies who are not in a fight step off a track that glows. Whoever fights does not look, and players may use that.
        static void ClearTrack(float z)
        {
            var enemies = RangedEnemy.Active;
            for (int i = 0; i < enemies.Count; i++)
            {
                RangedEnemy enemy = enemies[i];
                if (enemy == null || enemy.Mind == null || enemy.IsEngaged || enemy.Health == null || enemy.Health.IsDead)
                    continue;
                Vector3 p = enemy.transform.position;
                if (Mathf.Abs(p.z - z) > 2.6f || !DepotParts.OnGround(enemy.transform))
                    continue;
                enemy.Mind.Alarm(new Vector3(p.x, 0f, z + (p.z < z ? -4f : 4f)));
            }
        }

        static void Sounds(DepotTrain train, float now, Vector3 player)
        {
            float t = now - train.Start;
            var nose = new Vector3(Mathf.Clamp(train.NoseX, -DepotPlan.Half, DepotPlan.Half), 1f, train.Z);
            if (!train.Whistled && now >= train.Enter - 1.5f)
            {
                train.Whistled = true;
                Audio.Sfx.Play("train_horn", new Vector3(Mathf.Clamp(player.x, -DepotPlan.Half, DepotPlan.Half), 1f, train.Z), 0.9f, train.Service == DepotService.Express ? 1.25f : 0.95f);
                NoiseBus.Emit(nose, 30f);
            }
            if (train.Motion.Stops && !train.Braked && t > train.Motion.ArriveTime - 2.5f)
            {
                train.Braked = true;
                Audio.Sfx.Play("train_brake", nose, 0.8f);
            }
            if (train.Motion.Stops && !train.Left && t > train.Motion.LeaveTime)
            {
                train.Left = true;
                Audio.Sfx.Play("train_horn", nose, 0.9f);
                Audio.Sfx.Play("steam_burst", nose, 0.8f);
            }
            // the engine works, beside the player as long as the train passes him
            if (!train.Moving(now) || Time.time < train.NextClack)
                return;
            float speed = Mathf.Max(2f, train.Motion.SpeedAt(t));
            train.NextClack = Time.time + Mathf.Clamp(9f / speed, 0.35f, 2f);
            float back = train.NoseX - train.Dir * train.Motion.Length;
            float x = Mathf.Clamp(player.x, Mathf.Min(train.NoseX, back), Mathf.Max(train.NoseX, back));
            Audio.Sfx.Play("steam_hiss", new Vector3(x, 1f, train.Z), speed > 15f ? 0.8f : 0.35f, speed > 15f ? 1.3f : 0.8f);
        }

        // ---------- the board ----------

        void WriteBoard(float now)
        {
            departures.Clear();
            foreach (DepotTrain train in trains)
                if (now < (train.Motion.Stops ? train.Start + train.Motion.LeaveTime : train.Due))
                    departures.Add(new Departure(train.Label, DepotTimetable.TrackNumber(train.Track), train.Due, train.Service == DepotService.The415 && !train.Extra && train.Standing(now) ? "BOARDING" : ""));
            for (int s = 0; s < next.Length; s++)
            {
                IReadOnlyList<DepotRun> runs = timetable.Runs((DepotService)s);
                for (int i = next[s]; i < runs.Count && i < next[s] + 3; i++)
                    departures.Add(new Departure(DepotDepartures.NameOf(runs[i].Service), DepotTimetable.TrackNumber(runs[i].Track), runs[i].Due, Cancelled(runs[i]) ? "CANCELLED" : ""));
            }
            departures.Sort(ByDue);

            for (int row = 0; row < DepotBoard.Rows; row++)
            {
                if (SignalsDead)
                    board.Row(row, "--:--", "-----------", "--");
                else if (row >= departures.Count)
                    board.Row(row, "", "", "");
                else
                {
                    Departure d = departures[row];
                    bool note = d.Note != "" && Mathf.Repeat(now, 8f) < 4f;
                    board.Row(row, DepotDepartures.BoardTime(d.Due), note ? d.Note : d.Name, Digits[d.Track]);
                }
            }

            departures.RemoveAll(IsCancelled);
            string stalls = turntable.StallLine;
            HudLine = stalls != "" ? "STALLS " + stalls : SignalsDead ? "NO SIGNAL" : DepotDepartures.HudLine(departures, now);
        }

        static readonly string[] Digits = { "", "1", "2", "3" };
        static readonly System.Comparison<Departure> ByDue = (a, b) => a.Due.CompareTo(b.Due);
        // a train without a name stands on the board as an empty line, the HUD keeps quiet about it
        static readonly System.Predicate<Departure> IsCancelled = d => d.Note == "CANCELLED" || d.Name == "";
    }
}
