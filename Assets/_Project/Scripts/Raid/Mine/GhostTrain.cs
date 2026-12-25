using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Raid
{
    // Ghost train: a loco and four carts come out of nowhere at the blind end of the rails, bell and light ahead, roll along
    // the whole track (GhostCourse) and fade away at its end. Whoever is on the red lane then dies, only the boss does not.
    // The last cart loses its crate. Nothing of it is solid.
    public sealed class GhostTrain
    {
        const float Deadly = 5000f, BellEvery = 1.4f, RollEvery = 1.1f;

        readonly Transform root;
        readonly HazardZone hand;
        readonly GhostLane lane;
        readonly Transform[] cars = new Transform[GhostCourse.Cars];
        readonly HashSet<Health> struck = new HashSet<Health>();
        Transform crate;
        float t, nextBell, nextRoll, nextDust;
        bool dropped, built;

        public bool Running { get; private set; }
        public Vector3 Place { get; private set; }
        // beside the track in the cart yard, a good place to watch it
        public static readonly Vector3 Stand = new Vector3(5f, 0f, -42f);

        public GhostTrain(Transform parent)
        {
            root = QuarryModels.Empty("Ghost Train", parent, Vector3.zero);
            hand = QuarryModels.Hand(root, "Ghost Train Hits");
            lane = new GhostLane(root);
        }

        void Build()
        {
            if (built)
                return;
            built = true;
            for (int i = 0; i < cars.Length; i++)
            {
                cars[i] = QuarryModels.Empty(i == 0 ? "Loco" : "Cart", root, Vector3.zero);
                bool last = i == cars.Length - 1;
                // the front of the models is -z
                if (MineModels.Make(i == 0 ? MineContent.Loco : last ? MineContent.Cart : MineContent.CartOre, cars[i], Vector3.zero, 180f) == null)
                {
                    float half = GhostCourse.HalfOf(i);
                    HazardParts.Box(cars[i], "Body", new Vector3(0f, 0.8f, 0f), new Vector3(1.3f, 0.9f, half * 2f), i == 0 ? MineModels.Brass : MineModels.Rust);
                    HazardParts.Box(cars[i], "Frame", new Vector3(0f, 0.25f, 0f), new Vector3(1f, 0.3f, half * 1.7f), HazardParts.Dark);
                    if (i == 0)
                        HazardParts.Box(cars[i], "Cab", new Vector3(0f, 1.5f, -0.7f), new Vector3(1.2f, 0.8f, 1.2f), MineModels.Iron);
                }
                if (i == 0)
                {
                    HazardParts.Box(cars[i], "Head Light", new Vector3(0f, 1.2f, GhostCourse.LocoHalf + 0.03f), new Vector3(0.36f, 0.36f, 0.08f), MineModels.Ghost, true);
                    Light light = PlaceModels.Lamp(cars[i], "Ghost Light", Vector3.zero, MineModels.Ghost, 24f, 9f);
                    if (light != null)
                    {
                        light.type = LightType.Spot;
                        light.spotAngle = 62f;
                        light.innerSpotAngle = 24f;
                        light.transform.SetLocalPositionAndRotation(new Vector3(0f, 1.5f, GhostCourse.LocoHalf), Quaternion.Euler(9f, 0f, 0f));
                    }
                }
                if (last)
                    crate = HazardParts.Box(cars[i], "Load", new Vector3(0f, 1.2f, 0f), new Vector3(0.9f, 0.8f, 1.2f), MineModels.Wood).transform;
            }
        }

        public bool Begin()
        {
            if (Running)
                return false;
            Build();
            t = nextBell = nextRoll = nextDust = 0f;
            dropped = false;
            struck.Clear();
            crate.gameObject.SetActive(true);
            // it stands there already while it warns: a light in the dark
            Pose(0f);
            Place = cars[0].position;
            Running = true;
            Audio.Sfx.PlayFlat(MineSounds.TrainStart, 0.7f);
            return true;
        }

        public void Tick(float dt, EventLoot loot)
        {
            if (!Running)
                return;
            t += dt;
            float s = Mathf.Max(0f, GhostCourse.At(t));
            if (t >= nextBell && s < GhostCourse.Length)
            {
                nextBell = t + BellEvery;
                // heard on the whole map, louder close by
                Audio.Sfx.PlayFlat(MineSounds.TrainBell, 0.2f + 0.8f * QuarryModels.Near(cars[0].position, 60f), 0.8f);
            }
            float nose = Mathf.Min(GhostCourse.Length, s + GhostCourse.LocoHalf);
            if (nose < GhostCourse.Length)
                // from under the loco: it is deadly there as well
                lane.Show(s, Mathf.Min(GhostCourse.Length, nose + GhostCourse.LaneAhead));
            else
                lane.Hide();
            if (t < GhostCourse.WarnSeconds)
                return;

            Pose(s);
            Place = GhostCourse.Point(Mathf.Min(s, GhostCourse.Length));
            Roll();
            Hit(s);
            float last = s + GhostCourse.Offset(GhostCourse.Cars - 1);
            if (!dropped && last >= GhostCourse.Length - GhostCourse.DropBefore)
                Lose(loot);
            if (last < GhostCourse.Length)
                return;
            Running = false;
            lane.Hide();
        }

        // Each car grows out of the dark at the start of the track and shrinks into it at the end.
        void Pose(float s)
        {
            for (int i = 0; i < cars.Length; i++)
            {
                float at = s + GhostCourse.Offset(i), half = GhostCourse.HalfOf(i);
                // the loco is there from the beginning
                float there = Mathf.Clamp01(Mathf.Min(i == 0 ? 1f : at / half, (GhostCourse.Length - at) / half));
                bool on = there > 0.02f;
                GameObject car = cars[i].gameObject;
                if (car.activeSelf != on)
                {
                    car.SetActive(on);
                    QuarryPuffs.Burst(GhostCourse.Point(Mathf.Clamp(at, 0f, GhostCourse.Length)) + Vector3.up * 0.6f, 0.9f, MineModels.Dust, 5, 1.2f);
                }
                if (!on)
                    continue;
                cars[i].SetPositionAndRotation(GhostCourse.Point(at), Quaternion.LookRotation(GhostCourse.Way(at)));
                cars[i].localScale = new Vector3(there, there, there);
            }
        }

        void Roll()
        {
            CombatFx.Shake(0.09f * QuarryModels.Near(Place, 14f));
            if (t >= nextRoll)
            {
                nextRoll = t + RollEvery;
                Audio.Sfx.Play(MineSounds.TrainRoll, Place);
            }
            if (t < nextDust)
                return;
            nextDust = t + 0.15f;
            QuarryPuffs.Burst(Place, 0.8f, MineModels.Dust, 1, 1.1f);
        }

        void Hit(float s)
        {
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || struck.Contains(body) || !World.Storeys.Same(QuarryModels.Feet(body), 0f) || !Touches(s, body.transform.position))
                    continue;
                if (QuarryModels.IsBoss(body))
                {
                    struck.Add(body);
                    continue;
                }
                // whoever rolls through between two carts gets another chance to be out of the way in time
                if (hand.Strike(body, Deadly))
                    struck.Add(body);
            }
        }

        static bool Touches(float s, Vector3 body)
        {
            for (int i = 0; i < GhostCourse.Cars; i++)
            {
                float at = s + GhostCourse.Offset(i);
                if (at >= 0f && at <= GhostCourse.Length && GhostCourse.Hits(GhostCourse.Point(at), GhostCourse.Way(at), GhostCourse.HalfOf(i), body))
                    return true;
            }
            return false;
        }

        void Lose(EventLoot loot)
        {
            dropped = true;
            crate.gameObject.SetActive(false);
            Vector3 at = GhostCourse.Drop();
            if (QuarryModels.Stand(at, 1.5f, out Vector3 ground) && GhostCourse.Beside(ground.x, ground.z) > GhostCourse.HalfWidth + 0.8f)
                at = ground;
            loot.Make(EventLoot.Crate, at, Quaternion.Euler(0f, 203f, 0f), null);
            Audio.Sfx.Play(MineSounds.CrateDrop, at);
            NoiseBus.Emit(at, NoiseBus.EnemyShot);
            QuarryPuffs.Burst(at, 1f, MineModels.Dust, 10, 1.3f);
        }

        public void Stop()
        {
            Running = false;
            lane.Hide();
        }

        public void Destroy() => lane.Destroy();
    }

    // The red lane before the loco: one mesh along the bends of the track, written anew while it moves.
    public sealed class GhostLane
    {
        const int Steps = 18;

        readonly GameObject root;
        readonly Mesh mesh;
        readonly Vector3[] vertices = new Vector3[(Steps + 1) * 2];

        public GhostLane(Transform parent)
        {
            root = new GameObject("Ghost Lane");
            root.transform.SetParent(parent, false);
            var uv = new Vector2[vertices.Length];
            var normals = new Vector3[vertices.Length];
            var colors = new Color[vertices.Length];
            var triangles = new int[Steps * 6];
            for (int i = 0; i < vertices.Length; i++)
            {
                uv[i] = new Vector2(0.5f, 0.5f);
                normals[i] = Vector3.up;
                // fades towards its far end
                colors[i] = new Color(1f, 1f, 1f, 1f - i / 2 / (float)Steps * 0.6f);
            }
            for (int i = 0; i < Steps; i++)
            {
                int v = i * 2, n = i * 6;
                triangles[n] = v; triangles[n + 1] = v + 2; triangles[n + 2] = v + 3;
                triangles[n + 3] = v; triangles[n + 4] = v + 3; triangles[n + 5] = v + 1;
            }
            mesh = new Mesh { name = "Ghost Lane", vertices = vertices, uv = uv, normals = normals, colors = colors, triangles = triangles };
            mesh.MarkDynamic();
            // always drawn while it is shown: it moves over half the map
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * MinePlan.Half * 4f);
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.AddComponent<MeshRenderer>();
            Color color = QuarryModels.Red;
            color.a = 0.5f;
            renderer.sharedMaterial = AbilityFx.Clear(color);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            root.SetActive(false);
        }

        // meters on the track; above the sleepers and rails (0.15 m)
        public void Show(float from, float to)
        {
            for (int i = 0; i <= Steps; i++)
            {
                float s = Mathf.Lerp(from, to, i / (float)Steps);
                Vector3 at = GhostCourse.Point(s) + Vector3.up * 0.18f, way = GhostCourse.Way(s);
                Vector3 side = new Vector3(way.z, 0f, -way.x) * (GhostCourse.HalfWidth + GhostCourse.Reach);
                vertices[i * 2] = at - side;
                vertices[i * 2 + 1] = at + side;
            }
            mesh.SetVertices(vertices);
            if (!root.activeSelf)
                root.SetActive(true);
        }

        public void Hide()
        {
            if (root != null && root.activeSelf)
                root.SetActive(false);
        }

        public void Destroy()
        {
            if (mesh != null)
                Object.Destroy(mesh);
        }
    }
}
