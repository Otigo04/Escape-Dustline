using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;
using WarnMark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // The marshalling yard while the raid runs: every two minutes the shunter rings, shows on the ground where wagons will
    // roll, drives in from the east and moves some of them. All of it slower than a walk; whoever is in the way is pushed
    // out to the side. Which moves are allowed (there is always a way through) is decided in ShuntYard.
    public sealed class DepotShunter
    {
        public const float WarnSeconds = 5f;
        const float LocoSpeed = 3.2f, PushSpeed = 1.5f;
        const float Bump = 10f;
        // the shunter waits here, outside of the map in the east
        const float HomeX = 104f;
        // the second and the fourth siding leave the track of the third between these (DepotLayout.Tracks), the others
        // run straight out
        const float PointsFrom = 84f, PointsTo = 69f;

        enum Stage { Rest, Warn, DriveIn, Work, DriveOut }

        readonly ShuntYard yard = new ShuntYard(DepotPlan.SidingZ.Length, DepotPlan.SidingTo - DepotPlan.SidingFrom);
        readonly List<DepotCar>[] wagons = new List<DepotCar>[DepotPlan.SidingZ.Length];
        readonly List<DepotCar> all = new List<DepotCar>();
        readonly List<float> at = new List<float>(8);
        readonly List<Health> hit = new List<Health>(4);
        readonly System.Random random;
        readonly HazardZone striker;
        readonly DepotCar loco;
        readonly WarnMark mark = WarnMark.Lane(AbilityFx.Heat);
        Stage stage;
        ShuntYard.Move move;
        int last = -1;
        float time, way, done, nextBell;

        // wagons one can stand on
        public readonly List<DepotCar> Decks = new List<DepotCar>();
        public ShuntYard Yard => yard;
        public bool Busy => stage != Stage.Rest;

        public DepotShunter(Transform home, DepotStock stock, HazardZone zone, int seed)
        {
            random = new System.Random(seed ^ 0x5817);
            striker = zone;
            for (int i = 0; i < wagons.Length; i++)
                wagons[i] = new List<DepotCar>();
            FindWagons(home);
            if (all.Count == 0)
                MakeWagons(stock);
            foreach (DepotCar car in all)
            {
                car.Block(true);
                if (car.Deck)
                    Decks.Add(car);
            }

            loco = stock.Take(DepotContent.Shunter);
            loco.Root.SetPositionAndRotation(new Vector3(HomeX, DepotPlan.RailTop, DepotPlan.SidingZ[2]), Quaternion.Euler(0f, -90f, 0f));
            loco.Root.gameObject.SetActive(true);
        }

        // ---------- the wagons ----------

        static readonly string[] Kinds =
        {
            DepotContent.BoxcarA, DepotContent.BoxcarB, DepotContent.Tanker, DepotContent.Hopper, DepotContent.Gondola, DepotContent.Flat
        };

        void FindWagons(Transform home)
        {
            foreach (string kind in Kinds)
                foreach (Transform model in DepotParts.All(kind))
                {
                    Bounds b = DepotParts.BoundsOf(model);
                    int siding = SidingAt(b.center);
                    // our own trains have names like these, too, but they are not in the yard; wagons across a siding stay
                    if (siding < 0 || model.IsChildOf(home) || b.size.x < b.size.z)
                        continue;
                    // a root of its own along x, whatever axes the model came with
                    Transform root = new GameObject(kind).transform;
                    root.SetPositionAndRotation(new Vector3(b.center.x, model.position.y, DepotPlan.SidingZ[siding]), Quaternion.Euler(0f, -90f, 0f));
                    model.SetParent(root, true);
                    Put(siding, DepotStock.Adopt(root, kind));
                }
        }

        static int SidingAt(Vector3 p)
        {
            if (p.x < DepotPlan.SidingFrom || p.x > DepotPlan.SidingTo)
                return -1;
            for (int i = 0; i < DepotPlan.SidingZ.Length; i++)
                if (Mathf.Abs(p.z - DepotPlan.SidingZ[i]) < 1.5f)
                    return i;
            return -1;
        }

        void Put(int siding, DepotCar car)
        {
            int place = yard.Add(siding, DepotPlan.SidingTo - car.Position.x, car.HalfLength);
            wagons[siding].Insert(place, car);
            all.Add(car);
        }

        // The scene has none: three or four on every siding, from the seed.
        void MakeWagons(DepotStock stock)
        {
            for (int siding = 0; siding < wagons.Length; siding++)
            {
                List<float> row = ShuntYard.Row(random, DepotPlan.SidingTo - DepotPlan.SidingFrom, 5f);
                foreach (float middle in row)
                {
                    DepotCar car = stock.Take(Kinds[random.Next(Kinds.Length)]);
                    car.Root.SetPositionAndRotation(new Vector3(DepotPlan.SidingTo - middle, DepotPlan.RailTop, DepotPlan.SidingZ[siding]), Quaternion.Euler(0f, -90f, 0f));
                    car.Root.gameObject.SetActive(true);
                    Put(siding, car);
                }
            }
        }

        // ---------- at work ----------

        // False when no wagon may be moved right now.
        public bool Begin()
        {
            if (Busy || !yard.Find(random, last, out move))
                return false;
            last = move.Siding;
            stage = Stage.Warn;
            time = 0f;
            hit.Clear();
            return true;
        }

        float SidingZ => DepotPlan.SidingZ[move.Siding];

        // The way into the siding, for a place along x: straight, or over the points.
        Vector3 LocoAt(float x, out Vector3 ahead)
        {
            float lead = DepotPlan.SidingZ[move.Siding % 2 == 1 ? 2 : move.Siding];
            float u = Mathf.InverseLerp(PointsFrom, PointsTo, x);
            float slope = (SidingZ - lead) * 6f * u * (1f - u) / (PointsFrom - PointsTo);
            ahead = new Vector3(-1f, 0f, slope).normalized;
            return new Vector3(x, DepotPlan.RailTop, Mathf.Lerp(lead, SidingZ, u * u * (3f - 2f * u)));
        }

        // where the loco's middle is when it touches the first wagon
        float Touch(float firstMiddle, float halfLength) =>
            DepotPlan.SidingTo - firstMiddle + halfLength + ShuntYard.Coupling + ShuntYard.LocoLength * 0.5f;

        public void Tick(float dt, Health player)
        {
            if (stage == Stage.Rest)
                return;
            time += dt;
            if (Time.time >= nextBell)
            {
                nextBell = Time.time + (stage == Stage.Warn ? 0.7f : 2.2f);
                Audio.Sfx.Play("furnace_bell", stage == Stage.Warn ? new Vector3((DepotPlan.SidingFrom + DepotPlan.SidingTo) * 0.5f, 1f, SidingZ) : loco.Position, 0.6f, 1.6f);
            }

            switch (stage)
            {
                case Stage.Warn:
                    ShowMark(time / WarnSeconds);
                    if (time < WarnSeconds)
                        return;
                    Audio.Sfx.Play("train_horn", loco.Position, 0.5f, 1.5f);
                    way = HomeX;
                    stage = Stage.DriveIn;
                    break;
                case Stage.DriveIn:
                {
                    ShowMark(1f);
                    float to = Touch(yard.Middle(move.Siding, 0), wagons[move.Siding][0].HalfLength);
                    way = Mathf.MoveTowards(way, to, LocoSpeed * dt);
                    DriveLoco(way, -LocoSpeed, player);
                    if (way > to)
                        break;
                    Audio.Sfx.Play("crate_drop", loco.Position, 0.9f, 0.7f);
                    done = 0f;
                    foreach (DepotCar car in wagons[move.Siding])
                        car.Block(false);
                    stage = Stage.Work;
                    break;
                }
                case Stage.Work:
                {
                    float by = Mathf.Abs(move.By);
                    done = Mathf.MoveTowards(done, by, PushSpeed * dt);
                    ShowMark(1f);
                    yard.At(move, done, at);
                    // u runs towards -x
                    float speed = -PushSpeed * Mathf.Sign(move.By);
                    List<DepotCar> row = wagons[move.Siding];
                    for (int i = 0; i < row.Count; i++)
                    {
                        float x = DepotPlan.SidingTo - at[i];
                        row[i].MoveTo(new Vector3(x, row[i].Position.y, SidingZ), Mathf.Abs(x - row[i].Position.x) > 0.0001f ? speed : 0f);
                        if (row[i].Step.x != 0f)
                            PushOut(row[i].Position, row[i].HalfLength, player);
                    }
                    way = Touch(at[0], row[0].HalfLength);
                    DriveLoco(way, speed, player);
                    if (done < by)
                        break;
                    yard.Finish(move);
                    foreach (DepotCar car in row)
                    {
                        car.Still();
                        car.Block(true);
                    }
                    mark.Hide();
                    stage = Stage.DriveOut;
                    break;
                }
                case Stage.DriveOut:
                    foreach (DepotCar car in wagons[move.Siding])
                        car.Still();
                    way = Mathf.MoveTowards(way, HomeX, LocoSpeed * dt);
                    DriveLoco(way, LocoSpeed, player);
                    if (way < HomeX)
                        break;
                    loco.Still();
                    stage = Stage.Rest;
                    break;
            }
        }

        void DriveLoco(float x, float speed, Health player)
        {
            Vector3 to = LocoAt(x, out Vector3 ahead);
            loco.Root.rotation = Quaternion.LookRotation(ahead, Vector3.up);
            loco.MoveTo(to, speed);
            PushOutTurned(to, ahead, player);
        }

        // The ground the wagons will roll over.
        void ShowMark(float filled)
        {
            yard.At(move, 0f, at);
            List<DepotCar> row = wagons[move.Siding];
            float from, length;
            if (move.By < 0f)
            {
                from = at[0] - row[0].HalfLength;
                length = move.By;
            }
            else
            {
                // up to where the last wagon that gets pushed ends
                from = at[0] + row[0].HalfLength;
                yard.At(move, move.By, at);
                float end = from;
                for (int i = 0; i < at.Count; i++)
                    if (i == 0 || at[i] - yard.Middle(move.Siding, i) > 0.01f)
                        end = Mathf.Max(end, at[i] + row[i].HalfLength);
                length = end - from;
            }
            mark.ShowLane(new Vector3(DepotPlan.SidingTo - from, DepotPlan.RailTop, SidingZ), new Vector3(-Mathf.Sign(length), 0f, 0f), DepotPlan.TrainWidth, Mathf.Abs(length), filled);
        }

        // ---------- who stands in the way ----------

        void PushOut(Vector3 middle, float halfLength, Health player)
        {
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead)
                    continue;
                Vector3 p = body.transform.position;
                if (Mathf.Abs(p.z - middle.z) > DepotPlan.TrainWidth * 0.5f + 0.35f || Mathf.Abs(p.x - middle.x) > halfLength + 0.45f)
                    continue;
                Aside(body, SidingZ, player);
            }
        }

        void PushOutTurned(Vector3 middle, Vector3 ahead, Health player)
        {
            var aside = new Vector3(-ahead.z, 0f, ahead.x);
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead)
                    continue;
                Vector3 d = body.transform.position - middle;
                if (Mathf.Abs(Vector3.Dot(d, ahead)) > ShuntYard.LocoLength * 0.5f + 0.45f || Mathf.Abs(Vector3.Dot(d, aside)) > DepotPlan.TrainWidth * 0.5f + 0.35f)
                    continue;
                Aside(body, middle.z, player);
            }
        }

        void Aside(Health body, float z, Health player)
        {
            if (!DepotParts.OnGround(body.transform) || !body.TryGetComponent(out CharacterController _))
                return;
            DepotParts.PutBeside(body.transform, z, DepotPlan.TrainWidth * 0.5f);
            if (hit.Contains(body))
                return;
            hit.Add(body);
            if (striker.Strike(body, Bump) && body == player)
                CombatFx.Shake(0.3f);
        }

        public void Destroy() => mark.Destroy();
    }
}
