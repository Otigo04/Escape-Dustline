using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // The five events of the depot. Four of them are a train of their own on the raid clock, in the fifth the signals fail.
    public sealed partial class DepotDirector
    {
        const float ArmoredStand = 80f, GhostStand = 50f, FailureSeconds = 60f, MailLies = 45f;
        // the next freight is the one that derails when it comes this soon
        const float NextFreightWithin = 25f;
        static readonly int KindCount = System.Enum.GetValues(typeof(DepotEvent)).Length;

        readonly bool[] running = new bool[KindCount];
        readonly Vector3[] places = new Vector3[KindCount];
        // where one can stand and look at it without being run over ("go there")
        readonly Vector3[] beside = new Vector3[KindCount];
        PlannedDepotEvent[] plan = new PlannedDepotEvent[0];
        float[] due = new float[0];
        DepotTrain armored, ghost, mail, derail;
        ArmoredGun gun;
        DepotWreck wreck;
        MailDrop bags;
        ParticleSystem steam;
        Light ghostLight;
        bool squadsOut;
        // on the raid clock
        float failureEnds, mailEnds, wreckEnds;

        public IReadOnlyList<PlannedDepotEvent> Plan => plan;
        public bool IsRunning(DepotEvent kind) => running[(int)kind];
        // Where it happens, or happened last. Zero: it did not happen yet, or everywhere.
        public Vector3 PlaceOf(DepotEvent kind) => places[(int)kind];
        public Vector3 BesideOf(DepotEvent kind) => beside[(int)kind];
        // board, bells, signals and barriers are dead
        public bool SignalsDead => running[(int)DepotEvent.SignalFailure];

        void PlanEvents(int seed, float duration)
        {
            wreck = new DepotWreck();
            bags = new MailDrop();
            plan = DepotEventPlan.Roll(seed, duration);
            due = new float[plan.Length];
            for (int i = 0; i < plan.Length; i++)
                due[i] = plan[i].At;
        }

        void TickEventClock(float now)
        {
            for (int i = 0; i < plan.Length; i++)
            {
                if (now < due[i])
                    continue;
                due[i] = HazardMath.StartAt(due[i], now, AtExit() || AnyRunning());
                if (now < due[i])
                    continue;
                due[i] = float.PositiveInfinity;
                Force(plan[i].Kind);
            }
        }

        // Their trains were moved with the clock, so what follows them moves as well.
        void SkipEvents(float by)
        {
            failureEnds += by;
            mailEnds += by;
            wreckEnds += by;
        }

        bool AtExit()
        {
            foreach (ExtractionZone exit in exits)
                if (exit != null && exit.PlayerInside)
                    return true;
            return false;
        }

        bool AnyRunning()
        {
            foreach (bool on in running)
                if (on)
                    return true;
            return false;
        }

        // Starts an event now, planned or not (cheats, tests). Does nothing while the same one is running.
        public void Force(DepotEvent kind)
        {
            if (!ready || running[(int)kind])
                return;
            float now = RaidEscalation.Elapsed;
            switch (kind)
            {
                case DepotEvent.ArmoredTrain: StartArmored(now); break;
                case DepotEvent.UnscheduledArrival: StartGhost(now); break;
                case DepotEvent.Derailment: StartDerailment(now); break;
                case DepotEvent.SignalFailure:
                    failureEnds = now + FailureSeconds;
                    Audio.Sfx.PlayFlat("power_down");
                    break;
                default: StartMail(now); break;
            }
            running[(int)kind] = true;
            RaidEscalation.AnnounceEvent(DepotEventPlan.Banner(kind), EventIcons.Of(kind));
            Changed?.Invoke(kind, places[(int)kind], true);
        }

        void End(DepotEvent kind)
        {
            if (!running[(int)kind])
                return;
            running[(int)kind] = false;
            Changed?.Invoke(kind, places[(int)kind], false);
        }

        void Place(DepotEvent kind, Vector3 at, Vector3 stand)
        {
            places[(int)kind] = at;
            beside[(int)kind] = stand;
        }

        // The first moment from which the track is free for this long: after the trains that are announced already. Those
        // of the timetable that would come in between are cancelled (Cancelled).
        float FreeStart(DepotTrack track, TrainMotion motion, float now)
        {
            float start = now + DepotTimetable.WarnSeconds + 0.5f - motion.EnterTime;
            for (int round = 0; round <= trains.Count; round++)
                foreach (DepotTrain train in trains)
                    if (train.Track == track && train.Overlaps(start, start + motion.Duration))
                        start = train.End + 2.1f;
            return start;
        }

        DepotTrain Send(DepotTrack track, bool west, TrainMotion motion, float now, float damage, string label)
        {
            var train = new DepotTrain
            {
                Service = track == DepotTrack.Freight ? DepotService.Freight : track == DepotTrack.Main ? DepotService.Express : DepotService.The415,
                Extra = true, Track = track, West = west, Motion = motion, Start = FreeStart(track, motion, now), Damage = damage, Label = label
            };
            trains.Add(train);
            return train;
        }

        void TickEvents(float now, float dt, Health player)
        {
            if (running[(int)DepotEvent.ArmoredTrain])
                TickArmored(now);
            if (running[(int)DepotEvent.UnscheduledArrival])
                TickGhost(now);
            if (running[(int)DepotEvent.Derailment])
                TickDerailment(now, dt, player);
            if (running[(int)DepotEvent.MailRun])
                TickMail(now, dt);
            if (SignalsDead && now >= failureEnds)
            {
                Audio.Sfx.PlayFlat("power_up");
                End(DepotEvent.SignalFailure);
            }
        }

        // ---------- the armored train ----------

        void StartArmored(float now)
        {
            const float length = 12f + 2f * (10f + DepotTimetable.Coupling);
            // from the east; its middle stops in the middle of the map
            var motion = new TrainMotion(10f, 1.4f, length, TrainMotion.Edge + length * 0.5f, ArmoredStand);
            armored = Send(DepotTrack.Main, true, motion, now, 120f, "ARMORED");
            Couple(armored, DepotContent.ArmoredLoco, DepotContent.ArmoredGun, DepotContent.ArmoredVault);
            gun = ArmoredGun.Create(armored.Cars[1], striker);
            DepotCar vault = armored.Cars[2];
            PutCrate(vault, EventLoot.Weapons, "Point_Loot", new Vector3(-0.3f, 1f, -1.2f));
            PutCrate(vault, EventLoot.Weapons, "Point_Loot_B", new Vector3(-0.35f, 1f, 3.3f));
            Man(armored.Cars[1], EnemyRoster.Rifleman, EnemyRoster.Rifleman, 0.7f);
            squadsOut = false;
            Place(DepotEvent.ArmoredTrain, new Vector3(0f, 0f, DepotPlan.MainZ), new Vector3(-24f, 0f, DepotPlan.MainZ - 8f));
        }

        void TickArmored(float now)
        {
            if (!trains.Contains(armored))
            {
                armored = null;
                gun = null;
                End(DepotEvent.ArmoredTrain);
                return;
            }
            bool standing = armored.Standing(now);
            if (gun != null)
                gun.Active = standing;
            if (!standing || squadsOut)
                return;
            squadsOut = true;
            float z = DepotPlan.MainZ - 4.5f;
            EventSquads.Spawn("Squad (Armored Train)", new[] { EnemyRoster.Rifleman, EnemyRoster.Stormer, EnemyRoster.Raider }, new Vector3(-8f, 0f, z), 0.7f, SquadRoutine.Guard, null);
            EventSquads.Spawn("Squad (Armored Train)", new[] { EnemyRoster.Shotgunner, EnemyRoster.Tank, EnemyRoster.Raider }, new Vector3(11f, 0f, z), 0.7f, SquadRoutine.Guard, null);
        }

        // ---------- the train without a number ----------

        void StartGhost(float now)
        {
            const float length = 12f + 2f * (14f + DepotTimetable.Coupling);
            var motion = new TrainMotion(7f, 1f, length, TrainMotion.Edge + 12f + (length - 12f) * 0.5f, GhostStand);
            // at the platform when the 4:15 leaves room for it, never in its place
            float start = now + DepotTimetable.WarnSeconds + 0.5f - motion.EnterTime;
            bool platform = true;
            foreach (DepotRun run in timetable.Runs(DepotService.The415))
                platform &= run.End + 3f < start || run.Start - 3f > start + motion.Duration;
            DepotTrack track = platform ? DepotTrack.Platform : DepotTrack.Main;
            ghost = Send(track, true, motion, now, SlowDamage, "");
            Couple(ghost, DepotContent.FreightLoco, DepotContent.GhostCoach, DepotContent.GhostCoach);
            // at the end of the aisle, past the ones who sit there
            PutCrate(ghost.Cars[1], EventLoot.Weapons, "Point_Loot", new Vector3(0f, 1f, -5.9f));
            PutCrate(ghost.Cars[2], EventLoot.Weapons, "Point_Loot", new Vector3(0f, 1f, -5.9f));
            DepotLamps.Set(true);
            Audio.Sfx.PlayFlat("power_down", 0.8f, 0.8f);

            FxAssets fx = FxAssets.Load();
            if (fx != null && steam == null)
                steam = AmbientParticles.Create(transform, "Ghost Steam", ghost.Cars[1].Position, 14f, 3f, 0.7f, 2.2f, new Color(0.8f, 0.84f, 0.88f, 0.4f), new Vector3(26f, 0.4f, 4f), fx.smoke, new Vector2(0.2f, -0.6f));
            Steam(true);
            if (ghostLight == null && Profile.GraphicsApplier.Knobs.EffectLights != Profile.EffectLights.None)
            {
                ghostLight = new GameObject("Ghost Light").AddComponent<Light>();
                ghostLight.transform.SetParent(transform, false);
                ghostLight.color = new Color(0.62f, 0.8f, 0.95f);
                ghostLight.range = 9f;
                ghostLight.intensity = 1.6f;
                ghostLight.shadows = LightShadows.None;
            }
            Place(DepotEvent.UnscheduledArrival, new Vector3(0f, 0f, DepotPlan.ZOf(track)),
                platform ? new Vector3(0f, DepotPlan.DeckHeight, 16f) : new Vector3(0f, 0f, DepotPlan.MainZ - 6f));
        }

        void Steam(bool on)
        {
            if (steam == null)
                return;
            ParticleSystem.EmissionModule emission = steam.emission;
            emission.enabled = on;
        }

        void TickGhost(float now)
        {
            bool here = trains.Contains(ghost);
            if (here)
            {
                Vector3 middle = (ghost.Cars[1].Position + ghost.Cars[2].Position) * 0.5f;
                if (steam != null)
                    steam.transform.position = middle + new Vector3(0f, 0.3f, -1.5f);
                if (ghostLight != null)
                    ghostLight.transform.position = middle + Vector3.up * 3f;
                // the lamps come back when it is on its way out
                if (now < ghost.Start + ghost.Motion.LeaveTime + 8f)
                    return;
            }
            DepotLamps.Set(false);
            Steam(false);
            if (ghostLight != null)
                Destroy(ghostLight.gameObject);
            if (here)
                return;
            ghost = null;
            End(DepotEvent.UnscheduledArrival);
        }

        // ---------- the derailment ----------

        void StartDerailment(float now)
        {
            wreck.Clear(stock);
            derail = null;
            bool free = true;
            foreach (DepotTrain train in trains)
            {
                if (train.Track != DepotTrack.Freight)
                    continue;
                free = false;
                if (CanDerail(train, now))
                    derail = train;
            }

            IReadOnlyList<DepotRun> runs = timetable.Runs(DepotService.Freight);
            int index = next[(int)DepotService.Freight];
            if (derail == null && free && index < runs.Count && runs[index].Enter - now < NextFreightWithin)
            {
                next[(int)DepotService.Freight]++;
                derail = Make(runs[index]);
                trains.Add(derail);
            }
            if (derail == null)
            {
                derail = Send(DepotTrack.Freight, false, new TrainMotion(8f, 1f, DepotTimetable.FreightLength), now, FreightDamage, DepotDepartures.NameOf(DepotService.Freight));
                BuildFreight(derail, 0, false);
            }
            Place(DepotEvent.Derailment, DepotWreck.Middle, DepotWreck.Beside);
        }

        // Its last wagons have not reached the place yet, and the warning still fits in.
        static bool CanDerail(DepotTrain train, float now) =>
            train.Cars.Count > DepotWreck.Wagons && train.Start + train.Motion.TimeAt(DepotWreck.WayFor(train)) - now > DepotWreck.WarnSeconds + 0.5f;

        void TickDerailment(float now, float dt, Health player)
        {
            if (derail != null)
            {
                float left = derail.Start + derail.Motion.TimeAt(DepotWreck.WayFor(derail)) - now;
                if (left < DepotWreck.WarnSeconds)
                    wreck.Warn(1f - Mathf.Clamp01(left / DepotWreck.WarnSeconds));
                if (left > 0f)
                    return;
                wreck.Begin(derail, striker, player, Decks);
                derail = null;
            }
            if (wreck.Tipping)
            {
                wreck.Tick(dt, loot);
                wreckEnds = now + DepotWreck.BurnSeconds;
            }
            else if (now >= wreckEnds)
                End(DepotEvent.Derailment);
        }

        // ---------- the mail run ----------

        void StartMail(float now)
        {
            const float length = 16f + 2f * (16f + DepotTimetable.Coupling);
            mail = Send(DepotTrack.Main, random.Next(2) == 0, new TrainMotion(DepotTimetable.ExpressSpeed, 1f, length), now, ExpressDamage, "MAIL");
            Couple(mail, DepotContent.Express, DepotContent.ExpressCoach, DepotContent.ExpressCoach);
            bags.Plan(random);
            mailEnds = mail.End + MailLies;
            Place(DepotEvent.MailRun, bags.Middle, bags.Middle + new Vector3(-2f, 0f, -2.5f));
        }

        void TickMail(float now, float dt)
        {
            if (mail != null && mail.Announced)
            {
                float warned = Mathf.Clamp01(1f - (mail.Enter - now) / DepotTimetable.WarnSeconds);
                // out of the middle of the first coach
                float x = now < mail.Start ? -mail.Dir * TrainMotion.Edge : mail.NoseX - mail.Dir * mail.OffsetOf(1);
                bags.Tick(dt, warned, x, mail.Dir, loot, stock);
                if (bags.Done)
                    mail = null;
            }
            if (now >= mailEnds)
                End(DepotEvent.MailRun);
        }

        // ---------- the end of the raid ----------

        void EndEvents()
        {
            wreck?.Destroy();
            bags?.Destroy();
            DepotLamps.Forget();
        }
    }
}
