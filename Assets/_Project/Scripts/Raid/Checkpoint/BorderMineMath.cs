using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Where the mines lie and how one sets off the next. No scene.
    public static class BorderMineRules
    {
        // from the click to the bang for whoever steps on one
        public const float StepFuse = 0.6f;
        public const float StepRadius = 0.7f, EnemyStepRadius = 1f;
        public const float BlastRadius = 3.3f, Damage = 58f, EnemyExtra = 70f;
        // the neighbours a mine sets off
        public const float ChainReach = 4.4f;
        const float ChainBase = 0.1f, ChainPerMeter = 0.045f;
        // free ground beside a trodden path, on top of its own width
        public const float PathMargin = 0.9f;

        // They lie in nests of three or four with room between them, so a chain takes a nest and not the whole field.
        const float NestEvery = 10f, NestRadius = 2.3f, FieldEdge = 0.6f;

        public static float ChainDelay(float distance) => ChainBase + ChainPerMeter * Mathf.Max(0f, distance);

        public static List<Vector2> Lay(Rect field, System.Random random, System.Func<Vector2, bool> free)
        {
            var mines = new List<Vector2>();
            int columns = Mathf.Max(1, Mathf.FloorToInt(field.width / NestEvery)), rows = Mathf.Max(1, Mathf.RoundToInt(field.height / NestEvery));
            var cell = new Vector2(field.width / columns, field.height / rows);
            for (int c = 0; c < columns; c++)
                for (int r = 0; r < rows; r++)
                {
                    var middle = new Vector2(field.xMin + (c + 0.5f) * cell.x + Spread(random, 0.4f), field.yMin + (r + 0.5f) * cell.y + Spread(random, 0.4f));
                    int count = random.Next(3, 5);
                    float turn = (float)random.NextDouble() * Mathf.PI * 2f;
                    for (int i = 0; i < count; i++)
                    {
                        float a = turn + i * Mathf.PI * 2f / count;
                        Vector2 at = middle + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (NestRadius + Spread(random, 0.2f));
                        bool inside = at.x > field.xMin + FieldEdge && at.x < field.xMax - FieldEdge && at.y > field.yMin + FieldEdge && at.y < field.yMax - FieldEdge;
                        if (inside && free(at))
                            mines.Add(at);
                    }
                }
            return mines;
        }

        static float Spread(System.Random random, float by) => ((float)random.NextDouble() * 2f - 1f) * by;

        // Off every trodden path, so each field has a way through.
        public static bool OffThePaths(Vector2 at) => !CheckpointLayout.OnSafePath(at, PathMargin);

        // When every mine of a chain goes off after the first one (seconds), infinite = it stays.
        public static float[] Chain(IReadOnlyList<Vector2> mines, int first)
        {
            var at = new float[mines.Count];
            var done = new bool[mines.Count];
            for (int i = 0; i < at.Length; i++)
                at[i] = float.PositiveInfinity;
            at[first] = 0f;
            while (true)
            {
                int next = -1;
                for (int i = 0; i < at.Length; i++)
                    if (!done[i] && !float.IsPositiveInfinity(at[i]) && (next < 0 || at[i] < at[next]))
                        next = i;
                if (next < 0)
                    return at;
                done[next] = true;
                for (int i = 0; i < at.Length; i++)
                {
                    float far = (mines[i] - mines[next]).magnitude;
                    if (!done[i] && far <= ChainReach)
                        at[i] = Mathf.Min(at[i], at[next] + ChainDelay(far));
                }
            }
        }
    }
}
