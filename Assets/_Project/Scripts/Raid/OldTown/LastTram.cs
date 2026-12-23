using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Loot;
using Dustline.Player;
using UnityEngine;

namespace Dustline.Raid
{
    // When the last tram is where: it waits for its bell, comes in fast, brakes evenly, stands, and leaves the same way.
    // Seconds and meters along its course.
    public static class TramMotion
    {
        public const float WarnSeconds = 6f, StandSeconds = 20f;
        public const float Speed = 9f, BrakeWay = 14f;
        const float BrakeSeconds = 2f * BrakeWay / Speed;

        public static float ArriveTime(float stop) => WarnSeconds + (stop - BrakeWay) / Speed + BrakeSeconds;
        public static float LeaveTime(float stop) => ArriveTime(stop) + StandSeconds;
        public static float Seconds(float stop, float length) => LeaveTime(stop) + BrakeSeconds + (length - stop - BrakeWay) / Speed;
        public static bool Stands(float t, float stop) => t >= ArriveTime(stop) && t <= LeaveTime(stop);

        public static float At(float t, float stop)
        {
            float arrive = ArriveTime(stop), leave = LeaveTime(stop);
            if (t <= WarnSeconds)
                return 0f;
            if (t < arrive - BrakeSeconds)
                return (t - WarnSeconds) * Speed;
            if (t < arrive)
            {
                float left = (arrive - t) / BrakeSeconds;
                return stop - BrakeWay * left * left;
            }
            if (t <= leave)
                return stop;
            float gone = (t - leave) / BrakeSeconds;
            return gone < 1f ? stop + BrakeWay * gone * gone : stop + BrakeWay + (t - leave - BrakeSeconds) * Speed;
        }
    }

    // The last tram is running: a lit tram comes down the tram street, stands at the market for a while and goes on to the
    // west. Run in at its open side (north) and one is on board: loot there, shoot from there, ride along. What stands before
    // it is flattened. At the end of the street everybody has to get off, what is still on it is gone.
    // Tick runs before the player moves: whoever is on board is moved along first.
    public sealed class LastTram
    {
        public const float HalfLength = 7f, HalfWidth = 1.3f;
        // where everybody gets off
        public const float LastStopX = -66f;
        const float LaneAhead = 30f, BellEvery = 3.5f, CargoEvery = 0.25f;
        const float PlainFloor = 0.5f, WallHeight = 1.15f;
        // from this height on it takes a hop to get on
        const float StepUp = 0.25f, HopReach = 0.9f, HopInside = 0.6f, HopSeconds = 0.34f, HopHeight = 0.45f, HopSpeedMost = 4f;
        static readonly float[] LootAt = { -4.4f, 0f, 4.4f };

        readonly Transform parent;
        readonly StreetCourse course = new StreetCourse(OldTownLayout.TramCourse, 0f, HalfLength, HalfWidth);
        readonly StreetRoller roller;
        readonly StreetLane lane;
        readonly float stop;
        readonly List<Renderer> roof = new List<Renderer>();
        Transform tram;
        PlayerController player;
        Health playerHealth;
        float t, s, floor, nextBell, nextRoll, nextCargo;
        bool braked, lastStop, roofOff;
        bool hopping;
        float hopTime;
        Vector3 hopFrom, hopTo;

        public bool Running { get; private set; }
        public Vector3 Place { get; private set; }
        // the player is on board
        public bool Riding { get; private set; }
        // he was, while it rolled: counts for the whole raid
        public bool Rode { get; private set; }
        public bool Stands => Running && TramMotion.Stands(t, stop);
        public float LeavesIn => Mathf.Max(0f, TramMotion.LeaveTime(stop) - t);
        public static Vector3 Beside => OldTownLayout.TramStop + new Vector3(0f, 0f, 4.5f);

        public LastTram(Transform parent)
        {
            this.parent = parent;
            roller = new StreetRoller(parent, "Last Tram", course);
            lane = new StreetLane(parent, "Tram Lane", course);
            stop = course.Nearest(OldTownLayout.TramStop);
        }

        public void Begin(EventLoot loot)
        {
            Remove();
            t = s = 0f;
            nextBell = nextRoll = 0f;
            braked = lastStop = false;
            roller.Forget();
            Build(course.Point(0f));
            for (int i = 0; i < LootAt.Length; i++)
                loot.Make(i == 1 ? EventLoot.Weapons : EventLoot.Crate, tram.TransformPoint(new Vector3(HalfWidth - 0.5f, floor, LootAt[i])), tram.rotation * Quaternion.Euler(0f, 90f, 0f), tram);
            Place = OldTownLayout.TramStop;
            Running = true;
            OldTownSounds.PlayFlat("tram_bell", 0.7f);
        }

        // Its own plain boxes carry and stop the bodies, whatever the model looks like. The open side is -x of the model.
        void Build(Vector3 at)
        {
            tram = QuarryModels.Empty("Last Tram", parent, at, OldTownLayout.TramYaw);
            Transform model = OldTownModels.Make(OldTownContent.Tram, tram, at, OldTownLayout.TramYaw);
            floor = PlainFloor;
            roof.Clear();
            roofOff = false;
            if (model != null)
            {
                Transform ground = HazardParts.Find(model, "Floor");
                Renderer top = ground != null ? ground.GetComponentInChildren<Renderer>(true) : null;
                if (top != null)
                    floor = Mathf.Clamp(top.bounds.max.y - at.y, 0.05f, 1.2f);
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                    if (r.enabled && r.name.StartsWith("Roof", System.StringComparison.Ordinal))
                        roof.Add(r);
            }
            else
            {
                HazardParts.Box(tram, "Deck", new Vector3(0f, floor * 0.5f + 0.08f, 0f), new Vector3(HalfWidth * 2f, floor - 0.16f, HalfLength * 2f), OldTownModels.Iron);
                HazardParts.Box(tram, "Side", new Vector3(HalfWidth - 0.06f, floor + 0.6f, 0f), new Vector3(0.12f, 1.2f, HalfLength * 2f), OldTownModels.TramRed);
                foreach (float end in new[] { -1f, 1f })
                    HazardParts.Box(tram, "End", new Vector3(0f, floor + 0.6f, end * (HalfLength - 0.06f)), new Vector3(HalfWidth * 2f, 1.2f, 0.12f), OldTownModels.Cream);
                HazardParts.Box(tram, "Lamp", new Vector3(0f, floor + 0.7f, -HalfLength - 0.04f), new Vector3(0.5f, 0.35f, 0.06f), OldTownModels.Window, true);
                roof.Add(HazardParts.Box(tram, "Roof", new Vector3(0f, 3.2f, 0f), new Vector3(HalfWidth * 2f, 0.16f, HalfLength * 2f), OldTownModels.Cream));
            }
            var body = tram.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            Wall(new Vector3(0f, floor * 0.5f, 0f), new Vector3(HalfWidth * 2f, floor, HalfLength * 2f));
            // low enough to shoot over
            Wall(new Vector3(HalfWidth - 0.05f, floor + WallHeight * 0.5f, 0f), new Vector3(0.1f, WallHeight, HalfLength * 2f));
            foreach (float end in new[] { -1f, 1f })
                Wall(new Vector3(0f, floor + WallHeight * 0.5f, end * (HalfLength - 0.1f)), new Vector3(HalfWidth * 2f, WallHeight, 0.2f));
            if (Profile.GraphicsApplier.Knobs.EffectLights != Profile.EffectLights.None)
                ForestModels.Lamp(tram, "Tram Light", at + Vector3.up * 2.4f, OldTownModels.Window, 11f, 4f);
        }

        void Wall(Vector3 center, Vector3 size)
        {
            var box = tram.gameObject.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        // Over the floor of a tram whose middle is here? It runs along x.
        public static bool Aboard(Vector3 tram, float floor, Vector3 body, float feet, float slack = 0.1f) =>
            Mathf.Abs(body.x - tram.x) <= HalfLength + slack && Mathf.Abs(body.z - tram.z) <= HalfWidth + slack && feet > tram.y + floor - 0.35f && feet < tram.y + floor + 0.7f;

        // ---------- every frame ----------

        // True when bodies or colliders were moved.
        public bool Tick(float dt)
        {
            if (!Running)
                return false;
            FindPlayer();
            t += dt;
            float before = s;
            s = Mathf.Min(course.Length, TramMotion.At(t, stop));
            float speed = dt > 0f ? (s - before) / dt : 0f;
            Vector3 way = course.Way(Mathf.Clamp(s, 1f, course.Length - 1f));
            Vector3 old = tram.position, at = course.Point(s);
            tram.position = at;
            // the marker waits at the stop until it has left
            Place = t < TramMotion.LeaveTime(stop) ? OldTownLayout.TramStop : at;
            Carry(old, at - old);

            bool comes = t < TramMotion.ArriveTime(stop);
            if (t < TramMotion.ArriveTime(stop) - 1f || t > TramMotion.LeaveTime(stop) - 2f)
            {
                float to = s + HalfLength + LaneAhead;
                lane.Show(s + HalfLength * 0.8f, comes ? Mathf.Min(stop + HalfLength, to) : to);
                if (Time.time >= nextBell)
                {
                    nextBell = Time.time + BellEvery;
                    OldTownSounds.Play("tram_bell", at + Vector3.up * 2f, 0.9f);
                }
            }
            else
                lane.Hide();
            if (speed > 0f)
            {
                roller.Hit(at, way, Riding ? playerHealth : null);
                if (Time.time >= nextRoll)
                {
                    nextRoll = Time.time + 1.2f;
                    OldTownSounds.Play("tram_run", at, Mathf.Clamp01(speed / TramMotion.Speed));
                }
            }
            if (!braked && s > stop - TramMotion.BrakeWay)
            {
                braked = true;
                OldTownSounds.Play("tram_brake", at);
            }
            if (!lastStop && Time.time >= nextCargo)
            {
                nextCargo = Time.time + CargoEvery;
                LoadCargo(at);
            }
            if (!lastStop && at.x <= LastStopX)
            {
                lastStop = true;
                EverybodyOff(at);
            }
            if (s >= course.Length)
                Remove();
            else if (!hopping && !lastStop && speed < HopSpeedMost)
                TryHop(at);
            return true;
        }

        void FindPlayer()
        {
            if (player != null || RaidManager.Instance == null || RaidManager.Instance.Player == null)
                return;
            playerHealth = RaidManager.Instance.Player;
            playerHealth.TryGetComponent(out player);
        }

        void Carry(Vector3 from, Vector3 by)
        {
            bool riding = false;
            var bodies = Health.Active;
            for (int i = 0; i < bodies.Count; i++)
            {
                Health body = bodies[i];
                if (body == null || body.IsDead || hopping && body == playerHealth || !Aboard(from, floor, body.transform.position, DepotParts.Feet(body.transform)))
                    continue;
                body.transform.position += by;
                riding |= body == playerHealth;
            }
            Riding = riding || hopping;
            Rode |= riding && by.sqrMagnitude > 0f;
            if (roofOff == Riding)
                return;
            roofOff = Riding;
            foreach (Renderer r in roof)
                if (r != null)
                    r.enabled = !roofOff;
        }

        // What somebody drops on board rides along.
        void LoadCargo(Vector3 at)
        {
            foreach (LootPickup pickup in LootPickup.Active)
                Load(pickup.transform, at);
            foreach (LootContainer container in LootContainer.Active)
                if (container.IsCorpse)
                    Load(container.transform, at);
        }

        void Load(Transform thing, Vector3 at)
        {
            if (thing.parent != tram && Aboard(at, floor, thing.position, thing.position.y - 0.4f, 0f))
                thing.SetParent(tram, true);
        }

        // The player and what was dropped are put down beside the track. Only the tram's own crates leave with it.
        void EverybodyOff(Vector3 at)
        {
            var bodies = Health.Active;
            for (int i = 0; i < bodies.Count; i++)
                if (bodies[i] != null && !bodies[i].IsDead && Aboard(at, floor, bodies[i].transform.position, DepotParts.Feet(bodies[i].transform)))
                    QuarryModels.PutDown(bodies[i].transform, BesideTrack(bodies[i].transform.position));
            hopping = false;
            for (int i = tram.childCount - 1; i >= 0; i--)
            {
                Transform thing = tram.GetChild(i);
                bool pickup = thing.TryGetComponent(out LootPickup _);
                if (!pickup && (!thing.TryGetComponent(out LootContainer container) || !container.IsCorpse))
                    continue;
                float over = Mathf.Max(0f, thing.position.y - at.y - floor);
                thing.SetParent(null, true);
                thing.position = BesideTrack(thing.position) + Vector3.up * over;
            }
        }

        static Vector3 BesideTrack(Vector3 from)
        {
            var to = new Vector3(from.x, 0f, OldTownLayout.TramNorthZ + HalfWidth + 1.2f);
            return QuarryModels.Stand(to, 3f, out Vector3 ground) ? ground : to;
        }

        // ---------- getting on ----------

        // How far from the open side somebody is, when he may hop on from here. Negative: not from here.
        public static float HopGap(Vector3 tram, Vector3 body)
        {
            float gap = body.z - tram.z - HalfWidth;
            return Mathf.Abs(body.x - tram.x) > HalfLength - 0.8f || gap > HopReach || gap < 0f ? -1f : gap;
        }

        void TryHop(Vector3 at)
        {
            // not while a cable, a jump or a stair has him (OldTownPaths)
            if (floor <= StepUp || player == null || playerHealth.IsDead || Riding || OldTownPaths.Travelling)
                return;
            Vector3 way = player.MoveDirection, p = player.transform.position;
            // towards the tram
            if (way.sqrMagnitude < 0.25f || way.z > -0.5f * way.magnitude || HopGap(at, p) < 0f || Mathf.Abs(DepotParts.Feet(player.transform) - at.y) > 0.4f)
                return;
            hopping = true;
            hopTime = 0f;
            hopFrom = p - at;
            hopTo = new Vector3(Mathf.Clamp(p.x - at.x, -HalfLength + 0.8f, HalfLength - 0.8f), floor + DepotParts.Middle * player.transform.lossyScale.y + 0.03f, HalfWidth - HopInside);
            Audio.Sfx.Play(Audio.FootstepTracker.StepId(Audio.Surface.Wood, true), p);
        }

        // After everybody moved and before the camera looks: the hop decides where the player is.
        public void Late(float dt)
        {
            if (!hopping)
                return;
            if (!Running || player == null || playerHealth.IsDead)
            {
                hopping = false;
                return;
            }
            hopTime += dt;
            float u = Mathf.Clamp01(hopTime / HopSeconds);
            Vector3 p = tram.position + Vector3.Lerp(hopFrom, hopTo, u);
            p.y += HopHeight * 4f * u * (1f - u);
            DepotParts.Move(player.transform, p);
            hopping = u < 1f;
        }

        // ---------- the end ----------

        void Remove()
        {
            Running = Riding = hopping = roofOff = false;
            lane.Hide();
            if (tram != null)
                Object.Destroy(tram.gameObject);
            tram = null;
        }

        // the raid is over: it stands where it is
        public void Stop()
        {
            lane.Hide();
            hopping = false;
        }

        public void Destroy() => lane.Destroy();
    }

    // The tram of the call-in exit in the tunnel: comes in while somebody waits for it and backs out when he leaves. Only a
    // picture without colliders: the exit alone decides, and the player stays where he stands.
    public sealed class LastLine
    {
        const float FromX = -78f, Gap = 1f;

        readonly ExtractionZone exit;
        readonly Transform tram;
        readonly float toX;
        float u, nextBell;

        public LastLine(Transform parent, ExtractionZone exit)
        {
            this.exit = exit;
            if (exit == null)
                return;
            toX = StopX(exit.transform.position.x, exit.Radius);
            var from = new Vector3(FromX, 0f, OldTownPlan.TunnelTrackZ);
            float yaw = OldTownModels.YawTo(Vector3.right);
            tram = OldTownModels.Make(OldTownContent.Tram, parent, from, yaw);
            if (tram == null)
            {
                tram = QuarryModels.Empty("Last Line Tram", parent, from, yaw);
                HazardParts.Box(tram, "Body", new Vector3(0f, 1.7f, 0f), new Vector3(2.6f, 2.8f, 14f), OldTownModels.TramRed);
                HazardParts.Box(tram, "Windows", new Vector3(0f, 2.3f, 0f), new Vector3(2.66f, 0.8f, 12.6f), OldTownModels.Window, true);
                HazardParts.Box(tram, "Lamp", new Vector3(0f, 1.2f, -7.05f), new Vector3(0.6f, 0.4f, 0.1f), OldTownModels.Window, true);
            }
            tram.gameObject.SetActive(false);
        }

        public bool Called => exit != null && exit.PlayerInside && exit.IsOpen;

        // Stops before whoever waits in the circle.
        public static float StopX(float exitX, float radius) => exitX - radius - Gap - LastTram.HalfLength;

        public void Tick(float dt)
        {
            if (tram == null)
                return;
            bool called = Called;
            if (called && Time.time >= nextBell)
            {
                nextBell = Time.time + 3f;
                OldTownSounds.Play("tram_bell", exit.transform.position, 0.8f);
                OldTownSounds.Play("tram_run", exit.transform.position, 0.8f);
            }
            // there a little before the time is up
            u = Mathf.MoveTowards(u, called ? 1f : 0f, dt / Mathf.Max(1f, exit.HoldSeconds * 0.85f));
            if (tram.gameObject.activeSelf != u > 0f)
                tram.gameObject.SetActive(u > 0f);
            if (u <= 0f)
                return;
            float x = Mathf.Lerp(FromX, toX, 1f - (1f - u) * (1f - u));
            tram.position = new Vector3(x, 0f, OldTownPlan.TunnelTrackZ);
        }
    }
}
