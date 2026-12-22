using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;
using WarnMark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // The derailment: the last wagons of a freight train tip off the track to the south, between the track and the first
    // siding, and lie there for the rest of the raid with their load around them. The ground is marked long before.
    public sealed class DepotWreck
    {
        // stays free of other things on the map (DepotLayout)
        public static readonly Rect Area = new Rect(7f, -31f, 30f, 8.5f);
        public const int Wagons = 3;
        public const float WarnSeconds = 5f, TipSeconds = 1.1f, BurnSeconds = 75f;
        const float Damage = 45f;

        // where the wagons come to lie, from west to east, and how far they turn away from the track. It is the middle of
        // their wheels: lying on the side they reach up to 3.8 m further south
        static readonly Vector3[] Rest = { new Vector3(11.5f, 1.5f, -24.8f), new Vector3(22f, 1.5f, -25.6f), new Vector3(32.5f, 1.5f, -24.8f) };
        static readonly float[] Yaw = { -90f + 14f, -90f - 9f, -90f + 17f };
        static readonly Vector3[] Crates = { new Vector3(10f, 0f, -31f), new Vector3(21f, 0f, -31.4f), new Vector3(32f, 0f, -31f) };
        static readonly Vector3[] Fires = { new Vector3(5.4f, 0.05f, -29f), new Vector3(27.2f, 0.05f, -23.6f), new Vector3(38.6f, 0.05f, -27.8f) };

        public static Vector3 Middle => new Vector3(Area.center.x, 0f, Area.center.y);
        // a free place to look at it from
        public static readonly Vector3 Beside = new Vector3(1f, 0f, -28f);

        readonly WarnMark mark = WarnMark.Lane(AbilityFx.Danger);
        readonly List<DepotCar> cars = new List<DepotCar>(Wagons);
        readonly List<Object> spill = new List<Object>();
        readonly Vector3[] from = new Vector3[Wagons];
        readonly Quaternion[] turned = new Quaternion[Wagons];
        float tip;

        public bool Tipping => cars.Count > 0 && tip < 1f;
        public bool Lying => cars.Count > 0 && tip >= 1f;

        // The nose way at which the middle one of the last wagons is over the middle of the area.
        public static float WayFor(DepotTrain train) =>
            TrainMotion.Edge + train.Dir * Area.center.x + train.OffsetOf(train.Cars.Count - 2);

        public void Warn(float filled) => mark.ShowLane(new Vector3(Area.xMin, 0f, Area.center.y), Vector3.right, Area.height, Area.width, filled);

        public void Begin(DepotTrain train, HazardZone striker, Health player, List<DepotCar> decks)
        {
            tip = 0f;
            int first = train.Cars.Count - Wagons;
            // whoever rides on them is thrown off to the safe side
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || !body.TryGetComponent(out CharacterController _))
                    continue;
                Transform t = body.transform;
                DepotCar under = TrainRide.CarUnder(t, decks);
                if (under != null && train.Cars.IndexOf(under) >= first)
                {
                    DepotParts.PutBeside(t, train.Z, DepotPlan.TrainWidth * 0.5f, 1f);
                    striker.Strike(body, 10f);
                }
                else if (DepotParts.OnGround(t) && Area.Contains(new Vector2(t.position.x, t.position.z)))
                {
                    // out from under the wagons in any case, they do not come through a body
                    float south = Area.yMin - 1.3f;
                    if (DepotParts.Blocked(new Vector3(t.position.x, DepotParts.Middle, south)))
                        south -= 1.2f;
                    DepotParts.Move(t, new Vector3(t.position.x, t.position.y, south));
                    if (striker.Strike(body, Damage) && body == player)
                        CombatFx.Shake(0.8f);
                }
            }

            for (int i = first; i < train.Cars.Count; i++)
                cars.Add(train.Cars[i]);
            // from west to east, whatever way the train went
            cars.Sort((a, b) => a.Position.x.CompareTo(b.Position.x));
            for (int i = 0; i < cars.Count; i++)
            {
                from[i] = cars[i].Position;
                turned[i] = cars[i].Root.rotation;
                cars[i].Still();
                decks.Remove(cars[i]);
            }
            train.Drop(first);
            Audio.Sfx.Play("train_brake", from[1]);
            NoiseBus.Emit(Middle, 45f);
        }

        public void Tick(float dt, EventLoot loot)
        {
            if (!Tipping)
                return;
            tip = Mathf.Min(1f, tip + dt / TipSeconds);
            float u = tip * tip;
            for (int i = 0; i < cars.Count; i++)
            {
                Quaternion lying = Quaternion.AngleAxis(-82f, Vector3.right) * Quaternion.Euler(0f, Yaw[i], 0f);
                cars[i].Root.SetPositionAndRotation(Vector3.Lerp(from[i], Rest[i], u), Quaternion.Slerp(turned[i], lying, u));
            }
            if (tip < 1f)
                return;

            mark.Hide();
            foreach (DepotCar car in cars)
                car.Block(true);
            CombatFx.BigExplosion(Middle + Vector3.up, 5f, true);
            CombatFx.Shake(AbilityFx.OnScreen(Middle) ? 0.9f : 0.2f);
            Audio.Sfx.Play("press_slam", Middle);
            foreach (Vector3 at in Crates)
            {
                var crate = loot.Make(EventLoot.Crate, at, Quaternion.Euler(0f, at.x * 37f, 0f), null);
                if (crate != null)
                    spill.Add(crate.gameObject);
            }
            foreach (Vector3 at in Fires)
                spill.Add(BurnPatch.Create(at, 1.5f, 8f, BurnSeconds, null).gameObject);
        }

        // The place is needed again.
        public void Clear(DepotStock stock)
        {
            foreach (DepotCar car in cars)
                stock.Return(car);
            foreach (Object thing in spill)
                if (thing != null)
                    Object.Destroy(thing);
            cars.Clear();
            spill.Clear();
            tip = 0f;
        }

        public void Destroy() => mark.Destroy();
    }
}
