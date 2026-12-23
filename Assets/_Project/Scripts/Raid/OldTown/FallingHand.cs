using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Loot;
using UnityEngine;
using WarnMark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // The clock loses a hand: the minute hand breaks off the tower and sticks in the square, a ring on the ground shows where
    // for three seconds before. Then it rains brass gears and what else was in the works: things that are worth money.
    // Once a raid, the clock has no second one.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class FallingHand
    {
        public const float WarnSeconds = 3f, FallSeconds = 1.1f, Radius = 3f;
        // the marker stays for a while, so the brass can be found
        public const float Seconds = 45f;
        public const int Gears = 9;
        const float GearsFrom = 0.4f, GearEvery = 0.22f, GearFall = 0.9f, GearsWithin = 7f, GearsBeyond = 2.4f;
        const float EnemyHit = 300f, PlayerHit = 70f, BossHit = 60f, Shove = 12f, DialHeight = 21f, HandLength = 3.4f;

        // What the works are worth: a lot of small brass, one piece that pays for the raid. Ids of the item catalog.
        static readonly string[] Small = { "brass_lighter", "brass_compass", "silver_coins", "silver_locket" };
        static readonly string[] Fine = { "old_watch", "music_box" };
        static readonly string[] Best = { "gold_ring", "golden_duck" };

        sealed class Gear
        {
            public ItemDefinition Item;
            public Transform Look;
            public Vector3 From, To;
            public float Start;
            public bool Down;
        }

        readonly Transform parent;
        readonly HazardZone strike;
        readonly WarnMark mark;
        readonly List<Gear> gears = new List<Gear>();
        Transform hand;
        Vector3 from;
        Quaternion turnTo;
        float t;
        bool fell, down;

        public bool Running { get; private set; }
        public static Vector3 Place => OldTownLayout.FindEvent(OldTownEventPlan.SpotOf(OldTownEvent.FallingHand)).Position;
        public static Vector3 Beside => Place + new Vector3(8f, 0f, -6f);

        public FallingHand(Transform parent)
        {
            this.parent = parent;
            strike = QuarryModels.Hand(parent, "Falling Hand Hits");
            mark = WarnMark.Disc(OldTownModels.Red);
        }

        // The things that rain down, in the order they fall. The best one comes last.
        public static List<string> Roll(System.Random random)
        {
            var ids = new List<string>();
            for (int i = 0; i < Gears; i++)
            {
                string[] list = i == Gears - 1 ? Best : i % 4 == 3 ? Fine : Small;
                ids.Add(list[random.Next(list.Length)]);
            }
            return ids;
        }

        // everything it can be
        public static IEnumerable<string> Works()
        {
            foreach (string[] list in new[] { Small, Fine, Best })
                foreach (string id in list)
                    yield return id;
        }

        // Around the hand, not under it and spread evenly.
        public static Vector3 Landing(int number, System.Random random)
        {
            float a = (number + (float)random.NextDouble() * 0.6f) / Gears * Mathf.PI * 2f, far = Mathf.Lerp(GearsBeyond, GearsWithin, (float)random.NextDouble());
            return Place + new Vector3(Mathf.Cos(a) * far, 0f, Mathf.Sin(a) * far);
        }

        public bool Begin(System.Random random)
        {
            if (fell)
                return false;
            fell = Running = true;
            t = 0f;
            var found = new List<Transform>();
            ForestModels.InScene("Anim_HandMinute", OldTownPlan.ClockTower, 8f, found);
            // the one on the southern face, towards the camera: the others end in _W, _N and _E
            Transform worn = found.Find(h => h.name == "Anim_HandMinute") ?? (found.Count > 0 ? found[0] : null);
            from = worn != null ? worn.position : OldTownPlan.ClockTower + new Vector3(1f, DialHeight, -4.4f);
            hand = QuarryModels.Empty("Fallen Hand", parent, from);
            if (worn != null)
            {
                Transform copy = Object.Instantiate(worn.gameObject, worn.position, worn.rotation, hand).transform;
                copy.localScale = worn.lossyScale;
                HazardParts.DropColliders(copy);
                // the works keep turning what is not there any more
                foreach (Renderer r in worn.GetComponentsInChildren<Renderer>(true))
                    r.enabled = false;
            }
            else
            {
                HazardParts.Box(hand, "Hand", new Vector3(0f, HandLength * 0.5f, 0f), new Vector3(0.36f, HandLength, 0.12f), OldTownModels.Brass);
                HazardParts.Box(hand, "Tip", new Vector3(0f, HandLength, 0f), new Vector3(0.7f, 0.5f, 0.14f), OldTownModels.Brass);
            }
            // turns over on the way and sticks with its tip in the ground
            turnTo = Quaternion.FromToRotation(Tip(), new Vector3(0.28f, -1f, 0.2f).normalized);

            var catalog = Resources.Load<ItemCatalog>("ItemCatalog");
            List<string> ids = Roll(random);
            for (int i = 0; i < ids.Count; i++)
            {
                if (catalog == null || !catalog.TryGet(ids[i], out ItemDefinition item))
                    continue;
                Vector3 to = Landing(i, random);
                if (!QuarryModels.Stand(to, 2f, out Vector3 ground))
                    ground = to;
                gears.Add(new Gear { Item = item, From = from + new Vector3((i % 3 - 1) * 0.8f, 0f, -0.4f), To = ground, Start = WarnSeconds + GearsFrom + i * GearEvery });
            }
            OldTownSounds.PlayFlat("hand_creak", 0.7f);
            return true;
        }

        // From its axle towards its end, as it hangs now.
        Vector3 Tip()
        {
            Renderer look = hand.GetComponentInChildren<Renderer>();
            Vector3 d = look != null ? look.bounds.center - from : Vector3.up;
            return d.sqrMagnitude > 0.01f ? d.normalized : Vector3.up;
        }

        public void Tick(float dt)
        {
            if (!Running)
                return;
            t += dt;
            if (!down)
            {
                mark.ShowDisc(Place, Radius, t / WarnSeconds);
                float u = Mathf.Clamp01((t - WarnSeconds + FallSeconds) / FallSeconds);
                // hangs askew first, then it comes down faster and faster
                hand.SetPositionAndRotation(Vector3.Lerp(from, Place + Vector3.up * (HandLength * 0.8f), u * u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * 1.5f),
                    Quaternion.Slerp(Quaternion.identity, turnTo, Mathf.Max(u, Mathf.Clamp01(t) * 0.12f)));
                if (t >= WarnSeconds)
                    Land();
            }
            foreach (Gear gear in gears)
                Fall(gear);
            if (t >= Seconds)
                Running = false;
        }

        void Land()
        {
            down = true;
            mark.Hide();
            CombatFx.Shake(0.6f * QuarryModels.Near(Place, 34f));
            QuarryPuffs.Burst(Place, 2f, OldTownDirector.Dust, 8, 1.8f);
            OldTownSounds.Play("hand_impact", Place);
            NoiseBus.Emit(Place, NoiseBus.Explosion);
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || !World.Storeys.Same(QuarryModels.Feet(body), Place.y))
                    continue;
                Vector3 d = body.transform.position - Place;
                d.y = 0f;
                bool boss = QuarryModels.IsBoss(body);
                if (d.magnitude > Radius || !strike.Strike(body, body.Team == Team.Player ? PlayerHit : boss ? BossHit : EnemyHit) || body == null || body.IsDead || boss)
                    continue;
                KnockbackReceiver.Throw(body.gameObject, (d.sqrMagnitude > 0.01f ? d.normalized : Vector3.back) * Shove);
            }
            Destructible.BlastAll(Place + Vector3.up * 0.2f, EnemyHit, Radius, strike.gameObject);
        }

        void Fall(Gear gear)
        {
            float u = (t - gear.Start) / GearFall;
            if (gear.Down || u < 0f)
                return;
            if (gear.Look == null)
            {
                gear.Look = QuarryModels.Empty("Gear", parent, gear.From);
                HazardParts.Box(gear.Look, "Wheel", Vector3.zero, new Vector3(0.5f, 0.1f, 0.5f), OldTownModels.Brass);
                HazardParts.Box(gear.Look, "Teeth", Vector3.zero, new Vector3(0.5f, 0.09f, 0.5f), OldTownModels.Brass).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            }
            float along = Mathf.Clamp01(u);
            gear.Look.SetPositionAndRotation(Vector3.Lerp(gear.From, gear.To, along) + Vector3.up * (Mathf.Sin(along * Mathf.PI) * 2f + 0.1f), Quaternion.Euler(t * 500f, t * 340f, 0f));
            if (u < 1f)
                return;
            gear.Down = true;
            Object.Destroy(gear.Look.gameObject);
            LootPickup.SpawnDropped(gear.Item, 1, gear.To, 0.3f);
            CombatFx.Sparkle(gear.To + Vector3.up * 0.3f);
            OldTownSounds.Play("gear_drop", gear.To);
        }

        public void Stop() => mark.Hide();

        public void Destroy() => mark.Destroy();
    }
}
