using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Enemies
{
    // His ride, with nobody at the wheel any more who knows how to brake: out of the east, straight across the plaza and off
    // the quay into the river. The lane is shown before it comes, fire stays behind it. Where it is at which time is
    // decided in PaulingoMath.
    public sealed class GetawayCar : MonoBehaviour
    {
        const float WheelRadius = 0.34f, ShoveSpeed = 11f;

        readonly List<Health> hit = new List<Health>();
        readonly List<Transform> wheels = new List<Transform>();
        Transform model;
        GroundMark lane;
        PaulingoFire fire;
        PaulingoArena arena;
        GameObject source;
        Faction side;
        System.Action<Vector3> door;
        float called, level, damage, laid, nextFlame;
        int doors;
        bool runs, splashed, heard;

        public bool Runs => runs;

        public static GetawayCar Create(GameObject look, PaulingoFire fire, in PaulingoArena arena)
        {
            var car = new GameObject("Getaway Car").AddComponent<GetawayCar>();
            car.fire = fire;
            car.arena = arena;
            car.lane = GroundMark.Lane(AbilityFx.Danger);
            car.model = new GameObject("Model").transform;
            car.model.SetParent(car.transform, false);
            if (look != null)
            {
                PaulingoFire.Model(look, car.model);
                foreach (Transform t in car.model.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Wheel_"))
                        car.wheels.Add(t);
            }
            else
            {
                EnemyAccents.Part(car.model, "Body", PrimitiveType.Cube, Vector3.up * 0.7f, new Vector3(1.7f, 0.9f, 4.2f), new Color(0.11f, 0.12f, 0.14f));
            }
            car.model.gameObject.SetActive(false);
            return car;
        }

        // atDoor: called twice, where somebody may jump out.
        public void Call(float ground, float hurt, GameObject owner, Faction faction, System.Action<Vector3> atDoor)
        {
            called = Time.time;
            level = ground;
            damage = hurt;
            source = owner;
            side = faction;
            door = atDoor;
            doors = 0;
            laid = float.MaxValue;
            hit.Clear();
            fire.Tracks.Clear();
            splashed = heard = false;
            runs = true;
            PaulingoFire.Sound("paulingo_car", "truck_engine", arena.Centre + Vector3.right * 18f, 1.5f);
        }

        // The fight is over: it is not there any more.
        public void Stop()
        {
            runs = false;
            door = null;
            lane?.Hide();
            if (model != null)
                model.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!runs)
                return;
            float age = Time.time - called;
            Rect road = Dustline.Raid.CheckpointPlan.GetawayLane;
            Vector3 at = PaulingoMath.CarAt(age, level);
            // as much of the lane as it still has to go
            float ahead = Mathf.Min(road.xMax, at.x);
            if (ahead > road.xMin + 0.5f)
                lane.ShowLane(new Vector3(ahead, level, road.center.y), Vector3.left, PaulingoMath.CarHalf * 2f, ahead - road.xMin, age / PaulingoMath.CarWarn);
            else
                lane.Hide();
            if (!PaulingoMath.CarSeen(age))
                return;
            if (!heard)
            {
                heard = true;
                PaulingoFire.Sound("paulingo_horn", "truck_horn", at, 1.4f);
            }

            float drop = Mathf.Clamp01(-PaulingoMath.CarDrop(at.x) / 3f);
            model.gameObject.SetActive(true);
            model.SetPositionAndRotation(at + Vector3.up * (0.03f * Mathf.Sin(age * 40f)), Quaternion.LookRotation(Vector3.left) * Quaternion.Euler(42f * drop, 0f, 1.5f * Mathf.Sin(age * 17f)));
            foreach (Transform wheel in wheels)
                wheel.Rotate(model.right, PaulingoMath.CarSpeed / WheelRadius * Mathf.Rad2Deg * Time.deltaTime, Space.World);

            if (drop <= 0f)
            {
                RunOver(at);
                Burn(at);
                Doors(at);
            }
            else if (!splashed && at.y < level - 1.6f)
            {
                splashed = true;
                PaulingoFire.Sound("paulingo_splash", "ice_splash", at, 0.7f);
                for (int i = 0; i < 14; i++)
                    fire.Spray(new Vector3(at.x, level - 0.8f, at.z) + Random.insideUnitSphere, new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(3f, 6f), Random.Range(-1.5f, 1.5f)));
            }
            if (PaulingoMath.CarGone(age))
                Stop();
        }

        void RunOver(Vector3 at)
        {
            for (int i = Health.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Health.Active.Count)
                    continue;
                Health victim = Health.Active[i];
                Vector3 there = victim.transform.position;
                if (hit.Contains(victim) || victim.gameObject == source || !PaulingoMath.CarHits(at, there))
                    continue;
                if (!AbilityFx.Hurt(victim, new Vector3(at.x, level, at.z), damage, source, side))
                    continue;
                hit.Add(victim);
                CombatFx.Shake(0.7f, 0.3f);
                PaulingoFire.Sound("paulingo_crash", "truck_crash", there, 1.2f, 0.8f);
                if (victim.IsDead)
                    continue;
                // off the road, not along with it
                Vector3 aside = there.z < at.z ? Vector3.back : Vector3.forward;
                float speed = arena.Shove(there, aside, ShoveSpeed);
                if (speed > 0.5f)
                    KnockbackReceiver.Throw(victim.gameObject, aside * speed);
            }
        }

        // The fire begins behind it, a little later.
        void Burn(Vector3 at)
        {
            float x = at.x + PaulingoMath.CarFront + 0.6f;
            if (laid == float.MaxValue)
                laid = x;
            while (laid > x)
            {
                laid -= PaulingoMath.LineStep;
                var spot = new Vector3(laid, level, at.z);
                if (arena.Inside(spot) && fire.Tracks.Add(spot))
                    fire.Tracks.Light(fire.Tracks.Count - 1, Time.time, PaulingoMath.CarBurns);
            }
            if (Time.time < nextFlame)
                return;
            nextFlame = Time.time + 0.05f;
            CombatFx.Flame(at + new Vector3(2.3f, 0.35f, Random.value < 0.5f ? -0.5f : 0.5f), 1f);
        }

        // One jumps out where it comes onto the plaza, one where it leaves.
        void Doors(Vector3 at)
        {
            float half = arena.Radius - 5f;
            if (doors == 0 && at.x <= arena.Centre.x + half || doors == 1 && at.x <= arena.Centre.x - half)
            {
                doors++;
                door?.Invoke(new Vector3(at.x, level, at.z + (doors == 1 ? 3f : -3f)));
            }
        }

        void OnDestroy() => lane?.Destroy();
    }
}
