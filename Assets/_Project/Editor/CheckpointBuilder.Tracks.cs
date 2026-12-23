using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using UnityEngine;
using Part = Dustline.Raid.CheckpointTracks.Part;

namespace Dustline.EditorTools
{
    // Lays the dirt tracks of CheckpointTracks: the worn ground as textured sheets, everything on it in the flat colours of the
    // kit, one renderer per chunk. Without collision, so the NavMesh does not see it.
    public static partial class CheckpointBuilder
    {
        // Between the worn ground and the paving of the far side, which covers them where they meet. Whole
        // steps of the 1/1024 m the merged meshes are rounded to.
        const float SoilHeight = 8f / 1024f, MudHeight = 11f / 1024f, PrintHeight = 13f / 1024f;

        // the pieces of 8 m the dressing still lists: they left holes, BuildTracks replaces them
        const string OldTrack = "Strip_PatrolPath_8";

        static Material TrackMaterial(Part part)
        {
            switch (part)
            {
                case Part.Soil: return Mat("Checkpoint_TrackSoil", Hex(0x6A5440));
                case Part.Mud: return Mat("Checkpoint_TrackMud", Hex(0x7A6753));
                case Part.Print: return Mat("Checkpoint_TrackPrint", Hex(0x4A3A2C));
                case Part.Stone: return Mat("Checkpoint_TrackStone", Hex(0xF1EEE4));
                case Part.Stake: return Mat("Checkpoint_TrackStake", Hex(0xC39A67));
                case Part.Rag: return Mat("Checkpoint_TrackRag", Hex(0xD8392B));
                case Part.GrassLight: return Mat("Checkpoint_TrackGrassLight", Hex(0xA3B968));
                default: return Mat("Checkpoint_TrackGrass", Hex(0x7F9A4E));
            }
        }

        static void BuildTracks(Transform level)
        {
            List<CheckpointTracks.Track> all = CheckpointTracks.All();
            Quads WornSheet(bool strip)
            {
                var quads = new Quads();
                foreach (Vector2 p in CheckpointTracks.Worn(all, strip).Corners)
                {
                    quads.Triangles.Add(quads.Vertices.Count);
                    quads.Vertices.Add(new Vector3(p.x, 0f, p.y));
                }
                return quads;
            }
            Quads grass = WornSheet(true), earth = WornSheet(false);
            Sheet(level, "Ground Flattened", grass, WornHeight, Mat("Checkpoint_Flattened", Hex(0xA9AE6E)));
            Sheet(level, "Ground Paths", earth, WornHeight, Mat("Checkpoint_Path", Hex(0x7F6B52)));

            var chunks = new Chunks();
            var made = new List<Mesh>();
            int triangles = (grass.Triangles.Count + earth.Triangles.Count) / 3;
            // each triangle belongs to the chunk of its middle, so nothing is cut and nothing is missing between chunks
            void Lay(Part part, IEnumerable<Vector3> corners)
            {
                Vector3[] v = corners.ToArray();
                triangles += v.Length / 3;
                foreach (var cell in Enumerable.Range(0, v.Length / 3).GroupBy(i =>
                         {
                             Vector3 middle = (v[i * 3] + v[i * 3 + 1] + v[i * 3 + 2]) / 3f;
                             return (Mathf.FloorToInt(middle.x / Chunk), Mathf.FloorToInt(middle.z / Chunk));
                         }))
                {
                    var mesh = new Mesh { name = part.ToString() };
                    mesh.SetVertices(cell.SelectMany(i => new[] { v[i * 3], v[i * 3 + 1], v[i * 3 + 2] }).ToList());
                    mesh.SetTriangles(Enumerable.Range(0, mesh.vertexCount).ToArray(), 0);
                    mesh.RecalculateNormals();
                    made.Add(mesh);
                    Material material = TrackMaterial(part);
                    var into = chunks.At(new Vector3((cell.Key.Item1 + 0.5f) * Chunk, 0f, (cell.Key.Item2 + 0.5f) * Chunk), Chunk, false);
                    if (!into.TryGetValue(material, out List<CombineInstance> list))
                        into[material] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.identity });
                }
            }

            foreach (var flat in CheckpointTracks.Flat(all))
            {
                float height = flat.Key == Part.Soil ? SoilHeight : flat.Key == Part.Mud ? MudHeight : PrintHeight;
                Lay(flat.Key, flat.Value.Corners.Select(p => new Vector3(p.x, height, p.y)));
            }
            foreach (var pile in CheckpointTracks.Standing(all))
                Lay(pile.Key, pile.Value.Corners);
            chunks.Lay(Group(level, "Tracks"), "Chunk Tracks");
            foreach (Mesh mesh in made)
                Object.DestroyImmediate(mesh);
            if (triangles > CheckpointTracks.MostTriangles)
                notes.Add($"the dirt tracks have {triangles} triangles, more than {CheckpointTracks.MostTriangles}");
        }
    }
}
