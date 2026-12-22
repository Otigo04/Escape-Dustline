using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The marshalling yard as numbers: which wagons stand where on the sidings, and what the shunter may do with them.
    // He works from one end (u = 0) of a siding: pushes the first wagon and whatever it runs into, or pulls the first
    // coupled ones towards him. On every siding a gap wide enough to walk through stays open at every moment, him
    // included, so there is always a way from south to north.
    public sealed class ShuntYard
    {
        // a gap a body fits through with room to spare, and wagons this close count as coupled
        public const float Pass = 2.4f;
        public const float Coupling = 0.4f, Coupled = 0.8f;
        public const float LocoLength = 7f;
        // a wagon length and more
        public const float MoveFrom = 10.4f, MoveTo = 24f;
        const float Step = 0.25f;

        public readonly struct Move
        {
            public readonly int Siding;
            // wagons that hang on the loco (pull) or 1 (push)
            public readonly int Count;
            // away from the loco's end, negative = pulls
            public readonly float By;

            public Move(int siding, int count, float by)
            {
                Siding = siding;
                Count = count;
                By = by;
            }
        }

        readonly float length;
        // per siding, by distance: the middle of each wagon and half its length
        readonly List<float>[] middle;
        readonly List<float>[] half;
        readonly List<float> scratch = new List<float>(8);

        public ShuntYard(int sidings, float sidingLength)
        {
            length = sidingLength;
            middle = new List<float>[sidings];
            half = new List<float>[sidings];
            for (int i = 0; i < sidings; i++)
            {
                middle[i] = new List<float>(8);
                half[i] = new List<float>(8);
            }
        }

        public int Sidings => middle.Length;
        public int Count(int siding) => middle[siding].Count;
        public float Middle(int siding, int wagon) => middle[siding][wagon];

        // Three or four wagons of one length on a siding, some of them coupled, with a way through. Their middles.
        public static List<float> Row(System.Random random, float sidingLength, float halfLength)
        {
            int count = 3 + random.Next(2);
            float room = sidingLength - LocoLength - 2f * Pass - count * 2f * halfLength;
            var row = new List<float>(count);
            float at = LocoLength + 2f * Pass;
            for (int i = 0; i < count; i++)
            {
                bool couple = i > 0 && random.Next(2) == 0;
                float gap = couple ? Coupling : i == 0 ? (float)random.NextDouble() * room * 0.5f : Pass + (float)random.NextDouble() * 5f;
                gap = Mathf.Min(gap, room);
                if (i > 0 && gap < Pass)
                    gap = Mathf.Min(Coupling, room);
                room -= gap;
                at += gap;
                row.Add(at + halfLength);
                at += 2f * halfLength;
            }
            return row;
        }

        // Returns its place in the row; add them in any order.
        public int Add(int siding, float at, float halfLength)
        {
            int i = 0;
            while (i < middle[siding].Count && middle[siding][i] < at)
                i++;
            middle[siding].Insert(i, at);
            half[siding].Insert(i, halfLength);
            return i;
        }

        // Where the face of the first wagon is.
        public float Face(int siding) => Count(siding) == 0 ? length : middle[siding][0] - half[siding][0];

        // Fills `into` with the middles of all wagons of the siding when this much of the move is done (0..|By|).
        public void At(Move move, float done, List<float> into)
        {
            into.Clear();
            List<float> m = middle[move.Siding], h = half[move.Siding];
            for (int i = 0; i < m.Count; i++)
            {
                float at = m[i];
                if (move.By < 0f)
                    at -= i < move.Count ? done : 0f;
                else if (i == 0)
                    at += done;
                else if (done > 0f)
                    at = Mathf.Max(at, into[i - 1] + h[i - 1] + h[i] + Coupling);
                into.Add(at);
            }
        }

        public void Finish(Move move)
        {
            At(move, Mathf.Abs(move.By), scratch);
            for (int i = 0; i < scratch.Count; i++)
                middle[move.Siding][i] = scratch[i];
        }

        // Is there a way across the siding as the wagons stand now?
        public bool Open(int siding) => HasGap(siding, middle[siding], -1f);

        // The same in the middle of a move, with the loco at the first wagon.
        public bool OpenDuring(Move move, float done)
        {
            At(move, done, scratch);
            return HasGap(move.Siding, scratch, LocoLength);
        }

        // loco: its length when it stands against the first wagon, below 0 = not here
        bool HasGap(int siding, List<float> at, float loco)
        {
            List<float> h = half[siding];
            float from = 0f;
            for (int i = 0; i < at.Count; i++)
            {
                float face = at[i] - h[i] - (i == 0 && loco > 0f ? loco + Coupling : 0f);
                if (face - from >= Pass)
                    return true;
                from = at[i] + h[i];
            }
            return length - from >= Pass;
        }

        // While the loco drives in or out it may be anywhere before the first wagon.
        bool OpenWhileDriving(int siding, List<float> at)
        {
            List<float> h = half[siding];
            if (at.Count == 0 || at[0] - h[0] >= LocoLength + 2f * Pass)
                return true;
            for (int i = 1; i < at.Count; i++)
                if (at[i] - h[i] - at[i - 1] - h[i - 1] >= Pass)
                    return true;
            return length - at[at.Count - 1] - h[at.Count - 1] >= Pass;
        }

        public bool Allowed(Move move)
        {
            int count = Count(move.Siding);
            float by = Mathf.Abs(move.By);
            if (count == 0 || by < MoveFrom - 0.001f || !OpenWhileDriving(move.Siding, middle[move.Siding]))
                return false;
            List<float> m = middle[move.Siding], h = half[move.Siding];
            if (move.By < 0f)
            {
                if (move.Count < 1 || move.Count > count || m[0] - h[0] - by < 0f)
                    return false;
                for (int i = 1; i < move.Count; i++)
                    if (m[i] - h[i] - m[i - 1] - h[i - 1] > Coupled)
                        return false;
            }

            for (float done = 0f; ; done += Step)
            {
                At(move, Mathf.Min(done, by), scratch);
                if (scratch[count - 1] + h[count - 1] > length || !HasGap(move.Siding, scratch, LocoLength))
                    return false;
                if (done >= by)
                    break;
            }
            return HasGap(move.Siding, scratch, -1f) && OpenWhileDriving(move.Siding, scratch);
        }

        // A move that is allowed, never on the siding of the last one if another will do. False: nothing can be moved.
        public bool Find(System.Random random, int last, out Move move)
        {
            for (int round = 0; round < 2; round++)
            {
                int start = random.Next(Sidings);
                for (int i = 0; i < Sidings; i++)
                {
                    int siding = (start + i) % Sidings;
                    if (round == 0 && siding == last)
                        continue;
                    for (int tries = 0; tries < 12; tries++)
                    {
                        float by = MoveFrom + (float)random.NextDouble() * (MoveTo - MoveFrom);
                        bool pull = random.Next(2) == 0;
                        move = new Move(siding, pull ? 1 + random.Next(Mathf.Max(1, Count(siding))) : 1, pull ? -by : by);
                        if (Allowed(move))
                            return true;
                    }
                }
            }
            move = default;
            return false;
        }
    }
}
