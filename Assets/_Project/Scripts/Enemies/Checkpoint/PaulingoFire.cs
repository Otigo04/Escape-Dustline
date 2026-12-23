using System.Collections.Generic;
using Dustline.Audio;
using Dustline.Characters;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Enemies
{
    // Everything that burns in the fight with Paulingo: bottles in the air, places on the ground, lines and the ring. It is
    // his, but stands on its own, so a bottle that is in the air lands whatever happens to him. When he falls or the player
    // is gone, all of it goes out (Clear). What may burn where is decided in PaulingoPools.
    public sealed class PaulingoFire : MonoBehaviour
    {
        // every half second in a fire
        public const float BurnEvery = 0.5f, BurnDamage = 6f, RingDamage = 18f;
        const float SmallRadius = 1.2f, SmallSeconds = 2f, FlashSeconds = 0.55f, FadeSeconds = 0.7f;
        const int RingPlaces = 120;
        // whoever steps back over the edge of the plaza is still within his throw
        public const float Beyond = 6f;

        sealed class Bottle
        {
            public GroundMark Ring;
            public Transform Model;
            public Vector3 From, To, At;
            public float Leaves, Lands, Radius, Damage, PoolSeconds, High;
            public bool Flies;
        }

        sealed class Spot
        {
            public Transform Model;
            public float Born, Until, Radius, Lift;
        }

        // A line and what is seen of it.
        sealed class Trail
        {
            public readonly PaulingoLine Line = new PaulingoLine();
            public PaulingoStrip Strip;
            public float Half, High;
        }

        readonly List<Bottle> bottles = new List<Bottle>();
        readonly Spot[] spots = new Spot[PaulingoPools.Most];
        readonly List<Spot> flashes = new List<Spot>();
        readonly PaulingoPools pools = new PaulingoPools();
        readonly Dictionary<Health, float> burnt = new Dictionary<Health, float>();
        readonly List<Vector3> ringAt = new List<Vector3>(RingPlaces);
        readonly Trail petrol = new Trail { Half = PaulingoMath.LineHalf, High = 1.2f }, steps = new Trail { Half = 0.8f, High = 1f }, tracks = new Trail { Half = 0.9f, High = 1.1f };
        Trail[] trails;
        PaulingoStrip ring;
        ParticleSystem embers, smoke, water;
        GameObject look, source;
        Faction side;
        PaulingoArena arena;
        Health player;
        float size, ringStart, ringGap, nextEmber;
        bool ringOn;

        // times the damage: he gets stronger
        public float Power { get; set; } = 1f;
        public PaulingoLine Petrol => petrol.Line;
        public PaulingoLine Steps => steps.Line;
        public PaulingoLine Tracks => tracks.Line;
        public bool RingRuns => ringOn;

        public static PaulingoFire Create(GameObject bottle, float scale, GameObject owner, in PaulingoArena arena)
        {
            var fire = new GameObject("Paulingo Fire").AddComponent<PaulingoFire>();
            fire.look = bottle;
            fire.size = CharacterVisual.ModelScale * scale;
            fire.source = owner;
            fire.arena = arena;
            fire.trails = new[] { fire.petrol, fire.steps, fire.tracks };
            // one of each for the whole fight, and never more than this together
            fire.embers = AbilityFx.Puffs("Embers", fire.transform, true, AbilityFx.Heat, 0.15f, 0.9f, 0f, 80);
            fire.smoke = AbilityFx.Puffs("Smoke", fire.transform, false, new Color(0.24f, 0.23f, 0.25f, 0.8f), 3f, 1.5f, 0f, 45);
            fire.water = AbilityFx.Puffs("Spray", fire.transform, false, new Color(0.8f, 0.92f, 1f, 0.6f), 0.7f, 0.7f, 0f, 45);
            foreach (ParticleSystem system in new[] { fire.embers, fire.smoke, fire.water })
                system.Play();
            return fire;
        }

        public void For(Faction faction, Health target)
        {
            side = faction;
            if (target != null)
                player = target;
        }

        // ----- bottles -----

        // seconds: until it lands. poolSeconds 0: it only flares up. high: times the ordinary arc.
        public void Throw(Vector3 from, Vector3 to, float seconds, float radius, float damage, float poolSeconds, float scale = 1f, float high = 1f)
        {
            // not into the river, not onto the roofs
            if (!arena.Inside(to, -Beyond))
                return;
            Bottle bottle = null;
            foreach (Bottle b in bottles)
                if (!b.Flies)
                    bottle = b;
            if (bottle == null)
            {
                bottle = new Bottle { Ring = GroundMark.Disc(AbilityFx.Danger), Model = Copy() };
                bottles.Add(bottle);
            }
            bottle.From = bottle.At = from;
            bottle.To = to;
            bottle.Leaves = Time.time;
            bottle.Lands = Time.time + Mathf.Max(0.1f, seconds);
            bottle.Radius = radius;
            bottle.Damage = damage;
            bottle.PoolSeconds = poolSeconds;
            bottle.High = high;
            bottle.Flies = true;
            bottle.Model.localScale = Vector3.one * (size * scale);
            bottle.Model.gameObject.SetActive(true);
        }

        Transform Copy()
        {
            // the second one is a copy of the first: they share their mesh
            if (bottles.Count > 0)
                return Instantiate(bottles[0].Model.gameObject, transform).transform;
            Transform made = new GameObject("Bottle").transform;
            made.SetParent(transform, false);
            if (look != null)
                Model(look, made);
            else
                EnemyAccents.Part(made, "Glass", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.12f, 0.15f, 0.12f), new Color(0.25f, 0.42f, 0.29f));
            return made;
        }

        // A model without colliders whose many colors are one draw call.
        public static void Model(GameObject model, Transform parent)
        {
            if (model == null)
                return;
            GameObject copy = Instantiate(model, parent);
            foreach (Collider c in copy.GetComponentsInChildren<Collider>(true))
                Destroy(c);
            CharacterBake.Bake(parent, new List<Renderer>(copy.GetComponentsInChildren<Renderer>(true)), null);
        }

        // The one in the air that is shot at, or -1. Only on its way down: it has to be seen first.
        public int Shot(Vector3 muzzle, Vector3 aim, float range, float toBody)
        {
            int best = -1;
            float least = float.MaxValue;
            for (int i = 0; i < bottles.Count; i++)
            {
                Bottle b = bottles[i];
                if (!b.Flies || Mathf.InverseLerp(b.Leaves, b.Lands, Time.time) < PaulingoMath.FlyingFrom)
                    continue;
                Vector3 to = b.At - muzzle;
                to.y = 0f;
                float angle = Vector3.Angle(aim, to);
                if (to.magnitude > range || to.magnitude < 0.6f || angle >= least || !PaulingoMath.MeansBottle(angle, toBody))
                    continue;
                least = angle;
                best = i;
            }
            return best;
        }

        public Vector3 BottleAt(int i) => bottles[i].At;

        // Burst in the air: only a little of it comes down.
        public void Burst(int i)
        {
            Bottle b = bottles[i];
            if (!b.Flies)
                return;
            End(b);
            for (int k = 0; k < 6; k++)
                CombatFx.Flame(b.At + Random.insideUnitSphere * 0.4f, 0.9f);
            Glass(b.At);
            Burn(new Vector3(b.At.x, b.To.y, b.At.z), SmallRadius, SmallSeconds);
        }

        void End(Bottle b)
        {
            b.Flies = false;
            b.Ring.Hide();
            b.Model.gameObject.SetActive(false);
        }

        void Glass(Vector3 at, float volume = 0.8f) => Sound("paulingo_bottle", "impact_glass", at, Random.Range(0.85f, 1.1f), volume);

        void Fly(Bottle b, float now)
        {
            if (now >= b.Lands)
            {
                End(b);
                AbilityFx.HurtCircle(b.To, b.Radius, b.Damage, source, side);
                Glass(b.To);
                if (b.PoolSeconds > 0f && !ringOn && Burn(b.To, b.Radius, b.PoolSeconds))
                    CombatFx.FireBurst(b.To, b.Radius);
                else
                    Flash(b.To, b.Radius);
                return;
            }
            float t = Mathf.InverseLerp(b.Leaves, b.Lands, now);
            Vector3 p = PaulingoMath.Arc(b.From, b.To, t);
            p.y += (b.High - 1f) * 4f * PaulingoMath.ArcHeight * t * (1f - t);
            b.At = p;
            b.Model.SetPositionAndRotation(p, Quaternion.Euler(540f * t, 60f, 0f));
            b.Ring.ShowDisc(b.To, b.Radius, t);
        }

        // ----- places -----

        // False: it would close the player in, so it does not stay.
        public bool Burn(Vector3 ground, float radius, float seconds)
        {
            if (!arena.Inside(ground, -Beyond))
                return false;
            int i = pools.Add(ground, radius, seconds, Time.time, player != null ? player.transform.position : ground, arena);
            if (i < 0)
                return false;
            Spot spot = spots[i] ??= NewSpot(i, 0.015f + 0.004f * i);
            Light(spot, ground, radius, seconds);
            Sound("paulingo_fire", "field_fire", ground, 1f, 0.45f);
            return true;
        }

        // A flame for a moment.
        public void Flash(Vector3 ground, float radius)
        {
            Spot spot = null;
            foreach (Spot s in flashes)
                if (Time.time >= s.Until)
                    spot = s;
            if (spot == null)
                flashes.Add(spot = NewSpot(flashes.Count, 0.012f));
            Light(spot, ground, radius, FlashSeconds);
            for (int k = 0; k < 3; k++)
                CombatFx.Flame(ground + new Vector3(Random.Range(-0.5f, 0.5f) * radius, 0.4f, Random.Range(-0.5f, 0.5f) * radius), 1.1f);
        }

        Spot NewSpot(int i, float lift)
        {
            var go = new GameObject("Fire");
            go.transform.SetParent(transform, false);
            PaulingoFlames.Show(go, PaulingoFlames.Pool(i));
            return new Spot { Model = go.transform, Lift = lift };
        }

        static void Light(Spot spot, Vector3 ground, float radius, float seconds)
        {
            // its own height keeps it apart from the others
            spot.Model.position = new Vector3(ground.x, ground.y + spot.Lift, ground.z);
            spot.Born = Time.time;
            spot.Until = Time.time + seconds;
            spot.Radius = radius;
            spot.Model.gameObject.SetActive(true);
            Flicker(spot, Time.time);
        }

        static void Flicker(Spot spot, float now)
        {
            float age = now - spot.Born, left = spot.Until - now;
            float k = Mathf.Clamp01(age / 0.18f) * Mathf.Clamp01(left / FadeSeconds + 0.25f);
            float high = (1.15f + 0.22f * Mathf.Sin(now * 11f + spot.Born * 7f) + 0.13f * Mathf.Sin(now * 23f)) * k;
            spot.Model.localScale = new Vector3(spot.Radius, Mathf.Max(0.05f, high), spot.Radius);
        }

        // ----- the ring -----

        public void StartRing(float gap)
        {
            // all other fire goes into it, so nothing lies in its gaps
            pools.Clear();
            ringOn = true;
            ringStart = Time.time;
            ringGap = gap;
        }

        void Ring(float now)
        {
            float age = now - ringStart;
            if (PaulingoMath.RingOver(age))
            {
                ringOn = false;
                ring?.Hide();
                return;
            }
            float r = PaulingoMath.RingRadius(arena, age);
            ringAt.Clear();
            for (int i = 0; i < RingPlaces; i++)
                ringAt.Add(arena.Centre + PowdermanMath.Turned(Vector3.forward, i * 360f / RingPlaces) * r);
            float ground = Floor(arena.Centre.y);
            for (int i = 0; i < RingPlaces; i++)
                ringAt[i] = new Vector3(ringAt[i].x, ground, ringAt[i].z);
            ring ??= new PaulingoStrip("Ring of Fire", RingPlaces, 0.058f, true);
            // before it burns it shines, so everybody sees where the gaps are
            bool burns = age >= PaulingoMath.RingWarn;
            ring.Show(ringAt, RingPlaces, PaulingoMath.RingHalf, i => Open(i) ? Color.clear : burns ? PaulingoFlames.Glow : Pulse(now), i => Open(i) ? 0f : burns ? 1.5f : 0.15f);
            bool Open(int i) => PaulingoMath.InGap(i * 360f / RingPlaces, age, ringGap);
        }

        float Floor(float fallback) => player != null ? AbilityFx.GroundUnder(player.transform).y : fallback;

        static Color Pulse(float now)
        {
            Color c = PaulingoFlames.Shine;
            c.a *= 0.65f + 0.35f * Mathf.Sin(now * 18f);
            return c;
        }

        // ----- always -----

        void Update()
        {
            float now = Time.time;
            foreach (Bottle b in bottles)
                if (b.Flies)
                    Fly(b, now);
            for (int i = 0; i < spots.Length; i++)
                if (spots[i] != null && spots[i].Model.gameObject.activeSelf)
                {
                    if (!pools.Burns(i, now))
                        spots[i].Model.gameObject.SetActive(false);
                    else
                        Flicker(spots[i], now);
                }
            foreach (Spot flash in flashes)
                if (flash.Model.gameObject.activeSelf)
                {
                    if (now >= flash.Until)
                        flash.Model.gameObject.SetActive(false);
                    else
                        Flicker(flash, now);
                }
            foreach (Trail trail in trails)
                Draw(trail, now);
            if (ringOn)
                Ring(now);
            Hurt(now);
            Glimmer(now);
        }

        void Draw(Trail trail, float now)
        {
            PaulingoLine line = trail.Line;
            if (line.Count < 2 || line.Lit && line.Over(now))
            {
                // a single place that burns already is the beginning of one
                if (line.Count >= 2)
                    line.Clear();
                trail.Strip?.Hide();
                return;
            }
            trail.Strip ??= new PaulingoStrip("Burning Line", PaulingoLine.Longest, trail == petrol ? 0.053f : trail == steps ? 0.055f : 0.057f);
            trail.Strip.Show(line.Points, line.Count, trail.Half,
                i => line.Burns(i, now) ? PaulingoFlames.Glow : !line.Wet(i, now) ? PaulingoFlames.Scorch : trail != petrol ? Color.clear : line.Lit ? Pulse(now) : PaulingoFlames.Wet,
                i => line.Burns(i, now) ? trail.High * Mathf.Clamp01(line.Left(i, now) / 0.4f) : 0f);
        }

        // Whoever stands in a flame. One flame at a time, whatever burns there.
        void Hurt(float now)
        {
            IReadOnlyList<Health> all = Health.Active;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                if (i >= all.Count)
                    continue;
                Health victim = all[i];
                if (victim.IsDead || victim.gameObject == source || burnt.TryGetValue(victim, out float again) && now < again)
                    continue;
                Vector3 at = victim.transform.position;
                bool inRing = ringOn && PaulingoMath.RingHits(arena, now - ringStart, ringGap, at);
                if (!inRing && pools.At(at, now) < 0 && !OnLine(at, now))
                    continue;
                Vector3 ground = AbilityFx.GroundUnder(victim.transform);
                if (AbilityFx.Hurt(victim, ground, (inRing ? RingDamage : BurnDamage) * Power, source, side))
                    burnt[victim] = now + (inRing ? PaulingoMath.RingAgain : BurnEvery);
            }
        }

        bool OnLine(Vector3 at, float now)
        {
            foreach (Trail trail in trails)
                if (trail.Line.Lit && trail.Line.Hits(at, now, trail.Half))
                    return true;
            return false;
        }

        void Glimmer(float now)
        {
            if (now < nextEmber)
                return;
            nextEmber = now + 0.03f;
            int i = Random.Range(0, spots.Length);
            if (spots[i] != null && pools.Burns(i, now))
                Ember(spots[i].Model.position + new Vector3(Random.Range(-0.7f, 0.7f) * spots[i].Radius, 0.4f, Random.Range(-0.7f, 0.7f) * spots[i].Radius));
            else if (ringOn && ringAt.Count > 0 && now - ringStart > PaulingoMath.RingWarn)
                Ember(ringAt[Random.Range(0, ringAt.Count)] + Vector3.up * 0.6f);
        }

        public void Ember(Vector3 at) => Puff(embers, at, new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(1.2f, 2.4f), Random.Range(-0.4f, 0.4f)));

        public void Smoke(Vector3 at, int amount, float spread)
        {
            for (int i = 0; i < amount; i++)
                Puff(smoke, at + new Vector3(Random.Range(-spread, spread), Random.Range(0.2f, 1.9f), Random.Range(-spread, spread)), Vector3.up * 0.4f);
        }

        public void Spray(Vector3 at, Vector3 way) => Puff(water, at, way);

        static void Puff(ParticleSystem system, Vector3 at, Vector3 way)
        {
            if (system != null)
                system.Emit(new ParticleSystem.EmitParams { position = at, velocity = way }, 1);
        }

        // Water: everything within reach hisses out.
        public void PutOut(Vector3 at, float radius)
        {
            pools.PutOut(at, radius, Time.time);
            foreach (Trail trail in trails)
                trail.Line.PutOut(at, radius);
        }

        // Nothing burns any more, nothing comes down any more.
        public void Clear()
        {
            pools.Clear();
            foreach (Trail trail in trails)
            {
                trail.Line.Clear();
                trail.Strip?.Hide();
            }
            ringOn = false;
            ring?.Hide();
            foreach (Bottle b in bottles)
                End(b);
            foreach (Spot flash in flashes)
            {
                flash.Until = 0f;
                flash.Model.gameObject.SetActive(false);
            }
            burnt.Clear();
        }

        void OnDestroy()
        {
            foreach (Bottle b in bottles)
                b.Ring.Destroy();
            foreach (Trail trail in trails ?? System.Array.Empty<Trail>())
                trail.Strip?.Destroy();
            ring?.Destroy();
            foreach (MeshFilter filter in GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null && filter.sharedMesh.name == "Burning Pool")
                    Destroy(filter.sharedMesh);
        }

        // Until it is recorded, an older sound takes its place.
        public static void Sound(string id, string standIn, Vector3 at, float pitch = 1f, float volume = 1f)
        {
            AudioService service = AudioService.Instance;
            bool there = service != null && service.Find(id) != null;
            Sfx.Play(there ? id : standIn, at, volume, there ? 1f : pitch);
        }
    }
}
