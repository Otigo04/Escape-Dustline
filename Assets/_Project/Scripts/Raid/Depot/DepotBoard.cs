using System.Collections.Generic;
using Dustline.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Raid
{
    // The split-flap board in the station hall: four rows with time, train and track. All letters are one mesh out of the
    // font's atlas, written anew only while flaps turn. Also moves the hands of the station clock: it shows the raid time,
    // so its hour hand counts minutes and the train comes at 4:15.
    public sealed class DepotBoard
    {
        public const int Rows = 4;
        // cells per field, as in the model
        public const int TimeCells = 5, TrainCells = 11, TrackCells = 2;
        const int Columns = TimeCells + TrainCells + TrackCells;
        static readonly int[] FieldCells = { TimeCells, TrainCells, TrackCells };
        static readonly int[] FieldFrom = { 0, TimeCells, TimeCells + TrainCells };
        const float Pitch = 0.3611f, LetterHeight = 0.27f;
        const int FontSize = 64;
        const float StepEvery = 0.035f;
        const float SeenFrom = 40f;

        readonly FlapGrid grid = new FlapGrid(Rows, Columns);
        readonly Vector3[] cells = new Vector3[Rows * Columns];
        readonly Vector3[] points = new Vector3[Rows * Columns * 4];
        readonly Vector2[] uvs = new Vector2[Rows * Columns * 4];
        readonly List<(Transform hand, Quaternion rest, Vector3 axis, bool hour)> hands = new List<(Transform, Quaternion, Vector3, bool)>();
        readonly Vector3 right, up, place;
        readonly Font font;
        readonly Mesh mesh;
        float nextStep, nextRattle;
        bool dirty;

        public bool Placed => mesh != null;

        public DepotBoard(Transform parent)
        {
            FindClock();
            Transform board = Nearest(DepotParts.All("Depot_Board"), new Vector3(0f, 0f, 28f), 40f);
            font = GameFont.Legacy;
            if (board == null || font == null || !Points(board, out right, out up))
                return;
            place = board.position;

            var go = new GameObject("Flap Letters");
            go.transform.SetParent(parent, false);
            mesh = new Mesh { name = "Flap Letters" };
            mesh.MarkDynamic();
            var triangles = new int[Rows * Columns * 6];
            for (int i = 0; i < Rows * Columns; i++)
            {
                int v = i * 4, t = i * 6;
                triangles[t] = v;
                triangles[t + 1] = triangles[t + 3] = v + 1;
                triangles[t + 2] = triangles[t + 5] = v + 2;
                triangles[t + 4] = v + 3;
            }
            Write();
            mesh.triangles = triangles;
            var colors = new Color32[points.Length];
            for (int i = 0; i < colors.Length; i++)
                colors[i] = new Color32(255, 240, 205, 255);
            mesh.colors32 = colors;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = font.material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Font.textureRebuilt += OnAtlas;
        }

        static Transform Nearest(List<Transform> among, Vector3 to, float within)
        {
            Transform best = null;
            float bestSqr = within * within;
            foreach (Transform t in among)
            {
                Vector3 d = t.position - to;
                d.y = 0f;
                if (d.sqrMagnitude >= bestSqr)
                    continue;
                bestSqr = d.sqrMagnitude;
                best = t;
            }
            return best;
        }

        // The points of the model say where the fields are and which way the text runs.
        bool Points(Transform board, out Vector3 toRight, out Vector3 toUp)
        {
            var field = new Transform[Rows * 3];
            toRight = toUp = Vector3.zero;
            for (int row = 0; row < Rows; row++)
                for (int c = 0; c < 3; c++)
                {
                    field[row * 3 + c] = HazardParts.Find(board, $"Flap_{row}_{c}");
                    if (field[row * 3 + c] == null)
                        return false;
                }
            toRight = (field[2].position - field[0].position).normalized;
            toUp = (field[0].position - field[(Rows - 1) * 3].position).normalized;
            // a hair in front of the flaps, toward whoever reads
            Vector3 front = Vector3.Cross(toUp, toRight) * 0.02f;
            for (int row = 0; row < Rows; row++)
                for (int c = 0; c < 3; c++)
                    for (int i = 0; i < FieldCells[c]; i++)
                        cells[row * Columns + FieldFrom[c] + i] = field[row * 3 + c].position + toRight * ((i - (FieldCells[c] - 1) * 0.5f) * Pitch) + front;
            return true;
        }

        public void Row(int row, string time, string train, string track)
        {
            grid.Write(row, FieldFrom[0], TimeCells, time);
            grid.Write(row, FieldFrom[1], TrainCells, train);
            grid.Write(row, FieldFrom[2], TrackCells, track);
        }

        public void Tick(Vector3 player, float raidTime)
        {
            TickClock(raidTime);
            if (!Placed)
                return;
            if (grid.Moving && Time.time >= nextStep)
            {
                nextStep = Time.time + StepEvery;
                Vector3 d = place - player;
                d.y = 0f;
                if (d.sqrMagnitude > SeenFrom * SeenFrom)
                    grid.Snap();
                else
                {
                    grid.Step();
                    if (Time.time >= nextRattle)
                    {
                        nextRattle = Time.time + 0.12f;
                        Audio.Sfx.Play("press_lever", place, 0.35f, 1.7f);
                    }
                }
                dirty = true;
            }
            if (dirty)
                Write();
        }

        void OnAtlas(Font changed)
        {
            if (changed == font)
                dirty = true;
        }

        void Write()
        {
            dirty = false;
            font.RequestCharactersInTexture(FlapGrid.Alphabet, FontSize);
            // a capital is about 0.7 of the font size
            float scale = LetterHeight / (FontSize * 0.7f);
            for (int i = 0; i < cells.Length; i++)
            {
                int v = i * 4;
                char letter = grid.At(i / Columns, i % Columns);
                if (letter == ' ' || !font.GetCharacterInfo(letter, out CharacterInfo info, FontSize))
                {
                    points[v] = points[v + 1] = points[v + 2] = points[v + 3] = cells[i];
                    continue;
                }
                float middle = (info.minX + info.maxX) * 0.5f;
                Vector3 left = right * ((info.minX - middle) * scale), end = right * ((info.maxX - middle) * scale);
                Vector3 low = up * (info.minY * scale - LetterHeight * 0.5f), high = up * (info.maxY * scale - LetterHeight * 0.5f);
                points[v] = cells[i] + left + low;
                points[v + 1] = cells[i] + left + high;
                points[v + 2] = cells[i] + end + low;
                points[v + 3] = cells[i] + end + high;
                uvs[v] = info.uvBottomLeft;
                uvs[v + 1] = info.uvTopLeft;
                uvs[v + 2] = info.uvBottomRight;
                uvs[v + 3] = info.uvTopRight;
            }
            mesh.vertices = points;
            mesh.uv = uvs;
            mesh.RecalculateBounds();
        }

        // ---------- the clock ----------

        // Dials look south (_S) and west (_W). The hands of the model point up.
        void FindClock()
        {
            foreach (Transform station in DepotParts.All("Depot_Station"))
            {
                var found = new List<Transform>();
                DepotParts.Children(station, "Anim_Hour", found);
                DepotParts.Children(station, "Anim_Minute", found);
                foreach (Transform hand in found)
                    hands.Add((hand, hand.rotation, hand.name.Contains("_W") ? Vector3.left : Vector3.back, DepotParts.Is(hand, "Anim_Hour")));
            }
        }

        void TickClock(float raidTime)
        {
            for (int i = 0; i < hands.Count; i++)
            {
                (Transform hand, Quaternion rest, Vector3 axis, bool hour) = hands[i];
                if (hand == null)
                    continue;
                // one minute of the raid is one hour on the dial; clockwise for whoever looks at it
                float angle = hour ? raidTime / 60f * 30f : raidTime % 60f * 6f;
                hand.rotation = Quaternion.AngleAxis(angle % 360f, axis) * rest;
            }
        }

        public void Destroy()
        {
            Font.textureRebuilt -= OnAtlas;
            if (mesh != null)
                Object.Destroy(mesh);
        }
    }
}
