using Dustline.Characters;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Enemies
{
    // The iron nut while it is out of his hand, with its chain: as many links as it takes from the hand to the nut. Only to
    // look at, the boss says where it is.
    public sealed class BullnussNut : MonoBehaviour
    {
        // the ring at the end of the nut, from its middle, and the grip of the model, which is its origin (NUT_EYE, NUT_AT in tools/blender/bullnuss/make_bullnuss.py)
        const float Eye = 0.43f, Grip = 0.58f;
        const float LinkLength = 0.3f, LinkWide = 0.11f, LinkThick = 0.035f;
        const int Links = 64;
        static readonly Color Iron = new Color(0.27f, 0.28f, 0.3f);
        static readonly Vector2[] Bar = { new Vector2(1f, 0f), new Vector2(-0.5f, 0.87f), new Vector2(-0.5f, -0.87f) };

        Transform nut, chain;
        Mesh links;
        float size, spin;
        int perLink;

        public static BullnussNut Create(GameObject model, float scale)
        {
            var go = new GameObject("Bullnuss Nut");
            var made = go.AddComponent<BullnussNut>();
            made.size = CharacterVisual.ModelScale * scale;
            made.nut = new GameObject("Nut").transform;
            made.nut.SetParent(go.transform, false);
            made.nut.localScale = Vector3.one * made.size;
            if (model != null)
            {
                GameObject copy = Instantiate(model, made.nut);
                copy.transform.localPosition = Vector3.back * Grip;
                foreach (Collider c in copy.GetComponentsInChildren<Collider>())
                    Destroy(c);
            }
            else
            {
                EnemyAccents.Part(made.nut, "Block", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.56f, 0.56f, 0.74f), Iron);
            }
            made.Forge();
            go.SetActive(false);
            return made;
        }

        // All links once, one behind the other along +z; how many are drawn is only a number.
        void Forge()
        {
            var points = new System.Collections.Generic.List<Vector3>();
            var triangles = new System.Collections.Generic.List<int>();
            for (int i = 0; i < Links; i++)
            {
                // every second one stands on its edge
                Vector3 side = i % 2 == 0 ? Vector3.right : Vector3.up, up = i % 2 == 0 ? Vector3.up : Vector3.right;
                float z0 = i * LinkLength - LinkThick, z1 = (i + 1) * LinkLength + LinkThick;
                Vector3[] corners = { side * LinkWide + Vector3.forward * z0, side * LinkWide + Vector3.forward * z1, -side * LinkWide + Vector3.forward * z1, -side * LinkWide + Vector3.forward * z0 };
                int first = points.Count;
                for (int c = 0; c < 4; c++)
                {
                    Vector3 outward = (corners[c] - Vector3.forward * ((z0 + z1) * 0.5f)).normalized;
                    foreach (Vector2 b in Bar)
                        points.Add(corners[c] + (outward * b.x + up * b.y) * LinkThick);
                }
                for (int c = 0; c < 4; c++)
                    for (int k = 0; k < 3; k++)
                    {
                        int a = first + c * 3 + k, b = first + c * 3 + (k + 1) % 3, d = first + (c + 1) % 4 * 3 + k, e = first + (c + 1) % 4 * 3 + (k + 1) % 3;
                        // seen from both sides: the turn of a link must not matter
                        triangles.AddRange(new[] { a, d, b, b, d, e, a, b, d, b, e, d });
                    }
            }
            perLink = triangles.Count / Links;
            links = new Mesh { name = "Chain" };
            links.SetVertices(points);
            links.SetTriangles(triangles, 0);
            links.RecalculateNormals();
            links.RecalculateBounds();
            chain = new GameObject("Chain").transform;
            chain.SetParent(transform, false);
            chain.gameObject.AddComponent<MeshFilter>().sharedMesh = links;
            var renderer = chain.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = EnemyAccents.MaterialFor(Iron, false);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        // The nut here, the chain from his hand to it. roll: degrees it turns round its own length per metre.
        public void Show(Vector3 hand, Vector3 at, float roll = 0f)
        {
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);
            Vector3 way = at - hand;
            float far = way.magnitude;
            Quaternion look = far > 0.05f ? Quaternion.LookRotation(way) : Quaternion.identity;
            spin += roll;
            nut.SetPositionAndRotation(at, look * Quaternion.Euler(0f, 0f, spin));
            chain.SetPositionAndRotation(hand, look);
            float length = Mathf.Max(0f, far - Eye * size);
            int drawn = Mathf.Clamp(Mathf.CeilToInt(length / LinkLength), 0, Links);
            // the last link ends in the ring of the nut: they are all a little shorter than drawn
            chain.localScale = new Vector3(1f, 1f, drawn > 0 ? length / (drawn * LinkLength) : 1f);
            links.SetSubMesh(0, new SubMeshDescriptor(0, drawn * perLink), MeshUpdateFlags.DontRecalculateBounds);
        }

        public void Hide()
        {
            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (links != null)
                Destroy(links);
        }
    }
}
