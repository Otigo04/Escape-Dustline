using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    public enum CropState : byte { None, Tall, Burning, Cut, Ash }

    // The fields as cells of half a meter, without a scene: what stands, what is cut, what burns. The same seed and the
    // same calls burn the same way.
    public sealed class CropGrid
    {
        public const float Cell = 0.5f;
        // A block is told as burned down once nothing stands in it.
        public const float BlockSize = 4f;
        const int BlockCells = (int)(BlockSize / Cell);

        // fire: never more than this share of all crop in one raid, burning included
        public const float BurnLimit = 0.35f;
        // The Reaper's ring keeps at least half of what stood there, however often he lights it: his cover, and a quest.
        public const string RingId = "reaper_ring";
        public const float RingLimit = 0.5f;
        public const float StepSeconds = 0.25f;
        public const int BurnSteps = 22;
        public const int DefaultHeat = 60;
        // chance per step to reach the next cell across the wind; along it 2.5 times that, against it hardly ever
        const float Spread = 0.085f;
        const float WindPull = 1.5f;
        const float Against = 0.006f;

        static readonly int[] StepX = { 1, 1, 0, -1, -1, -1, 0, 1 };
        static readonly int[] StepZ = { 0, 1, 1, 1, 0, -1, -1, -1 };

        readonly float half;
        readonly CropState[] states;
        readonly byte[] kinds, age, heat;
        readonly bool[] ring;
        int ringTall, ringBurnt;
        readonly int blocks;
        readonly int[] standing;
        readonly System.Random random;
        readonly List<int> burning = new List<int>(2048);
        readonly float[] chance = new float[8];

        // For the shader: r = height, g = embers, b = ash.
        public readonly Color32[] Mask;
        public bool Dirty { get; set; } = true;

        public int Size { get; }
        public int TallAtStart { get; }
        // Burned down or burning, over the whole raid.
        public int Burnt { get; private set; }
        public IReadOnlyList<int> Burning => burning;
        public int BurnMost => Mathf.FloorToInt(TallAtStart * BurnLimit);

        public CropGrid(HarvestLayout.Field[] fields, System.Func<float, float, bool> bare, float halfSize, int seed)
        {
            half = halfSize;
            Size = Mathf.CeilToInt(halfSize * 2f / Cell);
            states = new CropState[Size * Size];
            kinds = new byte[states.Length];
            age = new byte[states.Length];
            heat = new byte[states.Length];
            ring = new bool[states.Length];
            Mask = new Color32[states.Length];
            blocks = (Size + BlockCells - 1) / BlockCells;
            standing = new int[blocks * blocks];
            random = new System.Random(seed);

            for (int i = 0; i < Mask.Length; i++)
                Mask[i] = new Color32(255, 0, 0, 255);
            foreach (HarvestLayout.Field field in fields)
            {
                Range(field.Area.xMin, field.Area.xMax, out int x0, out int x1);
                Range(field.Area.yMin, field.Area.yMax, out int z0, out int z1);
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float px = Middle(x), pz = Middle(z);
                        int i = z * Size + x;
                        if (states[i] != CropState.None || !field.Contains(px, pz) || bare != null && bare(px, pz))
                            continue;
                        states[i] = CropState.Tall;
                        kinds[i] = (byte)field.Crop;
                        standing[Block(x, z)]++;
                        TallAtStart++;
                        if (field.Id != RingId)
                            continue;
                        ring[i] = true;
                        ringTall++;
                    }
            }
        }

        // ---------- places ----------

        public float Middle(int cell) => (cell + 0.5f) * Cell - half;
        public Vector2 PlaceOf(int index) => new Vector2(Middle(index % Size), Middle(index / Size));
        public CropState this[int index] => states[index];
        public Crop KindOf(int index) => (Crop)kinds[index];

        // -1 outside the map.
        public int IndexAt(float x, float z)
        {
            int cx = Mathf.FloorToInt((x + half) / Cell), cz = Mathf.FloorToInt((z + half) / Cell);
            return cx < 0 || cz < 0 || cx >= Size || cz >= Size ? -1 : cz * Size + cx;
        }

        public CropState StateAt(float x, float z)
        {
            int i = IndexAt(x, z);
            return i < 0 ? CropState.None : states[i];
        }

        int Block(int x, int z) => z / BlockCells * blocks + x / BlockCells;

        void Range(float from, float to, out int first, out int last)
        {
            first = Mathf.Max(0, Mathf.FloorToInt((from + half) / Cell));
            last = Mathf.Min(Size - 1, Mathf.FloorToInt((to + half) / Cell));
        }

        // Share of the circle with uncut crop.
        public float Cover(float x, float z, float radius)
        {
            radius = Mathf.Max(radius, Cell);
            Range(x - radius, x + radius, out int x0, out int x1);
            Range(z - radius, z + radius, out int z0, out int z1);
            int all = 0, tall = 0;
            for (int cz = z0; cz <= z1; cz++)
                for (int cx = x0; cx <= x1; cx++)
                {
                    float dx = Middle(cx) - x, dz = Middle(cz) - z;
                    if (dx * dx + dz * dz > radius * radius)
                        continue;
                    all++;
                    if (states[cz * Size + cx] == CropState.Tall)
                        tall++;
                }
            return all > 0 ? tall / (float)all : 0f;
        }

        // ---------- cutting ----------

        // Returns how many cells fell.
        public int Cut(float x, float z, float radius) => CutStrip(x, z, x, z, radius * 2f);

        // A strip with round ends.
        public int CutStrip(float x0, float z0, float x1, float z1, float width)
        {
            float r = width * 0.5f;
            if (r <= 0f)
                return 0;
            Range(Mathf.Min(x0, x1) - r, Mathf.Max(x0, x1) + r, out int cx0, out int cx1);
            Range(Mathf.Min(z0, z1) - r, Mathf.Max(z0, z1) + r, out int cz0, out int cz1);
            float wx = x1 - x0, wz = z1 - z0, length = wx * wx + wz * wz;
            int fell = 0;
            for (int cz = cz0; cz <= cz1; cz++)
                for (int cx = cx0; cx <= cx1; cx++)
                {
                    int i = cz * Size + cx;
                    if (states[i] != CropState.Tall && states[i] != CropState.Burning)
                        continue;
                    float px = Middle(cx) - x0, pz = Middle(cz) - z0;
                    float t = length > 0.0001f ? Mathf.Clamp01((px * wx + pz * wz) / length) : 0f;
                    float dx = px - wx * t, dz = pz - wz * t;
                    if (dx * dx + dz * dz > r * r)
                        continue;
                    // a cut cell drops out of the fire at its next step
                    states[i] = CropState.Cut;
                    Mask[i] = new Color32(255, 0, Mask[i].b, 255);
                    standing[Block(cx, cz)]--;
                    fell++;
                }
            if (fell > 0)
                Dirty = true;
            return fell;
        }

        // ---------- fire ----------

        public int Ignite(float x, float z, float radius, int newHeat = DefaultHeat)
        {
            radius = Mathf.Max(radius, Cell);
            Range(x - radius, x + radius, out int x0, out int x1);
            Range(z - radius, z + radius, out int z0, out int z1);
            int lit = 0;
            for (int cz = z0; cz <= z1; cz++)
                for (int cx = x0; cx <= x1; cx++)
                {
                    float dx = Middle(cx) - x, dz = Middle(cz) - z;
                    if (dx * dx + dz * dz <= radius * radius && Light(cz * Size + cx, Mathf.Clamp(newHeat, 0, 250)))
                        lit++;
                }
            return lit;
        }

        bool Light(int i, int newHeat)
        {
            if (states[i] != CropState.Tall || Burnt >= BurnMost)
                return false;
            if (ring[i])
            {
                if (ringBurnt >= Mathf.FloorToInt(ringTall * RingLimit))
                    return false;
                ringBurnt++;
            }
            states[i] = CropState.Burning;
            age[i] = 0;
            heat[i] = (byte)newHeat;
            burning.Add(i);
            Burnt++;
            Dirty = true;
            return true;
        }

        // One step of StepSeconds. Every cell burns for BurnSteps and loses heat with each cell it runs on, so a fire
        // always ends. burnedDown gets the middle of each block whose last stalk burned.
        public void StepFire(Vector2 wind, List<Vector2> burnedDown)
        {
            int count = burning.Count;
            if (count == 0)
                return;
            wind = wind.sqrMagnitude > 0.0001f ? wind.normalized : Vector2.zero;
            for (int n = 0; n < 8; n++)
            {
                float length = StepX[n] != 0 && StepZ[n] != 0 ? 1.4142f : 1f;
                float along = (StepX[n] * wind.x + StepZ[n] * wind.y) / length;
                chance[n] = Mathf.Max(Against, Spread * (1f + WindPull * along)) / length;
            }

            int kept = 0;
            for (int k = 0; k < count; k++)
            {
                int i = burning[k];
                if (states[i] != CropState.Burning)
                    continue;
                int x = i % Size, z = i / Size;
                age[i]++;
                if (heat[i] > 0 && Burnt < BurnMost)
                    for (int n = 0; n < 8; n++)
                    {
                        if (random.NextDouble() >= chance[n])
                            continue;
                        int nx = x + StepX[n], nz = z + StepZ[n];
                        if (nx >= 0 && nz >= 0 && nx < Size && nz < Size)
                            Light(nz * Size + nx, Mathf.Max(0, heat[i] - 1 - random.Next(3)));
                    }

                if (age[i] >= BurnSteps)
                {
                    states[i] = CropState.Ash;
                    Mask[i] = new Color32(255, 0, 255, 255);
                    int block = Block(x, z);
                    if (--standing[block] == 0)
                        burnedDown?.Add(new Vector2((block % blocks + 0.5f) * BlockSize - half, (block / blocks + 0.5f) * BlockSize - half));
                    continue;
                }
                float t = age[i] / (float)BurnSteps;
                Mask[i] = new Color32((byte)Mathf.Lerp(255f, 70f, t), (byte)(255f * Mathf.Clamp01(Mathf.Min(t * 5f, (1f - t) * 3f))), (byte)(255f * t), 255);
                burning[kept++] = i;
            }
            // what was lit in this step sits behind the old ones
            for (int k = count; k < burning.Count; k++)
                burning[kept++] = burning[k];
            burning.RemoveRange(kept, burning.Count - kept);
            Dirty = true;
        }

        // Young flames go out and the crop stands, the rest is ash already.
        public int Extinguish(float x, float z, float radius)
        {
            int put = 0;
            for (int k = burning.Count - 1; k >= 0; k--)
            {
                int i = burning[k];
                Vector2 d = PlaceOf(i) - new Vector2(x, z);
                if (states[i] != CropState.Burning || d.sqrMagnitude > radius * radius)
                    continue;
                bool saved = age[i] * 3 < BurnSteps;
                states[i] = saved ? CropState.Tall : CropState.Ash;
                Mask[i] = new Color32(255, 0, saved ? (byte)60 : (byte)255, 255);
                if (saved)
                {
                    Burnt--;
                    if (ring[i])
                        ringBurnt--;
                }
                else
                    standing[Block(i % Size, i / Size)]--;
                burning.RemoveAt(k);
                put++;
            }
            if (put > 0)
                Dirty = true;
            return put;
        }
    }

    // Who is seen in the crop, as plain rules.
    public static class CropHiding
    {
        public const float StillRange = 7f, RunningRange = 14f;
        public const float ShotSeconds = 1.5f;
        // the player runs 3.1 m/s with the stick pushed all the way
        public const float RunSpeed = 2.6f * Dustline.World.Pace.Walk;
        // the life bar of an enemy in the crop
        public const float BarRange = 9f;

        // From how far a body can be seen at most. Infinity: the crop does not hide it.
        public static float Range(bool inCrop, float speed, float sinceShot)
        {
            if (!inCrop || sinceShot < ShotSeconds)
                return float.PositiveInfinity;
            return speed > RunSpeed ? RunningRange : StillRange;
        }

        public static bool BarHidden(bool inCrop, float distance, float sinceShot) => inCrop && sinceShot >= ShotSeconds && distance > BarRange;
    }
}
