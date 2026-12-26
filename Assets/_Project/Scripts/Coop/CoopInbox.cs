using System;
using System.Collections.Generic;

namespace Dustline.Coop
{
    // The other end of CoopOutbox: lets numbered bundles through once and in their order, and tells the sender how far it is.
    public sealed class CoopInbox
    {
        // the rows a bundle can be numbered in: not at all, one row for everybody, one for this seat
        // Pack: several numbered ones that are sent again, each with its length before it
        public const int Loose = 0, ForAll = 1, ForOne = 2, Pack = 3;
        const float TellEvery = 0.25f;

        sealed class Row
        {
            public int Next;
            public bool Tell;
            // came before their turn
            public readonly Dictionary<int, byte[]> Early = new Dictionary<int, byte[]>();
        }

        readonly Dictionary<(int from, int row), Row> rows = new Dictionary<(int, int), Row>();
        readonly List<byte[]> due = new List<byte[]>();
        readonly CoopWriter w = new CoopWriter();
        float nextTell;

        // What can be read now, valid until the next call: nothing if one before it is missing, several if it was the missing one.
        public IReadOnlyList<byte[]> Take(int from, byte[] bundle)
        {
            due.Clear();
            if (bundle.Length < CoopOutbox.Head)
                return due;
            if (bundle[1] != Pack)
            {
                One(from, bundle);
                return due;
            }
            for (int at = CoopOutbox.Head; at + 2 < bundle.Length;)
            {
                int length = bundle[at] | bundle[at + 1] << 8;
                at += 2;
                if (length < CoopOutbox.Head || at + length > bundle.Length)
                    break;
                One(from, bundle.AsSpan(at, length).ToArray());
                at += length;
            }
            return due;
        }

        void One(int from, byte[] bundle)
        {
            int kind = bundle[1];
            if (kind != ForAll && kind != ForOne)
            {
                due.Add(bundle);
                return;
            }
            int number = bundle[2] | bundle[3] << 8 | bundle[4] << 16 | bundle[5] << 24;
            if (!rows.TryGetValue((from, kind), out Row row))
                rows[(from, kind)] = row = new Row();
            row.Tell = true;
            if (number >= row.Next)
                row.Early[number] = bundle;
            while (row.Early.TryGetValue(row.Next, out byte[] ready))
            {
                row.Early.Remove(row.Next++);
                due.Add(ready);
            }
        }

        public void Tick(CoopOutbox box, float now)
        {
            if (now < nextTell)
                return;
            nextTell = now + TellEvery;
            foreach (KeyValuePair<(int from, int row), Row> one in rows)
            {
                Row row = one.Value;
                if (!row.Tell)
                    continue;
                row.Tell = false;
                box.Add(one.Key.from, CoopKind.Ack, w.Clear().Bool(one.Key.row == ForAll).Int(row.Next).Bool(row.Early.Count > 0));
            }
        }

        public void Clear() => rows.Clear();
    }
}
