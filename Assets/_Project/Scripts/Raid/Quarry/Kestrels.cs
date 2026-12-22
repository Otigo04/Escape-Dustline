using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Raid
{
    // The six falcons (KestrelMind says what they do): all of them in one mesh that is written anew every frame, one draw
    // call. They rise when anybody runs below them, also an enemy nobody sees yet. Made and driven by QuarryDirector.
    public sealed class Kestrels : MonoBehaviour
    {
        public const int Birds = 6;
        const float LookEvery = 0.2f, CallEvery = 7f;
        // larger than life, or nobody would see them from up there
        const float Size = 1.7f;

        // One bird, wings spread along x, beak to +z.
        static readonly Vector3[] Shape =
        {
            // beak, crown, left, right, belly, tail end left, right
            new Vector3(0f, 0.02f, 0.3f), new Vector3(0f, 0.09f, 0.16f), new Vector3(-0.07f, 0.01f, 0.05f), new Vector3(0.07f, 0.01f, 0.05f), new Vector3(0f, -0.07f, 0.04f),
            new Vector3(-0.07f, 0.01f, -0.36f), new Vector3(0.07f, 0.01f, -0.36f),
            // left wing: root front, root back, joint front, joint back, tip
            new Vector3(-0.05f, 0.04f, 0.13f), new Vector3(-0.05f, 0.04f, -0.08f), new Vector3(-0.27f, 0.04f, 0.15f), new Vector3(-0.27f, 0.04f, -0.07f), new Vector3(-0.55f, 0.04f, -0.04f),
            // right wing
            new Vector3(0.05f, 0.04f, 0.13f), new Vector3(0.05f, 0.04f, -0.08f), new Vector3(0.27f, 0.04f, 0.15f), new Vector3(0.27f, 0.04f, -0.07f), new Vector3(0.55f, 0.04f, -0.04f)
        };
        // 0 back, 1 belly, 2 wing tip and tail, 3 beak
        static readonly int[] Colors = { 3, 0, 0, 0, 1, 2, 2, 0, 0, 0, 0, 2, 0, 0, 0, 0, 2 };
        static readonly int[] Faces =
        {
            0, 2, 1, 0, 1, 3, 0, 4, 2, 0, 3, 4, 1, 2, 3, 2, 5, 6, 2, 6, 3, 4, 5, 2, 4, 3, 6, 4, 6, 5,
            7, 8, 9, 9, 8, 10, 9, 10, 11, 12, 14, 13, 14, 15, 13, 14, 16, 15
        };
        const int LeftWing = 7, RightWing = 12;

        KestrelMind mind;
        Mesh mesh;
        Material material;
        Texture2D paint;
        readonly Vector3[] vertices = new Vector3[Birds * 17], normals = new Vector3[Birds * 17];
        LootContainer cache;
        float nextLook, nextCall;

        // the crate one of them circles over, null when it could not be made
        public LootContainer Cache => cache;

        public static Kestrels Create(Transform parent, int seed, EventLoot loot)
        {
            var go = new GameObject("Kestrels");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var made = go.AddComponent<Kestrels>();
            made.Build(seed, loot);
            return made;
        }

        public static Vector3 CacheOf(int seed) => QuarryLayout.FalconCaches[new System.Random(seed ^ 0x6A09).Next(QuarryLayout.FalconCaches.Length)];

        void Build(int seed, EventLoot loot)
        {
            mind = new KestrelMind(seed, Birds, QuarryLayout.Perches);
            Vector3 place = CacheOf(seed);
            cache = loot.Make(EventLoot.Weapons, place, Quaternion.Euler(0f, 215f, 0f), null);
            if (cache != null)
            {
                cache.name = "Falcon Cache";
                mind.Guard(place, QuarryLayout.FalconCircleRadius, QuarryLayout.FalconCircleHeight);
            }

            var uv = new Vector2[vertices.Length];
            var triangles = new int[Birds * Faces.Length];
            for (int b = 0; b < Birds; b++)
            {
                for (int v = 0; v < Shape.Length; v++)
                    uv[b * Shape.Length + v] = new Vector2((Colors[v] + 0.5f) / 4f, 0.5f);
                for (int t = 0; t < Faces.Length; t++)
                    triangles[b * Faces.Length + t] = b * Shape.Length + Faces[t];
            }
            Write();
            mesh = new Mesh { name = "Kestrels", vertices = vertices, normals = normals, uv = uv, triangles = triangles };
            mesh.MarkDynamic();
            // they are all over the map
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * QuarryPlan.Half * 4f);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                return;
            paint = new Texture2D(4, 1, TextureFormat.RGBA32, false) { name = "Kestrel Paint", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            paint.SetPixels(new[] { new Color(0.66f, 0.36f, 0.19f), new Color(0.9f, 0.8f, 0.62f), new Color(0.18f, 0.15f, 0.14f), new Color(0.42f, 0.45f, 0.5f) });
            paint.Apply(false, true);
            material = new Material(shader) { name = "Kestrel", mainTexture = paint };
            material.SetFloat("_Smoothness", 0.1f);
            // wings have no thickness
            material.SetFloat("_Cull", 0f);
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var view = gameObject.AddComponent<MeshRenderer>();
            view.sharedMaterial = material;
            view.renderingLayerMask |= NightFill.FillLayer;
        }

        void OnDestroy()
        {
            Destroy(mesh);
            Destroy(material);
            Destroy(paint);
        }

        public void Gather(Vector3 place) => mind.Gather(place, 7.5f, 9.5f);

        public void Scatter() => mind.Scatter(Time.time);

        public void Tick(float dt, Health player)
        {
            float now = Time.time;
            if (now >= nextLook)
            {
                nextLook = now + LookEvery;
                Look(player, now);
            }
            mind.Tick(now, dt, player.transform.position);
            if (now >= nextCall)
            {
                nextCall = now + CallEvery;
                // the one that circles is heard, that is how one finds it
                if (mind.Count > 0 && mind[0].Mood == KestrelMind.Mood.Guards)
                    Audio.Sfx.Play(QuarrySounds.Kestrel, mind[0].At, 0.8f);
            }
            Write();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
        }

        void Look(Health player, float now)
        {
            if (mind.Guarding && (cache == null || cache.IsOpened))
                mind.Unguard();
            Scare(player, now);
            for (int i = 0; i < RangedEnemy.Active.Count; i++)
            {
                RangedEnemy enemy = RangedEnemy.Active[i];
                if (enemy != null && !enemy.Asleep)
                    Scare(enemy.Health, now);
            }
        }

        void Scare(Health body, float now)
        {
            if (body == null || body.IsDead || !body.TryGetComponent(out CharacterController controller) || !controller.enabled)
                return;
            Vector3 v = controller.velocity;
            if (v.x * v.x + v.z * v.z < KestrelMind.RunSpeed * KestrelMind.RunSpeed)
                return;
            int bird = mind.Scare(body.transform.position, now);
            if (bird >= 0)
                Audio.Sfx.Play(QuarrySounds.KestrelRise, mind[bird].At);
        }

        void Write()
        {
            float now = Time.time;
            for (int b = 0; b < mind.Count; b++)
            {
                int first = b * Shape.Length;
                KestrelMind.Bird bird = mind[b];
                Quaternion turn = Quaternion.Euler(-38f * (1f - bird.Spread), bird.Yaw, bird.Bank);
                // quick beats, then it glides
                float beat = Mathf.Repeat(now * 0.55f + b * 0.37f, 1f);
                float flap = beat < 0.45f || bird.Mood == KestrelMind.Mood.Circles ? Mathf.Sin((now + b) * 17f) * 32f : 8f;
                float inner = flap * bird.Spread * Mathf.Deg2Rad;
                Vector3 up = turn * Vector3.up, foot = bird.At + Vector3.up * (0.25f * (1f - bird.Spread));
                for (int v = 0; v < Shape.Length; v++)
                {
                    Vector3 p = Shape[v];
                    if (v >= LeftWing)
                    {
                        // folded wings lie along the body
                        float side = v >= RightWing ? 1f : -1f, far = Mathf.Abs(p.x) - 0.05f, reach = far * Mathf.Lerp(0.12f, 1f, bird.Spread);
                        p = new Vector3(side * (0.05f + reach * Mathf.Cos(inner)), p.y + reach * Mathf.Sin(inner), p.z - far * 0.5f * (1f - bird.Spread));
                    }
                    vertices[first + v] = foot + turn * p * Size;
                    normals[first + v] = up;
                }
            }
        }
    }
}
