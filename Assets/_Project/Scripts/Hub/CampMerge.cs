using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Hub
{
    // Draw call saver for the camp: merges the many small mesh parts of a model (or of a whole area) into a few meshes,
    // one per identical look (shader, color, smoothness, texture) and map chunk. Colliders, names and the object tree stay as
    // they are, only the MeshRenderers of the merged parts go away. Skinned and animated parts are never touched.
    // Needs readable meshes (the camp FBX files are imported with Read/Write on); an unreadable part simply stays as it is.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CampMerge
    {
        public struct Options
        {
            // Side of a map chunk in meters; 0 = everything of one look becomes one mesh.
            public float Chunk;
            // Parts lower than this cast no shadow (0 = keep each part's own setting).
            public float NoShadowHeight;
            // Parts wider than this (x or z, in meters) stay untouched, because chunking cannot split them; 0 = no limit.
            public float MaxPartSize;
            // Parts that differ only in their flat color become one mesh too (see CampPalette).
            public bool Palette;
            // For things the OcclusionFader leaves alone: floors, props and roofs need no meshes of their own.
            public bool NeverFades;
            public string Name;

            // A building or stall: one mesh per look and fade class, every part keeps its shadow.
            public static Options Object => new Options { Chunk = 0f, NoShadowHeight = 0f, Name = "Merged" };

            // The same for the camp's own models, whose many color tones share one palette material.
            public static Options Building => new Options { Chunk = 0f, NoShadowHeight = 0f, Palette = true, Name = "Merged" };

            // Scenery: chunks the size of the screen, so the camera culls whole chunks.
            public static Options Scenery(float chunk = 12f) => new Options { Chunk = chunk, NoShadowHeight = 0.7f, MaxPartSize = chunk * 1.5f, Palette = true, Name = "Merged" };
        }

        public class Result
        {
            public readonly List<MeshRenderer> Created = new List<MeshRenderer>();
            public int PartsMerged;
            public int PartsLeft;
        }

        static bool warnedUnreadable;

        // Merges all static mesh parts below root into new renderers under output (usually root itself).
        public static Result Merge(Transform root, Transform output, Options options)
        {
            var result = new Result();
            var groups = new Dictionary<string, Group>();
            var order = new List<Group>();
            var consumed = new List<(MeshRenderer renderer, MeshFilter filter)>();

            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (!CanMerge(renderer, options, out MeshFilter filter))
                {
                    result.PartsLeft++;
                    continue;
                }

                Mesh mesh = filter.sharedMesh;
                Material[] materials = renderer.sharedMaterials;
                Bounds bounds = renderer.bounds;
                bool shadows = renderer.shadowCastingMode != ShadowCastingMode.Off
                    && !(options.NoShadowHeight > 0f && bounds.size.y < options.NoShadowHeight);
                FadeClass fadeClass = options.NeverFades ? FadeClass.Normal : Classify(renderer.name, bounds);
                int cx = 0, cz = 0;
                if (options.Chunk > 0f)
                {
                    cx = Mathf.FloorToInt(bounds.center.x / options.Chunk);
                    cz = Mathf.FloorToInt(bounds.center.z / options.Chunk);
                }

                for (int i = 0; i < mesh.subMeshCount && i < materials.Length; i++)
                {
                    Material material = materials[i];
                    if (material == null)
                        continue;

                    Vector2 uv = default;
                    Material shared = null;
                    bool palette = options.Palette && CampPalette.TryGet(material, out shared, out uv);
                    if (palette)
                        material = shared;
                    string key = $"{(palette ? "p" + material.GetEntityId() : Signature(material))}|{(shadows ? 1 : 0)}{(renderer.receiveShadows ? 1 : 0)}|{(int)fadeClass}|{cx}|{cz}";
                    if (!groups.TryGetValue(key, out Group group))
                    {
                        group = new Group { Material = material, Shadows = shadows, Receive = renderer.receiveShadows, Layer = renderer.gameObject.layer, Class = fadeClass, Palette = palette };
                        groups[key] = group;
                        order.Add(group);
                    }

                    group.Parts.Add(new CombineInstance
                    {
                        mesh = mesh,
                        subMeshIndex = i,
                        transform = output.worldToLocalMatrix * renderer.localToWorldMatrix
                    });
                    group.Uvs.Add(uv);
                    group.PartBounds.Add(bounds);
                }

                consumed.Add((renderer, filter));
                result.PartsMerged++;
            }

            foreach (Group group in order)
                result.Created.Add(Build(group, output, options.Name));

            foreach ((MeshRenderer renderer, MeshFilter filter) in consumed)
            {
                renderer.enabled = false;
                Dispose(renderer);
                // a part with a collider keeps its filter: the collider may use the same mesh
                if (filter.GetComponent<Collider>() == null)
                    Dispose(filter);
            }

            return result;
        }

        // Number of renderers Merge would create, for tests and statistics.
        public static int CountRenderers(Transform root)
        {
            int count = 0;
            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(false))
                if (renderer.enabled)
                    count++;
            return count;
        }

        class Group
        {
            public Material Material;
            public bool Shadows;
            public bool Receive;
            public int Layer;
            public FadeClass Class;
            public readonly List<CombineInstance> Parts = new List<CombineInstance>();
            // per part: where its color lies in the palette
            public bool Palette;
            public readonly List<Vector2> Uvs = new List<Vector2>();
            public readonly List<Bounds> PartBounds = new List<Bounds>();
        }

        static bool CanMerge(MeshRenderer renderer, Options options, out MeshFilter filter)
        {
            filter = renderer.GetComponent<MeshFilter>();
            if (!renderer.enabled || filter == null || filter.sharedMesh == null)
                return false;
            if (renderer.GetComponent<TextMesh>() != null || renderer.GetComponentInParent<Animator>() != null || renderer.GetComponentInParent<Animation>() != null)
                return false;
            if (renderer.sharedMaterials.Length == 0 || renderer.sharedMaterial == null)
                return false;
            if (renderer.sharedMaterial.HasProperty("_Surface") && renderer.sharedMaterial.GetFloat("_Surface") > 0.5f)
                return false; // transparent parts keep their own sorting

            if (!filter.sharedMesh.isReadable)
            {
                if (!warnedUnreadable)
                    Debug.LogWarning($"CampMerge: mesh '{filter.sharedMesh.name}' is not readable (turn on Read/Write in the model import), it stays unmerged.");
                warnedUnreadable = true;
                return false;
            }

            if (options.MaxPartSize > 0f)
            {
                Vector3 size = renderer.bounds.size;
                if (size.x > options.MaxPartSize || size.z > options.MaxPartSize)
                    return false;
            }

            return true;
        }

        static MeshRenderer Build(Group group, Transform output, string prefix)
        {
            // The names carry the roles the OcclusionFader knows: "Floor*" never hides anybody and never fades with its building,
            // "Deco_Roof*" gives way while the player stands under it.
            string role = group.Class == FadeClass.Flat ? "Floor " : group.Class == FadeClass.Roof ? "Deco_Roof " : string.Empty;
            var go = new GameObject($"{role}{prefix} {group.Material.name}");
            go.layer = group.Layer;
            go.transform.SetParent(output, false);

            var mesh = new Mesh { name = go.name };
            if (group.Palette)
            {
                Fill(mesh, group);
            }
            else
            {
                int vertices = 0;
                foreach (CombineInstance part in group.Parts)
                    vertices += part.mesh.vertexCount;
                if (vertices > 65000)
                    mesh.indexFormat = IndexFormat.UInt32;
                mesh.CombineMeshes(group.Parts.ToArray(), true, true, false);
            }

            mesh.UploadMeshData(true);

            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = group.Material;
            renderer.shadowCastingMode = group.Shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = group.Receive;
            go.AddComponent<MergedMeshOwner>().Mesh = mesh;
            go.AddComponent<MergedBoundsHint>().Set(go.transform, group.PartBounds);
            return renderer;
        }

        // Combines the parts of a palette group: only the vertices a part's sub mesh uses, each with the part's palette spot.
        // (Mesh.CombineMeshes would copy the whole vertex list of a model part once per color.)
        static void Fill(Mesh target, Group group)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var indices = new List<int>();
            var sources = new Dictionary<Mesh, (Vector3[] vertices, Vector3[] normals)>();
            var triangles = new List<int>();

            for (int p = 0; p < group.Parts.Count; p++)
            {
                CombineInstance part = group.Parts[p];
                if (!sources.TryGetValue(part.mesh, out (Vector3[] vertices, Vector3[] normals) source))
                    sources[part.mesh] = source = (part.mesh.vertices, part.mesh.normals);

                Matrix4x4 matrix = part.transform;
                Matrix4x4 normalMatrix = matrix.inverse.transpose;
                bool mirrored = matrix.determinant < 0f;
                bool hasNormals = source.normals.Length == source.vertices.Length;
                var remap = new Dictionary<int, int>();

                part.mesh.GetTriangles(triangles, part.subMeshIndex);
                for (int t = 0; t + 2 < triangles.Count; t += 3)
                    for (int c = 0; c < 3; c++)
                    {
                        // a mirrored part keeps its outside outside
                        int index = triangles[t + (mirrored ? 2 - c : c)];
                        if (!remap.TryGetValue(index, out int mapped))
                        {
                            mapped = vertices.Count;
                            remap[index] = mapped;
                            vertices.Add(matrix.MultiplyPoint3x4(source.vertices[index]));
                            normals.Add(hasNormals ? normalMatrix.MultiplyVector(source.normals[index]).normalized : Vector3.up);
                            uvs.Add(group.Uvs[p]);
                        }

                        indices.Add(mapped);
                    }
            }

            if (vertices.Count > 65000)
                target.indexFormat = IndexFormat.UInt32;
            target.SetVertices(vertices);
            target.SetNormals(normals);
            target.SetUVs(0, uvs);
            target.SetTriangles(indices, 0, true);
        }

        public enum FadeClass { Normal = 0, Flat = 1, Roof = 2 }

        // Flat low parts (floors, boards, ground pieces) and roofs are treated differently by the OcclusionFader than walls and props.
        // Same thresholds as there: flat = lower than 0.35 m and not above 1.2 m.
        public static FadeClass Classify(string partName, Bounds bounds)
        {
            if (partName.StartsWith("Deco_Roof") || partName.StartsWith("Deco_Gable"))
                return FadeClass.Roof;
            if (partName.StartsWith("Floor") || partName.StartsWith("Ground") || (bounds.size.y < 0.35f && bounds.max.y < 1.2f))
                return FadeClass.Flat;
            return FadeClass.Normal;
        }

        // Everything that makes two materials look different.
        public static string Signature(Material m)
        {
            var sb = new StringBuilder(96);
            sb.Append(m.shader != null ? m.shader.GetEntityId().ToString() : "0").Append('|');
            Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
            sb.Append(c.r.ToString("F3")).Append(',').Append(c.g.ToString("F3")).Append(',').Append(c.b.ToString("F3")).Append(',').Append(c.a.ToString("F3")).Append('|');
            sb.Append(m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness").ToString("F3") : "-").Append('|');
            sb.Append(m.HasProperty("_Metallic") ? m.GetFloat("_Metallic").ToString("F3") : "-").Append('|');
            sb.Append(m.HasProperty("_Cull") ? m.GetFloat("_Cull").ToString("F0") : "-").Append('|');
            sb.Append(m.mainTexture != null ? m.mainTexture.GetEntityId().ToString() : "0").Append('|');
            sb.Append(m.renderQueue).Append('|');
            if (m.IsKeywordEnabled("_EMISSION") && m.HasProperty("_EmissionColor"))
                sb.Append(m.GetColor("_EmissionColor"));
            return sb.ToString();
        }

        static void Dispose(UnityEngine.Object target)
        {
            if (target == null)
                return;
            if (Application.isPlaying)
                UnityEngine.Object.Destroy(target);
            else
                UnityEngine.Object.DestroyImmediate(target);
        }
    }

    // Remembers where the parts of a merged mesh were, so the OcclusionFader can still ask "does this wall stand between the
    // camera and the player" per part instead of for the whole building.
    public class MergedBoundsHint : MonoBehaviour
    {
        Vector3[] centers = new Vector3[0];
        Vector3[] extents = new Vector3[0];

        public int Count => centers.Length;

        public void Set(Transform local, List<Bounds> worldBounds)
        {
            centers = new Vector3[worldBounds.Count];
            extents = new Vector3[worldBounds.Count];
            for (int i = 0; i < centers.Length; i++)
            {
                centers[i] = local.InverseTransformPoint(worldBounds[i].center);
                // local box that encloses the world box when seen from the mesh's own axes
                Matrix4x4 m = local.worldToLocalMatrix;
                Vector3 e = worldBounds[i].extents;
                extents[i] = new Vector3(
                    Mathf.Abs(m.m00) * e.x + Mathf.Abs(m.m01) * e.y + Mathf.Abs(m.m02) * e.z,
                    Mathf.Abs(m.m10) * e.x + Mathf.Abs(m.m11) * e.y + Mathf.Abs(m.m12) * e.z,
                    Mathf.Abs(m.m20) * e.x + Mathf.Abs(m.m21) * e.y + Mathf.Abs(m.m22) * e.z);
            }
        }

        // World boxes of the parts (axis aligned, enclosing the part).
        public void WorldBounds(List<Bounds> into)
        {
            Matrix4x4 m = transform.localToWorldMatrix;
            for (int i = 0; i < centers.Length; i++)
            {
                Vector3 e = extents[i];
                var world = new Vector3(
                    Mathf.Abs(m.m00) * e.x + Mathf.Abs(m.m01) * e.y + Mathf.Abs(m.m02) * e.z,
                    Mathf.Abs(m.m10) * e.x + Mathf.Abs(m.m11) * e.y + Mathf.Abs(m.m12) * e.z,
                    Mathf.Abs(m.m20) * e.x + Mathf.Abs(m.m21) * e.y + Mathf.Abs(m.m22) * e.z);
                into.Add(new Bounds(transform.TransformPoint(centers[i]), world * 2f));
            }
        }
    }

    // The merged meshes are created at run time and belong to their object: they go with it.
    public class MergedMeshOwner : MonoBehaviour
    {
        public Mesh Mesh;

        void OnDestroy()
        {
            if (Mesh == null)
                return;
            if (Application.isPlaying)
                Destroy(Mesh);
            else
                DestroyImmediate(Mesh);
        }
    }

    // Is something on screen (with a margin)? One frustum per frame, shared by everybody who asks.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CampCulling
    {
        static readonly Plane[] planes = new Plane[6];
        static int planesFrame = -1;
        static Camera planesCamera;

        public static bool InView(Vector3 position, float radius = 2.5f)
        {
            Camera camera = Camera.main;
            if (camera == null)
                return true;

            if (planesFrame != Time.frameCount || planesCamera != camera)
            {
                GeometryUtility.CalculateFrustumPlanes(camera, planes);
                planesFrame = Time.frameCount;
                planesCamera = camera;
            }

            return InFrustum(planes, position, radius);
        }

        public static bool InFrustum(Plane[] frustum, Vector3 position, float radius)
        {
            foreach (Plane plane in frustum)
                if (plane.GetDistanceToPoint(position) < -radius)
                    return false;
            return true;
        }
    }
}
