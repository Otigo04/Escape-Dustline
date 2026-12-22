using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // One train on a through track. Where it is follows from the raid clock alone (TrainMotion). It hits only what is in
    // front of its nose, every body once, and always leaves it beside the track. Ground level only.
    public sealed class DepotTrain
    {
        // how far in front of the nose it hits, and how far behind it a fast train still catches up between two frames
        const float HitAhead = 0.4f, HitBehind = 2.5f;
        const float HitSide = 0.45f;

        public DepotService Service;
        public int Number;
        // brought by an event, not in the timetable
        public bool Extra;
        public DepotTrack Track;
        public float Start;
        public bool West;
        public TrainMotion Motion;
        public float Damage;
        public string Label = "";
        // the first warning was given
        public bool Announced;
        // sounds that come once, and the next beat of the wheels
        public bool Whistled, Braked, Left;
        public float NextClack;
        public readonly List<DepotCar> Cars = new List<DepotCar>(8);

        // from the nose to the middle of each car
        readonly List<float> offsets = new List<float>(8);
        readonly List<Health> hit = new List<Health>(8);
        float noseWay;

        public float Dir => West ? -1f : 1f;
        public float Z => DepotPlan.ZOf(Track);
        public float Enter => Start + Motion.EnterTime;
        public float End => Start + Motion.Duration;
        public float Due => Start + (Motion.Stops ? Motion.ArriveTime : Motion.TimeAt(TrainMotion.Edge));
        public float NoseWay => noseWay;
        public float NoseX => Dir * (noseWay - TrainMotion.Edge);
        public bool Standing(float now) => Motion.Stops && now - Start >= Motion.ArriveTime && now - Start <= Motion.LeaveTime;
        public bool Moving(float now) => now >= Start && now <= End && !Standing(now);

        // The bell rings before it comes and before it pulls away, and while it rolls over the map.
        public bool Dangerous(float now, float warn)
        {
            if (!Announced || now > End)
                return false;
            return !Standing(now) || now - Start > Motion.LeaveTime - warn;
        }

        public bool Overlaps(float from, float to, float room = 2f) => Start - room < to && End + room > from;

        public void Add(DepotCar car)
        {
            float at = Cars.Count == 0 ? 0f : offsets[Cars.Count - 1] + Cars[Cars.Count - 1].HalfLength + DepotTimetable.Coupling;
            Cars.Add(car);
            offsets.Add(at + car.HalfLength);
            // the openings of wagons always look south, to the camera; everything else drives with its front ahead
            bool open = car.Model == DepotContent.Gondola || car.Model == DepotContent.ArmoredVault;
            car.Root.rotation = Quaternion.Euler(0f, open || West ? -90f : 90f, 0f);
            car.Root.position = Place(Cars.Count - 1, 0f);
        }

        public float OffsetOf(int car) => offsets[car];

        Vector3 Place(int car, float way) => new Vector3(Dir * (way - TrainMotion.Edge - offsets[car]), DepotPlan.RailTop, Z);

        // The last cars stay behind (derailment).
        public void Drop(int from)
        {
            Cars.RemoveRange(from, Cars.Count - from);
            offsets.RemoveRange(from, offsets.Count - from);
        }

        public void Drive(float now)
        {
            float t = now - Start;
            noseWay = Motion.WayAt(t);
            float speed = Motion.SpeedAt(t) * Dir;
            bool standing = Standing(now);
            for (int i = 0; i < Cars.Count; i++)
            {
                DepotCar car = Cars[i];
                car.MoveTo(Place(i, noseWay), speed);
                if (!car.Root.gameObject.activeSelf && t >= 0f)
                    car.Root.gameObject.SetActive(true);
                car.Block(standing);
            }
        }

        // Bodies in front of the nose. Called while it moves.
        public void Sweep(HazardZone striker, Health player, Transform hopping)
        {
            float reach = DepotPlan.TrainWidth * 0.5f + HitSide;
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || body.transform == hopping)
                    continue;
                Vector3 p = body.transform.position;
                if (Mathf.Abs(p.z - Z) > reach || !DepotParts.OnGround(body.transform) || !body.TryGetComponent(out CharacterController _))
                    continue;
                float ahead = p.x * Dir + TrainMotion.Edge - noseWay;
                if (ahead > HitAhead || ahead < -HitBehind && !Inside(p.x))
                    continue;

                float side = DepotParts.PutBeside(body.transform, Z, DepotPlan.TrainWidth * 0.5f);
                // whoever got in between further back is only pushed out
                if (ahead < -HitBehind || hit.Contains(body))
                    continue;
                hit.Add(body);
                if (striker != null && striker.Strike(body, Damage))
                {
                    KnockbackReceiver.Throw(body.gameObject, new Vector3(Dir * 4f, 0f, side * 9f));
                    if (body == player)
                        CombatFx.Shake(0.8f);
                }
            }
        }

        bool Inside(float x)
        {
            for (int i = 0; i < Cars.Count; i++)
                if (Mathf.Abs(x - Cars[i].Position.x) < Cars[i].HalfLength + 0.3f)
                    return true;
            return false;
        }

        public bool Has(DepotCar car) => car != null && Cars.Contains(car);
    }
}
