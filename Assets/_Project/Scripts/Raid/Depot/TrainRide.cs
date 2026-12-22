using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Player;
using UnityEngine;

namespace Dustline.Raid
{
    // Riding on wagons. Whoever stands on a wagon floor is moved along with it before he moves himself, so he walks,
    // shoots and loots there as on the ground; loot and bodies on it hang on the wagon. Up and down is a small hop that
    // comes by itself when the stick points at the edge (a floor of 1 m is higher than any step). At the edge of the map
    // everybody is put down beside the track.
    // Runs after the cars moved and before the player does (DepotDirector calls it), the hop is written in LateUpdate.
    [DefaultExecutionOrder(-60)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class TrainRide : MonoBehaviour
    {
        // where everybody gets off, and from where on nobody gets on any more
        public const float PutDownAt = 79f, LastHopAt = 74f;
        public const float HopSpeedMost = 6f;
        const float HopReach = 0.9f, HopInside = 0.55f, HopOutside = 0.8f, HopEdge = 0.7f;
        const float HopSeconds = 0.36f, HopHeight = 0.55f;
        const float HalfWidth = DepotPlan.TrainWidth * 0.5f;
        // a short bridge over the gap between two wagons and over a hop
        const float KeepSeconds = 0.4f;
        const float CargoEvery = 0.25f;

        static TrainRide current;
        static readonly float[] Shifts = { 0f, 0.6f, -0.6f, 1.2f, -1.2f };

        readonly RaycastHit[] hits = new RaycastHit[12];
        PlayerController player;
        CharacterController controller;
        Health playerHealth;
        DepotCar playerCar;
        float movingUntil;
        float nextCargo;

        // the hop
        bool hopping;
        float hopTime;
        DepotCar hopFromCar, hopToCar;
        Vector3 hopFrom, hopTo;

        public static TrainRide Current => current;
        // the wagon the player stands on, null = none
        public DepotCar PlayerCar => playerCar;
        // stands on a wagon that rolls. Does not flicker between two wagons or in a hop from one to the next.
        public bool OnMovingWagon => Time.time < movingUntil;
        public Transform Hopping => hopping && player != null ? player.transform : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;

        void Awake() => current = this;

        void OnDestroy()
        {
            if (current == this)
                current = null;
        }

        // How fast the floor under this body carries it, zero beside the trains.
        public static Vector3 VelocityOf(Transform body)
        {
            DepotDirector director = DepotDirector.Current;
            if (director == null || body == null)
                return Vector3.zero;
            DepotCar car = CarUnder(body, director.Decks);
            return car != null ? new Vector3(car.Speed, 0f, 0f) : Vector3.zero;
        }

        public static DepotCar CarUnder(Transform body, List<DepotCar> decks)
        {
            Vector3 p = body.position;
            float feet = DepotParts.Feet(body);
            if (feet < 0.7f || feet > 1.8f)
                return null;
            for (int i = 0; i < decks.Count; i++)
                if (decks[i].OnMap && Over(decks[i], p, 0.45f))
                    return decks[i];
            return null;
        }

        static bool Over(DepotCar car, Vector3 p, float slack)
        {
            Vector3 c = car.Position;
            float dz = p.z - c.z;
            // the platform begins a hand's width beside the wagon, and it does not drive
            if (dz > 0f && Mathf.Abs(c.z - DepotPlan.PlatformZ) < 0.1f && p.x > DepotPlan.StationPlatform.xMin && p.x < DepotPlan.StationPlatform.xMax)
                slack = 0.15f;
            return Mathf.Abs(p.x - c.x) <= car.HalfLength + 0.25f && Mathf.Abs(dz) <= HalfWidth + slack;
        }

        // ---------- every frame ----------

        // Moves all riders by what their wagon moved. True when somebody was moved.
        public bool Carry(List<DepotCar> decks)
        {
            FindPlayer();
            bool moved = false;
            var bodies = Health.Active;
            DepotCar under = null;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || hopping && body == playerHealth)
                    continue;
                Transform t = body.transform;
                DepotCar car = CarUnder(t, decks);
                if (car == null || t.IsChildOf(car.Root))
                    continue;
                if (body == playerHealth)
                    under = car;
                if (car.Step != Vector3.zero)
                {
                    t.position += car.Step;
                    moved = true;
                }
                if (car.Speed != 0f)
                    moved |= AtSpeed(body, t, car);
            }

            if (!hopping)
                Stand(under);
            if (playerCar != null && Mathf.Abs(playerCar.Speed) > 0.02f)
                movingUntil = Time.time + KeepSeconds;
            else if (playerCar != null)
                movingUntil = 0f;
            if (Time.time >= nextCargo)
            {
                nextCargo = Time.time + CargoEvery;
                Collect(decks);
                Unload(decks);
            }
            return moved;
        }

        void Stand(DepotCar car)
        {
            if (playerCar == car)
                return;
            playerCar?.OpenRoof(false);
            playerCar = car;
            playerCar?.OpenRoof(true);
        }

        bool AtSpeed(Health body, Transform t, DepotCar car)
        {
            Vector3 p = t.position;
            if (p.x * Mathf.Sign(car.Speed) >= PutDownAt)
            {
                bool enemy = body.TryGetComponent(out RangedEnemy guard);
                if (enemy && car.KeepsCrew && !guard.IsEngaged)
                    Destroy(body.gameObject);
                else
                    DepotParts.PutBeside(t, car.Position.z, HalfWidth, -1f);
                return true;
            }
            // enemies do not walk off a rolling wagon
            if (body.Team != Team.Enemy)
                return false;
            Vector3 c = car.Position;
            float x = Mathf.Clamp(p.x, c.x - car.HalfLength + 0.7f, c.x + car.HalfLength - 0.7f), z = Mathf.Clamp(p.z, c.z - 0.9f, c.z + 0.9f);
            if (x == p.x && z == p.z)
                return false;
            t.position = new Vector3(x, p.y, z);
            return true;
        }

        // Dropped loot and bodies on a floor hang on the wagon from then on.
        void Collect(List<DepotCar> decks)
        {
            var pickups = LootPickup.Active;
            for (int i = 0; i < pickups.Count; i++)
                if (pickups[i] != null)
                    Load(pickups[i].transform, decks);
            var containers = LootContainer.Active;
            for (int i = 0; i < containers.Count; i++)
                if (containers[i] != null && containers[i].IsCorpse)
                    Load(containers[i].transform, decks);
        }

        static void Load(Transform thing, List<DepotCar> decks)
        {
            Vector3 p = thing.position;
            if (p.y < 0.8f || p.y > 2.4f)
                return;
            for (int i = 0; i < decks.Count; i++)
            {
                DepotCar car = decks[i];
                if (!car.OnMap || !Over(car, p, 0f))
                    continue;
                if (thing.parent != car.Root)
                {
                    thing.SetParent(car.Root, true);
                    car.Cargo.Add(thing);
                }
                return;
            }
        }

        // What the player might still want is left beside the track, the crates of the train leave with it.
        static void Unload(List<DepotCar> decks)
        {
            for (int i = 0; i < decks.Count; i++)
            {
                DepotCar car = decks[i];
                if (car.Speed == 0f)
                    continue;
                for (int k = car.Cargo.Count - 1; k >= 0; k--)
                {
                    Transform thing = car.Cargo[k];
                    if (thing == null || thing.parent != car.Root)
                    {
                        car.Cargo.RemoveAt(k);
                        continue;
                    }
                    Vector3 p = thing.position;
                    if (p.x * Mathf.Sign(car.Speed) < PutDownAt || thing.TryGetComponent(out LootContainer container) && !container.IsCorpse)
                        continue;
                    car.Cargo.RemoveAt(k);
                    thing.SetParent(null, true);
                    thing.position = new Vector3(p.x, p.y - DepotPlan.DeckHeight - DepotPlan.RailTop, car.Position.z - HalfWidth - 1f);
                }
            }
        }

        // ---------- the hop ----------

        void FindPlayer()
        {
            if (player != null)
                return;
            Health health = RaidManager.Instance != null ? RaidManager.Instance.Player : null;
            if (health == null)
                return;
            playerHealth = health;
            health.TryGetComponent(out player);
            health.TryGetComponent(out controller);
        }

        // Up onto a wagon or the platform, or down again, where the stick points.
        public void Hop(List<DepotCar> decks)
        {
            if (hopping || player == null || playerHealth.IsDead || controller == null || !controller.enabled)
                return;
            Vector3 way = player.MoveDirection;
            if (way.sqrMagnitude < 0.25f || Mathf.Abs(way.z) < 0.5f * way.magnitude)
                return;
            Transform t = player.transform;
            Vector3 p = t.position;
            float side = Mathf.Sign(way.z);

            if (playerCar != null)
            {
                HopOff(p, side);
                return;
            }
            if (!DepotParts.OnGround(t) || !controller.isGrounded)
                return;

            for (int i = 0; i < decks.Count; i++)
            {
                DepotCar car = decks[i];
                if (!car.OnMap || Mathf.Abs(car.Speed) > HopSpeedMost || car.Position.x * Mathf.Sign(car.Speed) > LastHopAt && car.Speed != 0f)
                    continue;
                Vector3 c = car.Position;
                // side: the way he walks, so he stands on the other side of the edge
                float gap = (c.z - p.z) * side - HalfWidth;
                if (gap < -0.1f || gap > HopReach || Mathf.Abs(p.x - c.x) > car.HalfLength)
                    continue;
                foreach (float shift in Shifts)
                {
                    float x = Mathf.Clamp(p.x + shift, c.x - car.HalfLength + HopInside, c.x + car.HalfLength - HopInside);
                    if (!Landing(p, new Vector3(x, 0f, c.z - side * (HalfWidth - HopInside)), out Vector3 to))
                        continue;
                    Begin(null, p, car, to - c);
                    return;
                }
            }

            // from the track up to the station
            Rect platform = DepotPlan.StationPlatform;
            float edge = platform.yMin - p.z;
            if (side > 0f && edge > -0.1f && edge < HopReach && p.x > platform.xMin + 0.4f && p.x < platform.xMax - 0.4f &&
                Landing(p, new Vector3(p.x, 0f, platform.yMin + HopInside), out Vector3 up))
                Begin(null, p, null, up);
        }

        void HopOff(Vector3 p, float side)
        {
            Vector3 c = playerCar.Position;
            if (HalfWidth - (p.z - c.z) * side > HopEdge)
                return;
            var to = new Vector3(p.x + playerCar.Speed * HopSeconds * 0.5f, 0f, c.z + side * (HalfWidth + HopOutside));
            if (Mathf.Abs(to.x) > DepotPlan.Half - 3f)
                return;
            // as high as the floor over there: he just walks across
            float ground = GroundAt(to, p.y);
            if (ground > 0.6f || !Free(p, to, ground))
                return;
            to.y = ground + Rest;
            Begin(playerCar, p - c, null, to);
        }

        float Rest => DepotParts.Middle * player.transform.lossyScale.y + 0.02f;

        // Is there a floor one meter up at this place, with room to stand and nothing in between?
        bool Landing(Vector3 from, Vector3 at, out Vector3 to)
        {
            float floor = GroundAt(at, 1.9f);
            to = new Vector3(at.x, floor + Rest, at.z);
            return floor > 0.7f && floor < 1.4f && Free(from, to, floor);
        }

        float GroundAt(Vector3 at, float fromHeight)
        {
            int count = Physics.RaycastNonAlloc(new Vector3(at.x, fromHeight, at.z), Vector3.down, hits, fromHeight + 1f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            for (int i = 0; i < count; i++)
                if (hits[i].point.y > best && hits[i].collider.GetComponentInParent<CharacterController>() == null)
                    best = hits[i].point.y;
            return float.IsNegativeInfinity(best) ? 0f : best;
        }

        bool Free(Vector3 from, Vector3 to, float floor)
        {
            float chest = Mathf.Max(floor, 1f) + 0.75f;
            var a = new Vector3(from.x, chest, from.z);
            var b = new Vector3(to.x, chest, to.z);
            Vector3 d = b - a;
            int count = Physics.RaycastNonAlloc(a, d.normalized, hits, d.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (hits[i].collider != controller)
                    return false;
            count = Physics.OverlapCapsuleNonAlloc(new Vector3(to.x, floor + 0.5f, to.z), new Vector3(to.x, floor + 1.7f, to.z), 0.34f, overlaps, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (overlaps[i] != controller)
                    return false;
            return true;
        }

        readonly Collider[] overlaps = new Collider[8];

        // Points on a car are relative to it.
        void Begin(DepotCar fromCar, Vector3 from, DepotCar toCar, Vector3 to)
        {
            hopping = true;
            hopTime = 0f;
            hopFromCar = fromCar;
            hopFrom = from;
            hopToCar = toCar;
            hopTo = to;
            Audio.Sfx.Play(Audio.FootstepTracker.StepId(Audio.Surface.Wood, true), player.transform.position);
        }

        // After everybody moved and before the camera looks: the hop decides where the player is.
        void LateUpdate()
        {
            if (!hopping)
                return;
            if (player == null || playerHealth.IsDead)
            {
                hopping = false;
                return;
            }
            hopTime += Time.deltaTime;
            float u = Mathf.Clamp01(hopTime / HopSeconds);
            Vector3 a = hopFromCar != null ? hopFromCar.Position + hopFrom : hopFrom;
            Vector3 b = hopToCar != null ? hopToCar.Position + hopTo : hopTo;
            Vector3 p = Vector3.Lerp(a, b, u);
            p.y += HopHeight * 4f * u * (1f - u);
            DepotParts.Move(player.transform, p);
            if (u < 1f)
                return;
            hopping = false;
            Stand(hopToCar);
        }
    }
}
