using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Raid
{
    // The pigeons that fly up when the clock strikes: one mesh of small birds, gone after a few seconds.
    public sealed class PigeonFlock : MonoBehaviour
    {
        const int Birds = 18, Corners = 9;
        const float Seconds = 6f, Within = 45f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        // the fountain, the dovecote, the garden and the roof of the town hall's neighbour
        static readonly Vector3[] Perches = { new Vector3(0f, 0.4f, 9f), new Vector3(-28f, 8.6f, 11f), new Vector3(28f, 8.6f, 35f), new Vector3(-45f, 8.6f, 35f), new Vector3(45f, 8.6f, -13f), new Vector3(0f, 0.4f, -26f) };

        readonly Vector3[] starts = new Vector3[Birds], ways = new Vector3[Birds];
        readonly float[] beats = new float[Birds];
        readonly Vector3[] points = new Vector3[Birds * Corners];
        Mesh mesh;
        MeshRenderer shown;
        float age;

        public static PigeonFlock Create(Transform parent)
        {
            var go = new GameObject("Pigeons");
            go.transform.SetParent(parent, false);
            return go.AddComponent<PigeonFlock>();
        }

        void Awake()
        {
            var triangles = new int[Birds * Corners * 2];
            for (int i = 0; i < Birds * 3; i++)
            {
                int c = i * 3, t = i * 6;
                // seen from both sides
                triangles[t] = triangles[t + 3] = c;
                triangles[t + 1] = triangles[t + 5] = c + 1;
                triangles[t + 2] = triangles[t + 4] = c + 2;
            }
            mesh = new Mesh { name = "Pigeons" };
            mesh.MarkDynamic();
            mesh.vertices = points;
            mesh.triangles = triangles;
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            shown = gameObject.AddComponent<MeshRenderer>();
            Fx.FxAssets fx = Fx.FxAssets.Load();
            shown.sharedMaterial = fx != null ? fx.solid : null;
            shown.shadowCastingMode = ShadowCastingMode.Off;
            shown.receiveShadows = false;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColor, new Color(0.78f, 0.79f, 0.82f));
            shown.SetPropertyBlock(block);
            shown.enabled = false;
            enabled = false;
        }

        void OnDestroy() => Destroy(mesh);

        // From the perch next to the player, when one is near enough to be seen.
        public void FlyUp(Vector3 player)
        {
            Vector3 perch = Perches[0];
            foreach (Vector3 p in Perches)
                if ((p - player).sqrMagnitude < (perch - player).sqrMagnitude)
                    perch = p;
            if ((perch - player).sqrMagnitude > Within * Within)
                return;
            for (int i = 0; i < Birds; i++)
            {
                Vector2 around = Random.insideUnitCircle;
                starts[i] = perch + new Vector3(around.x * 2.2f, 0f, around.y * 2.2f);
                ways[i] = new Vector3(around.x * 2.5f + 2f, Random.Range(2.2f, 3.6f), around.y * 2.5f + 2f);
                beats[i] = Random.Range(17f, 24f);
            }
            age = 0f;
            enabled = shown.enabled = true;
            OldTownPathSounds.Play(OldTownPathSounds.Pigeons, perch);
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= Seconds)
            {
                enabled = shown.enabled = false;
                return;
            }
            for (int i = 0; i < Birds; i++)
            {
                // off one after the other
                float t = Mathf.Max(0f, age - i * 0.03f);
                Vector3 at = starts[i] + ways[i] * (t * (0.8f + 0.25f * t));
                Vector3 ahead = new Vector3(ways[i].x, 0f, ways[i].z).normalized, right = new Vector3(ahead.z, 0f, -ahead.x);
                Vector3 wing = Vector3.up * (Mathf.Sin(age * beats[i]) * 0.16f);
                Vector3 nose = at + ahead * 0.17f, tail = at - ahead * 0.2f;
                int c = i * Corners;
                points[c] = nose;
                points[c + 1] = tail + right * 0.06f;
                points[c + 2] = tail - right * 0.06f;
                points[c + 3] = at + ahead * 0.08f;
                points[c + 4] = at + right * 0.27f + wing;
                points[c + 5] = at - ahead * 0.08f;
                points[c + 6] = at + ahead * 0.08f;
                points[c + 7] = at - right * 0.27f + wing;
                points[c + 8] = at - ahead * 0.08f;
            }
            mesh.vertices = points;
            mesh.RecalculateBounds();
        }
    }
}
