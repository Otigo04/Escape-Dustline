using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Raid
{
    // The call of the ghost liner as a timetable, without a scene.
    public static class LinerCall
    {
        public const float FogSeconds = 8f, GlideSeconds = 20f, GangwaySeconds = 2f, StaySeconds = 60f, LeaveSeconds = 20f;
        public const float HalfLength = 30f, HalfWidth = 6f;
        // before she casts off: she sounds her horn three times
        public static readonly float[] Horns = { 15f, 10f, 5f };
        // the way over the edge of the quay, to each side of its middle, and how far inland it reaches
        public const float GateHalf = 1.4f, GateDeep = 2.4f;

        public static readonly StreetCourse Course = new StreetCourse(HarborLayout.LinerCourse, 8f, HalfLength, HalfWidth);

        public static float MoorsAt => FogSeconds + GlideSeconds;
        public static float OpensAt => MoorsAt + GangwaySeconds;
        public static float ClosesAt => OpensAt + StaySeconds;
        public static float SailsAt => ClosesAt + GangwaySeconds;
        public static float Seconds => SailsAt + LeaveSeconds;

        public static float QuayZ => HarborPlan.Basin.yMax;

        // 0 out at sea, 1 at the quay
        public static float Near(float t)
        {
            if (t < MoorsAt)
            {
                float u = Mathf.Clamp01((t - FogSeconds) / GlideSeconds);
                return 1f - (1f - u) * (1f - u);
            }
            float v = Mathf.Clamp01((t - SailsAt) / LeaveSeconds);
            return 1f - v * v;
        }

        // her middle, her deck at the height of the quay
        public static Vector3 At(float near)
        {
            Vector3 p = Vector3.Lerp(Course.Point(near * Course.Length), HarborLayout.LinerBerth.at, Mathf.InverseLerp(0.9f, 1f, near));
            return new Vector3(p.x, 0f, p.z);
        }

        // how far she is turned from lying along x
        public static float YawAt(float near)
        {
            Vector3 way = Course.Way(Mathf.Max(0.6f, near * Course.Length));
            return Mathf.LerpAngle(-Mathf.Atan2(way.z, way.x) * Mathf.Rad2Deg, HarborLayout.LinerBerth.yaw, Mathf.InverseLerp(0.75f, 1f, near));
        }

        // Is somebody on her, or on the gangway over the water, while she lies there?
        public static bool Aboard(Vector3 at) => at.z < QuayZ + 0.4f && Mathf.Abs(at.x - HarborLayout.LinerBerth.at.x) < HalfLength + 1f && at.z > HarborLayout.LinerBerth.at.z - HalfWidth - 1f;
    }

    // Nobody is at the wheel: fog, a bell, and a white steamer with warm windows glides in without a sound and lies at the
    // north quay for a minute. A waltz plays, the tables on the promenade deck are laid, the best cases of the harbor stand
    // between them. She sounds her horn three times; whoever is still aboard then finds himself back on the quay, with
    // everything he dropped. She comes once.
    public sealed class GhostLiner
    {
        const string Ship = "liner";
        const float WaltzEvery = 8f, BellEvery = 3f, WallHigh = 2.4f;
        // the captain's dinner. Ids of the item catalog.
        static readonly string[] Dinner = { "silver_cutlery", "music_box", "pearl_necklace", "perfume_bottle" };

        // where things may stand on her deck, from her middle; the first free ones are taken
        static readonly Vector2[] tables =
        {
            new Vector2(8f, -4.7f), new Vector2(-6f, -4.7f), new Vector2(20f, -3.8f), new Vector2(-16f, -4.7f), new Vector2(12f, 4.7f), new Vector2(0f, 4.7f), new Vector2(24f, 0f), new Vector2(-24f, 0f), new Vector2(-10f, 4.7f)
        };

        readonly Transform parent;
        readonly HarborSky sky = new HarborSky(new Color(0.72f, 0.82f, 0.9f), 0.5f);
        readonly List<Collider> own = new List<Collider>(), edge = new List<Collider>();
        Transform ship, gangway;
        Quaternion gangwayDown;
        Collider guest;
        float t, nextWaltz, nextBell, nextMist, gate;
        int horns;
        bool used, open, stocked;

        public bool Running { get; private set; }
        public bool Moored => Running && t >= LinerCall.OpensAt && t < LinerCall.ClosesAt;
        public float Left => Running ? Mathf.Max(0f, LinerCall.ClosesAt - t) : 0f;
        public float ArrivesIn => Running ? Mathf.Max(0f, LinerCall.OpensAt - t) : 0f;
        public static Vector3 Beside => HarborLayout.LinerGangway + new Vector3(0f, 0f, 3f);

        public GhostLiner(Transform parent) => this.parent = parent;

        public static IEnumerable<string> Things() => Dinner;

        public bool Begin()
        {
            if (used)
                return false;
            used = Running = true;
            t = nextBell = 0f;
            horns = 0;
            gate = HarborLayout.LinerGangway.x;
            ship = HarborModels.Make(HarborContent.Liner, parent, Vector3.zero, 0f, true) ?? Plain();
            gangway = HarborModels.Part(ship, "Anim_Gangway");
            if (gangway != null)
                gangwayDown = gangway.localRotation;
            Hull();
            foreach (Collider c in ship.GetComponentsInChildren<Collider>(true))
                if (c.enabled)
                    own.Add(c);
            Solid(false);
            // as one thing for the camera, or she hides the quay behind her
            ship.gameObject.AddComponent<CameraRig.FadeGroup>();
            CheckpointModels.NoShadow(ship);
            ship.gameObject.SetActive(false);
            HarborSounds.PlayFlat(HarborSounds.LinerBell, 0.7f, 0.8f);
            return true;
        }

        Transform Plain()
        {
            Transform made = QuarryModels.Empty("Ghost Liner", parent, Vector3.zero);
            HazardParts.Box(made, "Hull", new Vector3(0f, -0.83f, 0f), new Vector3(59f, 1.6f, 11.6f), HarborModels.White);
            HazardParts.Box(made, "Stripe", new Vector3(0f, -0.5f, 0f), new Vector3(59.1f, 0.2f, 11.7f), HarborModels.Coral);
            var house = HazardParts.Box(made, "House", new Vector3(0f, 1.6f, 0f), new Vector3(36f, 3.2f, 6f), HarborModels.White);
            house.gameObject.AddComponent<BoxCollider>();
            HazardParts.Box(made, "Upper", new Vector3(-2f, 4.4f, 0f), new Vector3(26f, 2.4f, 5f), HarborModels.White);
            for (int i = 0; i < 9; i++)
                HazardParts.Box(made, "Light_Windows", new Vector3(-16f + i * 4f, 1.9f, -3.01f), new Vector3(1.6f, 1f, 0.08f), HarborModels.Window, true);
            foreach (float x in new[] { -9f, 1f })
                HazardParts.Box(made, "Funnel", new Vector3(x, 8f, 0f), new Vector3(2.4f, 5f, 2.4f), HarborModels.Coral);
            return made;
        }

        // What carries and holds the guests, whatever the model brings along: a deck, a wall around it that is open where the
        // gangway is, and the gangway itself between two rails.
        void Hull()
        {
            float middle = HarborLayout.LinerBerth.at.x, side = LinerCall.HalfWidth, half = LinerCall.HalfLength, at = gate - middle;
            float quay = LinerCall.QuayZ - HarborLayout.LinerBerth.at.z;
            Block("Deck", new Vector3(0f, -0.5f, 0f), new Vector3(half * 2f, 1f, side * 2f));
            Block("Rail South", new Vector3(0f, WallHigh * 0.5f, -side), new Vector3(half * 2f, WallHigh, 0.3f));
            foreach (float end in new[] { -1f, 1f })
            {
                Block("Rail End", new Vector3(end * half, WallHigh * 0.5f, 0f), new Vector3(0.3f, WallHigh, side * 2f));
                float from = at + end * LinerCall.GateHalf, to = end * half;
                Block("Rail North", new Vector3((from + to) * 0.5f, WallHigh * 0.5f, side), new Vector3(Mathf.Abs(to - from), WallHigh, 0.3f));
                Block("Gangway Rail", new Vector3(from + end * 0.1f, WallHigh * 0.5f, (side + quay) * 0.5f), new Vector3(0.2f, WallHigh, quay - side + 0.7f));
            }
            Block("Gangway Floor", new Vector3(at, -0.48f, (side + quay) * 0.5f), new Vector3(LinerCall.GateHalf * 2f, 1f, quay - side + 1.6f));
            // seen as well, when the model has none
            if (gangway == null)
                HazardParts.Box(ship, "Planks", new Vector3(at, 0f, (side + quay) * 0.5f), new Vector3(LinerCall.GateHalf * 2f, 0.07f, quay - side + 1.6f), HarborModels.Wood);
        }

        void Block(string name, Vector3 center, Vector3 size)
        {
            var box = QuarryModels.Empty(name, ship, ship.TransformPoint(center)).gameObject.AddComponent<BoxCollider>();
            box.size = size;
        }

        // She carries nobody while she moves.
        void Solid(bool on)
        {
            foreach (Collider c in own)
                if (c != null)
                    c.enabled = on;
        }

        public void Tick(float dt, Health player, HarborLanding ground, EventLoot loot)
        {
            sky.Tick(dt, Running && t < LinerCall.SailsAt);
            if (!Running)
                return;
            t += dt;
            Sounds();
            Mist();
            float near = LinerCall.Near(t);
            if (t >= LinerCall.FogSeconds && !ship.gameObject.activeSelf)
                ship.gameObject.SetActive(true);
            bool lies = t >= LinerCall.MoorsAt && t < LinerCall.SailsAt;
            // she nods a little while she glides, never with somebody on deck
            Vector3 at = LinerCall.At(near);
            float yaw = LinerCall.YawAt(near);
            ship.SetPositionAndRotation(at + Vector3.up * (lies ? 0f : Mathf.Sin(t * 0.8f) * 0.08f * (1f - near)), Quaternion.Euler(0f, yaw, 0f));
            if (t >= LinerCall.FogSeconds)
                HarborTraffic.Set(Ship, at, Quaternion.Euler(0f, yaw, 0f) * Vector3.right, LinerCall.HalfLength, LinerCall.HalfWidth);
            if (gangway != null)
            {
                float down = Mathf.Min(Mathf.InverseLerp(LinerCall.MoorsAt, LinerCall.OpensAt, t), Mathf.InverseLerp(LinerCall.SailsAt, LinerCall.ClosesAt, t));
                gangway.localRotation = Quaternion.Euler(-70f * (1f - Mathf.SmoothStep(0f, 1f, down)), 0f, 0f) * gangwayDown;
            }
            if (Moored)
            {
                if (!open)
                    Open(player, loot);
                Welcome(player);
            }
            else if (open)
                Close(player, ground);
            if (t < LinerCall.Seconds)
                return;
            Running = false;
            HarborTraffic.Remove(Ship);
            Object.Destroy(ship.gameObject);
        }

        void Sounds()
        {
            if (t < LinerCall.MoorsAt && t >= nextBell)
            {
                nextBell = t + BellEvery;
                HarborSounds.Play(HarborSounds.LinerBell, HarborLayout.LinerGangway, 0.8f, 0.8f);
            }
            if (Moored && t >= nextWaltz)
            {
                nextWaltz = t + WaltzEvery;
                HarborSounds.Play(HarborSounds.LinerWaltz, new Vector3(gate - 8f, 2f, HarborLayout.LinerBerth.at.z), 0.9f);
            }
            if (!Moored || horns >= LinerCall.Horns.Length || Left > LinerCall.Horns[horns])
                return;
            horns++;
            HarborSounds.Play(HarborSounds.LinerHorn, HarborLayout.LinerGangway, 1f, 0.7f);
            HarborSounds.PlayFlat(HarborSounds.LinerHorn, 0.25f, 0.7f);
            if (horns == 1)
                RaidEscalation.Announce("All visitors ashore, please");
        }

        void Mist()
        {
            if (t < nextMist || t > LinerCall.SailsAt + 8f)
                return;
            nextMist = t + 0.22f / Mathf.Max(0.3f, Profile.GraphicsApplier.Knobs.ParticleDensity);
            Vector3 middle = HarborLayout.LinerBerth.at;
            var at = new Vector3(middle.x + Random.Range(-34f, 34f), HarborPlan.WaterY + 0.4f, middle.z + Random.Range(-14f, 4f));
            HarborSpray.One(at, new Vector3(0.6f, 0.05f, 0.1f), HarborModels.Mist, Random.Range(5f, 8f), 7f);
        }

        // The gangway is down. The edge of the quay lets the player through there, and only there.
        void Open(Health player, EventLoot loot)
        {
            open = true;
            Solid(true);
            Physics.SyncTransforms();
            HarborSounds.Play(HarborSounds.Gangway, HarborLayout.LinerGangway);
            edge.Clear();
            var middle = new Vector3(gate, 1f, LinerCall.QuayZ);
            foreach (Collider c in Physics.OverlapBox(middle, new Vector3(LinerCall.GateHalf - 0.1f, 0.7f, LinerCall.GateDeep), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                if (!own.Contains(c) && c.GetComponentInParent<Health>() == null)
                    edge.Add(c);
            guest = player != null ? player.GetComponent<CharacterController>() : null;
            if (stocked)
                return;
            stocked = true;
            string[] load = { EventLoot.Weapons, EventLoot.Weapons, EventLoot.Crate };
            int placed = 0;
            bool spilled = false;
            foreach (Vector2 table in tables)
            {
                Vector3 at = ship.TransformPoint(new Vector3(table.x, 0f, table.y));
                if (!ForestBodies.HasRoom(at + Vector3.up * 0.05f))
                    continue;
                if (placed < load.Length)
                {
                    loot.Make(load[placed++], at, Quaternion.Euler(0f, 180f, 0f), ship);
                    CombatFx.Sparkle(at + Vector3.up * 0.6f);
                    continue;
                }
                spilled = true;
                LuggageLook.Spill(at, Dinner);
                break;
            }
            if (!spilled)
                LuggageLook.Spill(ship.TransformPoint(new Vector3(gate - ship.position.x, 0f, LinerCall.HalfWidth - 1.6f)), Dinner);
        }

        // Through the edge as long as he is between the rails or aboard. Everywhere else it holds him as always.
        void Welcome(Health player)
        {
            if (player == null)
                return;
            Vector3 at = player.transform.position;
            Let(!player.IsDead && !HarborBoats.Riding && (LinerCall.Aboard(at) || Mathf.Abs(at.x - gate) < LinerCall.GateHalf - 0.3f && Mathf.Abs(at.z - LinerCall.QuayZ) < LinerCall.GateDeep));
        }

        bool letting;

        void Let(bool through)
        {
            if (through == letting)
                return;
            letting = through;
            if (guest == null)
                return;
            foreach (Collider c in edge)
                if (c != null)
                    Physics.IgnoreCollision(guest, c, through);
        }

        // Everybody ashore, and what lies on her deck as well.
        void Close(Health player, HarborLanding ground)
        {
            open = false;
            Vector3 foot = ground.Find(HarborLayout.LinerGangway + Vector3.forward, 0.6f);
            if (player != null && !player.IsDead && !HarborBoats.Riding && LinerCall.Aboard(player.transform.position))
            {
                QuarryModels.PutDown(player.transform, foot);
                CombatFx.Sparkle(foot + Vector3.up);
            }
            Let(false);
            for (int i = LootPickup.Active.Count - 1; i >= 0; i--)
            {
                LootPickup thing = LootPickup.Active[i];
                if (thing != null && LinerCall.Aboard(thing.transform.position))
                    thing.transform.position += foot + new Vector3(i % 5 * 0.7f - 1.4f, 0f, 1.2f + i % 3 * 0.7f) - new Vector3(thing.transform.position.x, 0f, thing.transform.position.z);
            }
            // she takes along what nobody took
            foreach (LootContainer box in ship.GetComponentsInChildren<LootContainer>())
                box.enabled = false;
            Solid(false);
            HarborSounds.Play(HarborSounds.Gangway, HarborLayout.LinerGangway, 0.8f, 0.9f);
        }

        public void Stop() => HarborTraffic.Remove(Ship);

        public void Destroy() => sky.Destroy();
    }
}
