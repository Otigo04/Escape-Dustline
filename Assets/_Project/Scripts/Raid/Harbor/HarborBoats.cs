using System;
using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Player;
using UnityEngine;
using WarnMark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // The two boats of the basin and their landings: who may get in where, where the empty ones lie, and the one that comes
    // by itself for somebody who stands on the casino without a boat. Run by HarborPaths.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class HarborBoats
    {
        const float BoardSeconds = 0.6f, BoardRadius = 1.5f, LeaveFirst = 2.4f, StandsStill = 0.15f;
        // an empty boat lies still within this of its place, and is pulled there from this near
        const float Lies = 0.6f, PullFrom = 2.6f, PullSpeed = 1.6f, PullTurn = 70f;
        // somebody comes in: the empty boat makes room
        const float RoomFrom = 17f;
        const float CallSeconds = 1.5f, SignEvery = 1.2f;
        static readonly int Casino = Array.FindIndex(HarborPlan.Landings, l => l.Id == "barge");

        static HarborBoats current;

        // The player sits in a boat right now.
        public static bool Riding => current != null && current.ride != null && current.ride.Steers;
        // Where his boat is, on the water. Without one: where he was last in one, or zero.
        public static Vector3 Position { get; private set; }
        // He got out here (id of a HarborPlan.Landing).
        public static event Action<string> Landed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            current = null;
            Position = Vector3.zero;
            Landed = null;
        }

        // Something of an event floats here: no boat drives through it. Move it by changing its Center.
        public static void AddObstacle(BoatObstacle thing) => current?.Water.Add(thing);

        public static void RemoveObstacle(BoatObstacle thing) => current?.Water.Remove(thing);

        readonly Transform[] marks;
        readonly List<HarborBoat> boats = new List<HarborBoat>();
        readonly HoldSpot[] spots;
        readonly WarnMark sign;
        BoatRide ride;
        // he has just got out here
        int mustLeave = -1;
        float called, nextSign;

        public BoatWaters Water { get; } = new BoatWaters();
        public IReadOnlyList<HarborBoat> Boats => boats;

        internal HarborBoats(Transform parent)
        {
            current = this;
            Position = Vector3.zero;
            spots = new HoldSpot[HarborPlan.Landings.Length];
            marks = new Transform[spots.Length];
            for (int i = 0; i < spots.Length; i++)
            {
                HarborPlan.Landing landing = HarborPlan.Landings[i];
                marks[i] = QuarryModels.Empty("Landing " + landing.Id, parent, landing.Land);
                spots[i] = new HoldSpot(marks[i], landing.Land, BoardRadius, BoardSeconds, "TAKE THE BOAT");
            }
            foreach (string id in HarborPlan.BoatsAt)
                boats.Add(HarborBoat.Create(parent, Mathf.Max(0, Array.FindIndex(HarborPlan.Landings, l => l.Id == id))));
            sign = WarnMark.Disc(HarborModels.Green);
        }

        internal void Close()
        {
            sign.Destroy();
            if (current == this)
                current = null;
        }

        // Every frame. The player gets in: the way he goes now, else null.
        internal BoatRide Tick(float dt, Health player, Vector3 feet, bool free)
        {
            if (ride != null)
                Position = ride.Boat.transform.position;
            foreach (HarborBoat boat in boats)
                if (!boat.Ridden)
                    Idle(dt, boat);
            Sign();
            if (mustLeave >= 0 && FlatFar(feet, HarborPlan.Landings[mustLeave].Land) > LeaveFirst)
                mustLeave = -1;
            Call(dt, feet, free);

            bool stands = free && player.TryGetComponent(out PlayerController walks) && walks.MoveDirection.sqrMagnitude < StandsStill * StandsStill;
            BoatRide begun = null;
            for (int i = 0; i < spots.Length; i++)
            {
                HarborBoat here = ride == null && free && i != mustLeave ? Lying(i) : null;
                // who only runs through does not get in
                if (spots[i].Tick(stands ? dt : 0f, player, here != null) && here != null && begun == null)
                    begun = Board(here, i, feet);
            }
            return begun;
        }

        BoatRide Board(HarborBoat boat, int landing, Vector3 feet)
        {
            ride = new BoatRide(this, boat, landing, feet);
            boat.Ridden = true;
            boat.Second = false;
            boat.Pilot = null;
            nextSign = 0f;
            return ride;
        }

        HarborBoat Lying(int landing)
        {
            Vector2 berth = BoatMooring.Flat(HarborPlan.Landings[landing].Water);
            foreach (HarborBoat boat in boats)
                if (!boat.Ridden && boat.Home == landing && (boat.Drive.Position - berth).magnitude < Lies)
                    return boat;
            return null;
        }

        // ---------- called by the ride ----------

        internal void Arrived(int landing)
        {
            mustLeave = landing;
            Landed?.Invoke(HarborPlan.Landings[landing].Id);
        }

        // He is out, wherever. The boat finds its way to a landing.
        internal void Leave(BoatRide from, int landing)
        {
            if (ride != from)
                return;
            ride = null;
            HarborBoat boat = from.Boat;
            if (boat == null)
                return;
            boat.Ridden = false;
            boat.Pilot = null;
            boat.Home = landing >= 0 ? landing : BoatMooring.Near(boat.Drive.Position, 1000f);
            boat.Second = false;
            foreach (HarborBoat other in boats)
                if (other != boat && other.Home == boat.Home)
                    other.Second = true;
        }

        // ---------- empty boats ----------

        void Idle(float dt, HarborBoat boat)
        {
            Vector2 berth = BoatMooring.Flat(HarborPlan.Landings[boat.Home].Water);
            if (boat.Second && !boats.Exists(b => b != boat && !b.Ridden && b.Home == boat.Home && !b.Second))
                boat.Second = false;
            bool aside = boat.Second || ride != null && ride.Boat != boat && (ride.Boat.Drive.Position - berth).magnitude < RoomFrom;
            Vector2 place = aside ? BoatBerth.Beside(boat.Home, Water) : berth;
            BoatDrive drive = boat.Drive;
            float far = (place - drive.Position).magnitude;
            bool runs = false;
            if (!Water.Free(place) || !Water.Free(drive.Position))
            {
                // something large lies there: it waits outside
                boat.Pilot = null;
                drive.Tick(dt, Vector2.zero, Water);
            }
            else if (far > PullFrom)
            {
                if (boat.Pilot == null || (boat.Pilot.Goal - place).sqrMagnitude > 1f)
                    boat.Pilot = new BoatPilot(Water, drive.Position, place);
                runs = true;
                if (boat.Pilot.Tick(dt, drive, Water))
                    Pull(dt, boat, place);
            }
            else
            {
                boat.Pilot = null;
                Pull(dt, boat, place);
            }
            boat.Show(dt, runs);
        }

        static void Pull(float dt, HarborBoat boat, Vector2 place)
        {
            BoatDrive drive = boat.Drive;
            drive.Put(Vector2.MoveTowards(drive.Position, place, PullSpeed * dt), Mathf.MoveTowardsAngle(drive.Yaw, BoatBerth.Yaw(boat.Home, drive.Yaw), PullTurn * dt));
        }

        // Nobody is left behind on the casino: it can only be reached over the water.
        void Call(float dt, Vector3 feet, bool free)
        {
            bool stuck = free && ride == null && feet.y < 2f && HarborPlan.Barge.Contains(BoatMooring.Flat(feet)) && !boats.Exists(b => b.Home == Casino);
            called = stuck ? called + dt : 0f;
            if (called < CallSeconds)
                return;
            called = 0f;
            HarborBoat best = null;
            Vector2 at = BoatMooring.Flat(HarborPlan.Landings[Casino].Water);
            foreach (HarborBoat boat in boats)
                if (best == null || (boat.Drive.Position - at).sqrMagnitude < (best.Drive.Position - at).sqrMagnitude)
                    best = boat;
            if (best == null)
                return;
            best.Home = Casino;
            best.Second = false;
            best.Pilot = null;
            RaidEscalation.Announce("A BOAT IS COMING FOR YOU");
        }

        // LAND, and a ring where he will stand.
        void Sign()
        {
            int offered = ride != null ? ride.Offered : -1;
            if (offered < 0)
            {
                sign.Hide();
                nextSign = 0f;
                return;
            }
            sign.ShowDisc(HarborPlan.Landings[offered].Land, 1.1f, 0.5f + 0.5f * Mathf.Sin(Time.time * 5f));
            if (Time.time < nextSign)
                return;
            nextSign = Time.time + SignEvery;
            BarkBubbles.Show(marks[offered], 1.6f, "LAND", HarborModels.Green, true);
        }

        static float FlatFar(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }
}
