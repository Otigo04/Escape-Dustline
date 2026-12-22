using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The living crop of Harvest Fields: where it stands, who it hides, cutting and burning it. Safe to call anywhere:
    // on every other map nothing happens and nothing is tall. The state is a CropGrid, CropField runs and shows it.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Wheat
    {
        // above this a body stands on something and not in the field
        const float CropTop = 2.6f;
        public const float WakeSeconds = 0.6f;

        public struct Dent
        {
            public Vector3 At, Tail;
            public float Radius, Time;
        }

        // A piece was cut or burned down: middle and radius.
        public static event System.Action<Vector3, float> Fell;
        // Only cut, not burned: for the chaff.
        internal static event System.Action<Vector3, float> Mown;

        static CropGrid grid;
        static readonly Dent[] dents = new Dent[3];

        public static CropGrid Grid => grid;
        internal static Dent[] Dents => dents;
        public static bool Active => grid != null;

        // Where the wind blows (x, z), and how hard: 0.3 on a calm day, over 1 in the storm.
        public const float CalmWind = 0.3f;
        public static Vector2 WindDirection = new Vector2(-0.7071f, -0.7071f);
        public static float WindStrength = CalmWind;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Fell = null;
            Mown = null;
            End();
        }

        public static void Begin(CropGrid crop)
        {
            End();
            grid = crop;
        }

        public static void End()
        {
            grid = null;
            WindStrength = CalmWind;
            for (int i = 0; i < dents.Length; i++)
                dents[i] = new Dent { Time = float.NegativeInfinity };
        }

        // Uncut crop at this point, high enough to hide in.
        public static bool IsTall(Vector3 point) => grid != null && point.y < CropTop && grid.StateAt(point.x, point.z) == CropState.Tall;

        public static bool IsBurning(Vector3 point) => grid != null && point.y < CropTop && grid.StateAt(point.x, point.z) == CropState.Burning;

        // Just over the tips of what grew here, for marks the crop would hide. 0 where nothing ever grew.
        public static float TopAt(Vector3 point)
        {
            // a bare spot between the rows counts with what stands beside it
            const float Beside = 1.5f;
            return Mathf.Max(Top(point.x, point.z), Mathf.Max(Top(point.x - Beside, point.z), Top(point.x + Beside, point.z)),
                Mathf.Max(Top(point.x, point.z - Beside), Top(point.x, point.z + Beside)));
        }

        static float Top(float x, float z)
        {
            int index = grid != null ? grid.IndexAt(x, z) : -1;
            return index >= 0 && grid[index] != CropState.None ? CropMeshes.Height(grid.KindOf(index)) + 0.05f : 0f;
        }

        // Share of the circle that is still uncut, 0..1.
        public static float Cover(Vector3 center, float radius) => grid != null ? grid.Cover(center.x, center.z, radius) : 0f;

        public static void Cut(Vector3 center, float radius)
        {
            if (grid != null && grid.Cut(center.x, center.z, radius) > 0)
                Report(center, radius);
        }

        public static void CutStrip(Vector3 from, Vector3 to, float width)
        {
            if (grid != null && grid.CutStrip(from.x, from.z, to.x, to.z, width) > 0)
                Report((from + to) * 0.5f, Mathf.Max(width, new Vector2(to.x - from.x, to.z - from.z).magnitude) * 0.5f);
        }

        static void Report(Vector3 center, float radius)
        {
            Mown?.Invoke(center, radius);
            Fell?.Invoke(center, radius);
        }

        // Sets it on fire; the fire spreads with the wind by itself.
        public static void Ignite(Vector3 center, float radius) => Ignite(center, radius, CropGrid.DefaultHeat);

        // Heat: how many cells far it can run at most, up to 250.
        public static void Ignite(Vector3 center, float radius, int heat) => grid?.Ignite(center.x, center.z, radius, heat);

        // Rain.
        public static void Extinguish(Vector3 center, float radius) => grid?.Extinguish(center.x, center.z, radius);

        // One step of the fire; places where the last stalk burned down are told.
        internal static void StepFire(List<Vector2> burnedDown)
        {
            burnedDown.Clear();
            grid.StepFire(WindDirection, burnedDown);
            foreach (Vector2 at in burnedDown)
                Fell?.Invoke(new Vector3(at.x, 0f, at.y), CropGrid.BlockSize * 0.7f);
        }

        // A moving dent, as if somebody hidden walked there (the Reaper's trail). Call every frame.
        public static void Wake(Vector3 at, float radius)
        {
            if (grid == null)
                return;
            float now = Time.time;
            int slot = 0;
            for (int i = 0; i < dents.Length; i++)
            {
                Vector3 d = dents[i].At - at;
                d.y = 0f;
                if (now - dents[i].Time < WakeSeconds && d.sqrMagnitude < 6.25f)
                {
                    slot = i;
                    break;
                }
                if (dents[i].Time < dents[slot].Time)
                    slot = i;
            }
            bool fresh = now - dents[slot].Time >= WakeSeconds;
            // the tail follows a little behind, so the trail is longer than the body
            Vector3 tail = fresh ? at : Vector3.Lerp(dents[slot].Tail, at, 1f - Mathf.Exp(-2.5f * Time.deltaTime));
            dents[slot] = new Dent { At = at, Tail = tail, Radius = radius, Time = now };
        }
    }
}
