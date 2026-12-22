using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.EditorTools
{
    // Writes down where every triangle of a map lies, for tools/blender/scan_map.py, which finds pieces that stand in each
    // other, surfaces that flicker (two in one plane) and things that float. Off unless Folder is set, so a normal build
    // costs nothing. The builders call Note for every piece before it is folded into its chunk.
    public static class ClipScan
    {
        public static string Folder;

        static readonly List<string> index = new List<string>();
        static readonly Dictionary<string, int> materials = new Dictionary<string, int>();
        static BinaryWriter file;
        static long written;

        public static void Begin(string map)
        {
            End();
            if (string.IsNullOrEmpty(Folder))
                return;
            Directory.CreateDirectory(Folder);
            Open(map + "_pieces");
        }

        static string open;

        static void Open(string name)
        {
            open = name;
            index.Clear();
            materials.Clear();
            written = 0;
            file = new BinaryWriter(File.Create(Path.Combine(Folder, name + ".bin")));
        }

        public static void End()
        {
            if (file == null)
                return;
            file.Dispose();
            file = null;
            var lines = new List<string>(index);
            foreach (var pair in materials)
                lines.Add($"M\t{pair.Value}\t{pair.Key}");
            File.WriteAllLines(Path.Combine(Folder, open + ".tsv"), lines);
        }

        public static void Note(string kind, GameObject piece, string variant = null)
        {
            if (file == null || piece == null)
                return;
            long from = written;
            foreach (MeshRenderer r in piece.GetComponentsInChildren<MeshRenderer>(false))
                if (r.enabled && !r.name.StartsWith("COL_") && r.TryGetComponent(out MeshFilter f) && f.sharedMesh != null)
                    Write(f.sharedMesh, r.sharedMaterials, r.localToWorldMatrix);
            Line(kind, piece.name, piece.transform.position, variant, from);
        }

        public static void NoteChildren(string kind, Transform root, string variant = null)
        {
            if (file != null)
                foreach (Transform child in root)
                    Note(kind, child.gameObject, variant);
        }

        public static void NoteMesh(string kind, string name, Mesh mesh, Material material, Matrix4x4 place)
        {
            if (file == null)
                return;
            long from = written;
            Write(mesh, new[] { material }, place);
            Line(kind, name, place.GetColumn(3), null, from);
        }

        static void Line(string kind, string name, Vector3 at, string variant, long from)
        {
            if (written > from)
                index.Add(System.FormattableString.Invariant($"P\t{kind}\t{name}\t{at.x:0.00}\t{at.y:0.00}\t{at.z:0.00}\t{variant}\t{from}\t{written - from}"));
        }

        // nine floats, the number of the material, the middle of the uv (the palette has one texel per color)
        static void Write(Mesh mesh, Material[] of, Matrix4x4 place)
        {
            Vector3[] v = mesh.vertices;
            Vector2[] uv = mesh.uv;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                if (mesh.GetTopology(s) != MeshTopology.Triangles)
                    continue;
                Material m = of.Length > 0 ? of[Mathf.Min(s, of.Length - 1)] : null;
                string name = m != null ? m.name : "none";
                if (!materials.TryGetValue(name, out int id))
                    materials[name] = id = materials.Count;
                int[] t = mesh.GetTriangles(s);
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    Vector2 middle = Vector2.zero;
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 p = place.MultiplyPoint3x4(v[t[i + k]]);
                        file.Write(p.x);
                        file.Write(p.y);
                        file.Write(p.z);
                        if (uv.Length > 0)
                            middle += uv[t[i + k]] / 3f;
                    }
                    file.Write((float)id);
                    file.Write(middle.x);
                    file.Write(middle.y);
                    written++;
                }
            }
        }

        // The finished scene, one piece per renderer: what is drawn in the end.
        public static void Scene(string map)
        {
            if (string.IsNullOrEmpty(Folder))
                return;
            End();
            Open(map + "_scene");
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(false))
                {
                    if (!r.enabled || !r.TryGetComponent(out MeshFilter f) || f.sharedMesh == null)
                        continue;
                    long from = written;
                    Write(f.sharedMesh, r.sharedMaterials, r.localToWorldMatrix);
                    string path = r.name;
                    for (Transform t = r.transform.parent; t != null; t = t.parent)
                        path = t.name + "/" + path;
                    RaidVariantOf(r.transform, out string variant);
                    Line("scene", path, r.bounds.center, variant, from);
                }
            End();
        }

        static void RaidVariantOf(Transform t, out string variant)
        {
            var mark = t.GetComponentInParent<Raid.RaidVariantMark>(true);
            variant = mark != null ? mark.Variant : null;
        }
    }
}
