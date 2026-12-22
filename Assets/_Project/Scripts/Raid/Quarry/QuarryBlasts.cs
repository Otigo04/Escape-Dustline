using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // The blasts that open the mountain: four ways lie under rubble, one after the other is blasted free (BlastClock). The way
    // is part of the baked NavMesh all along; until its bang a carving obstacle and a wall close it. Made and driven by
    // QuarryDirector.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class QuarryBlasts : MonoBehaviour
    {
        const float Damage = 80f, Throw = 13f, DustSeconds = 5f;
        const float FlySeconds = 1.7f, NoiseRadius = 40f;
        const float LampBlink = 0.35f, SirenWithin = 45f;

        static QuarryBlasts current;
        public static QuarryBlasts Current => current;

        sealed class Site
        {
            public QuarryLayout.BlastSite Data;
            public Transform Rubble;
            public GameObject Wall;
            public BlastMark Mark;
            public readonly List<Transform> Rocks = new List<Transform>();
            public Vector3[] Speeds;
            public Renderer[] Lamps, Sirens;
            public Transform Charges;
            public HazardZone Hand;
            public int Horns;
            // since the bang, negative before
            public float Flying = -1f;
        }

        Site[] sites;
        BlastClock clock;
        bool over;

        // after the bang, when the way is free
        public event System.Action<string> Blasted;
        // a charge begins to count
        public event System.Action<string> Lit;

        public int Opened => clock != null ? clock.Opened : 0;
        public bool AnyCounting => clock != null && clock.Counting >= 0;
        public int Count => sites.Length;
        public string IdOf(int site) => sites[site].Data.Id;
        public BlastState StateOf(int site) => clock.State(site);
        public Vector3 PlaceOf(int site) => sites[site].Data.Center;
        public float NextIn => clock.NextIn(RaidEscalation.Elapsed);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;

        public static QuarryBlasts Create(Transform parent, int seed)
        {
            var go = new GameObject("Quarry Blasts");
            go.transform.SetParent(parent, false);
            var made = go.AddComponent<QuarryBlasts>();
            made.Build(seed);
            return made;
        }

        void Awake() => current = this;

        void OnDestroy()
        {
            if (current == this)
                current = null;
            if (sites == null)
                return;
            foreach (Site site in sites)
                site?.Mark.Destroy();
        }

        // ---------- asking and firing ----------

        int Find(string id)
        {
            for (int i = 0; sites != null && i < sites.Length; i++)
                if (sites[i].Data.Id == id)
                    return i;
            return -1;
        }

        public bool IsOpen(string id)
        {
            int i = Find(id);
            return i >= 0 && clock.State(i) == BlastState.Open;
        }

        public bool IsBuried(string id)
        {
            int i = Find(id);
            return i >= 0 && clock.State(i) == BlastState.Buried;
        }

        // Fires a charge now, in the name of the player. False when it counts already, is gone, or the raid is over.
        public bool Trigger(string id, float warnSeconds)
        {
            int i = Find(id);
            if (over || i < 0 || !clock.Light(i, warnSeconds))
                return false;
            sites[i].Hand.CreditsPlayer = true;
            Announce(i);
            return true;
        }

        // The charge whose turn it is, with the full warning (cheats).
        public bool TriggerNext()
        {
            if (over || AnyCounting)
                return false;
            for (int n = 0; n < clock.Count; n++)
            {
                int i = clock.InTurn(n);
                if (clock.State(i) != BlastState.Buried)
                    continue;
                sites[i].Hand.CreditsPlayer = false;
                if (!clock.Light(i, BlastClock.WarnSeconds))
                    return false;
                Announce(i);
                return true;
            }
            return false;
        }

        // "NORTH CUT"
        public static string NameOf(string id)
        {
            switch (id)
            {
                case QuarryLayout.NorthCut: return "NORTH CUT";
                case QuarryLayout.EastCut: return "EAST CUT";
                case QuarryLayout.FalconCut: return "FALCON CUT";
                default: return "THE VEIN";
            }
        }

        // The one line under the clock: the countdown, or the last seconds before the next warning. alarm: the player stands in it.
        public string Line(Health player, out bool alarm)
        {
            int i = clock.Counting;
            alarm = false;
            if (i < 0)
            {
                float wait = NextIn;
                return wait > 0f && wait < 30f ? "NEXT BLAST IN " + ExitRules.Clock(wait) : "";
            }
            alarm = Reaches(sites[i], player);
            return (alarm ? "GET CLEAR! " : NameOf(sites[i].Data.Id) + " BLASTS IN ") + ExitRules.Clock(clock.Left(i));
        }

        static bool Reaches(Site site, Health body) =>
            BlastClock.Reaches(site.Data.Center, QuarryLayout.BlastRadius, site.Data.LevelLow, site.Data.LevelHigh, body.transform.position, QuarryModels.Feet(body));

        // ---------- building ----------

        void Build(int seed)
        {
            sites = new Site[QuarryLayout.BlastSites.Length];
            clock = new BlastClock(seed, sites.Length);
            for (int i = 0; i < sites.Length; i++)
                sites[i] = Build(QuarryLayout.BlastSites[i]);
        }

        Site Build(QuarryLayout.BlastSite data)
        {
            var site = new Site { Data = data };
            site.Hand = QuarryModels.Hand(transform, "Blast " + data.Id);
            site.Rubble = QuarryModels.Make(data.Rubble, transform, data.RubbleAt, data.Yaw, true);
            if (site.Rubble == null)
                site.Rubble = PlainRubble(data);
            QuarryModels.Parts(site.Rubble, "Anim_Rock", site.Rocks);
            site.Speeds = new Vector3[site.Rocks.Count];

            // The wall follows the slope, the obstacle stands upright and covers all of it.
            bool ramp = data.LevelHigh > data.LevelLow;
            float rise = (data.LevelHigh - data.LevelLow) * World.Storeys.Height, length = data.Size.z;
            Transform wall = QuarryModels.Empty("Rubble Wall", transform, data.RubbleAt, data.Yaw);
            site.Wall = wall.gameObject;
            QuarryModels.Block(wall, Vector3.up * (rise * 0.5f + 1f), new Vector3(data.Size.x, rise + 2.4f, length - 0.2f));
            Transform slab = QuarryModels.Empty("Slab", wall, data.RubbleAt, data.Yaw);
            slab.localRotation = Quaternion.Euler(ramp ? -Mathf.Atan2(rise, length) * Mathf.Rad2Deg : 0f, 0f, 0f);
            slab.localPosition = Vector3.up * (rise * 0.5f + 1.2f);
            slab.gameObject.AddComponent<BoxCollider>().size = new Vector3(data.Size.x, 2.4f, length);

            Vector3 way = Quaternion.Euler(0f, data.Yaw, 0f) * Vector3.forward;
            site.Mark = new BlastMark(transform, data.Center, QuarryLayout.BlastRadius, way, length * 0.5f, rise);

            site.Charges = QuarryModels.Empty("Charges", transform, data.Center);
            var lamps = new List<Renderer>();
            foreach (Vector3 at in data.Charges)
            {
                QuarryModels.Make(QuarryContent.Charge, site.Charges, at, data.Yaw + 180f);
                MeshRenderer lamp = HazardParts.Box(site.Charges, "Charge Lamp", Vector3.zero, Vector3.one * 0.2f, QuarryModels.Red, true);
                lamp.transform.position = at - way * 0.35f + Vector3.up * 0.25f;
                lamp.enabled = false;
                lamps.Add(lamp);
            }
            site.Lamps = lamps.ToArray();
            site.Sirens = QuarryModels.Lamps("Light_Siren", data.Center, SirenWithin);
            QuarryModels.Switch(site.Sirens, false);
            return site;
        }

        // Boulders where the model is missing.
        Transform PlainRubble(QuarryLayout.BlastSite data)
        {
            Transform root = QuarryModels.Empty(data.Rubble, transform, data.RubbleAt, data.Yaw);
            float rise = (data.LevelHigh - data.LevelLow) * World.Storeys.Height;
            int rows = Mathf.Max(1, Mathf.RoundToInt(data.Size.z / 3.2f)), columns = Mathf.RoundToInt(data.Size.x / 2.4f);
            for (int row = 0; row < rows; row++)
                for (int column = 0; column < columns; column++)
                {
                    float u = (row + 0.5f) / rows, turn = (row * 7 + column * 13) * 23f;
                    Transform rock = HazardParts.Box(root, $"Anim_Rock_{row}_{column}", new Vector3((column + 0.5f) / columns * data.Size.x - data.Size.x * 0.5f, rise * u + 0.7f, (u - 0.5f) * data.Size.z),
                        new Vector3(2.6f, 1.9f, 2.9f), (row + column) % 2 == 0 ? QuarryModels.Stone : QuarryModels.StoneDark).transform;
                    rock.localRotation = Quaternion.Euler(turn % 25f, turn, turn % 17f);
                }
            return root;
        }

        // ---------- every frame ----------

        // hold: planned charges wait.
        public void Tick(float elapsed, float dt, bool hold, Health player)
        {
            int before = clock.Counting;
            int fired = clock.Tick(elapsed, dt, hold);
            // one that the plan lit
            if (before < 0 && clock.Counting >= 0)
                Announce(clock.Counting);
            for (int i = 0; i < sites.Length; i++)
            {
                if ((fired & 1 << i) != 0)
                    Bang(sites[i]);
                else if (clock.State(i) == BlastState.Counting)
                    Warn(sites[i], clock.Left(i), clock.Warning(i));
                if (sites[i].Flying >= 0f)
                    Fly(sites[i], dt);
            }
        }

        void Announce(int i)
        {
            sites[i].Horns = 0;
            RaidEscalation.Announce("BLASTING: " + NameOf(sites[i].Data.Id));
            Lit?.Invoke(sites[i].Data.Id);
        }

        void Warn(Site site, float left, float warning)
        {
            site.Mark.Show(1f - left / warning);
            bool on = Mathf.Repeat(left, LampBlink * 2f) < LampBlink;
            QuarryModels.Switch(site.Lamps, on);
            QuarryModels.Switch(site.Sirens, on);
            int horns = BlastClock.HornsBy(left, warning);
            if (horns <= site.Horns)
                return;
            // heard everywhere, louder close by
            if (site.Horns == 0)
                Audio.Sfx.PlayFlat(QuarrySounds.Siren, 0.35f + 0.45f * QuarryModels.Near(site.Data.Center, 90f));
            site.Horns = horns;
            Audio.Sfx.PlayFlat(QuarrySounds.Horn, 0.4f + 0.6f * QuarryModels.Near(site.Data.Center, 90f));
        }

        void Bang(Site site)
        {
            Vector3 at = site.Data.Center;
            float rise = (site.Data.LevelHigh - site.Data.LevelLow) * World.Storeys.Height;
            site.Mark.Hide();
            QuarryModels.Switch(site.Lamps, false);
            QuarryModels.Switch(site.Sirens, false);
            Destroy(site.Charges.gameObject);
            // the way is free at once: who is thrown into it falls on the ramp, not on the rubble
            Destroy(site.Wall);
            foreach (Collider c in site.Rubble.GetComponentsInChildren<Collider>(true))
                c.enabled = false;
            Launch(site);

            Vector3 way = Quaternion.Euler(0f, site.Data.Yaw, 0f) * Vector3.forward;
            float reach = site.Data.Size.z * 0.28f;
            for (int i = -1; i <= 1; i += 2)
                CombatFx.BigExplosion(at + way * (reach * i) + Vector3.up * (rise * 0.5f + i * rise * 0.28f + 0.5f), 5f, true);
            QuarryPuffs.Cloud(at + Vector3.up * (rise * 0.5f + 1f), 7f, QuarryPuffs.Dust, 14, DustSeconds);
            QuarryPuffs.Burst(at + Vector3.up * (rise * 0.5f + 0.6f), 5f, QuarryPuffs.Dust, 30, 2.6f);
            CombatFx.Shake(0.15f + 0.65f * QuarryModels.Near(at, 60f));
            Audio.Sfx.PlayFlat(QuarrySounds.Bang, 0.35f + 0.65f * QuarryModels.Near(at, 110f));
            Audio.Sfx.Play(QuarrySounds.Rubble, at);
            NoiseBus.Emit(at, NoiseRadius);

            Hurt(site, way);
            for (int level = site.Data.LevelLow; level <= site.Data.LevelHigh; level++)
                Destructible.BlastAll(at + Vector3.up * ((level - site.Data.LevelLow) * World.Storeys.Height + 0.2f), Damage, QuarryLayout.BlastRadius, site.Hand.gameObject);
            Blasted?.Invoke(site.Data.Id);
        }

        void Hurt(Site site, Vector3 way)
        {
            var bodies = Health.Active;
            // backwards: a body that falls may leave the list
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || !Reaches(site, body))
                    continue;
                // a dodge at the right moment saves from both
                if (!site.Hand.Strike(body, Damage) || body == null || body.IsDead || ForestBodies.IsHeld(body.transform))
                    continue;
                if (!QuarryModels.IsBoss(body))
                    KnockbackReceiver.Throw(body.gameObject, BlastMath.ThrowDirection(site.Data.Center, body.transform.position, -way) * Throw);
            }
        }

        // The big pieces fly, the rest is gone under the dust.
        void Launch(Site site)
        {
            site.Flying = 0f;
            foreach (Renderer r in site.Rubble.GetComponentsInChildren<Renderer>())
                r.enabled &= OfRock(site, r.transform);
            for (int i = 0; i < site.Rocks.Count; i++)
            {
                Vector3 away = site.Rocks[i].position - site.Data.Center;
                away.y = 0f;
                site.Speeds[i] = away.normalized * Random.Range(2f, 6f) + Vector3.up * Random.Range(6f, 11f);
            }
        }

        static bool OfRock(Site site, Transform t)
        {
            foreach (Transform rock in site.Rocks)
                if (t.IsChildOf(rock))
                    return true;
            return false;
        }

        void Fly(Site site, float dt)
        {
            site.Flying += dt;
            if (site.Flying >= FlySeconds)
            {
                site.Flying = -1f;
                Destroy(site.Rubble.gameObject);
                site.Rocks.Clear();
                return;
            }
            for (int i = 0; i < site.Rocks.Count; i++)
            {
                site.Speeds[i] += Physics.gravity * (1.2f * dt);
                Transform rock = site.Rocks[i];
                rock.position += site.Speeds[i] * dt;
                rock.Rotate(new Vector3(140f + i * 31f, 60f, 90f - i * 17f) * dt, Space.World);
                // gone before anybody asks where they landed
                if (site.Flying > FlySeconds - 0.5f)
                    rock.localScale *= Mathf.Clamp01(1f - 5f * dt);
            }
        }

        // The raid is over: nothing goes off any more.
        public void Stop()
        {
            over = true;
            foreach (Site site in sites)
            {
                site.Mark.Hide();
                QuarryModels.Switch(site.Sirens, false);
            }
        }
    }
}
