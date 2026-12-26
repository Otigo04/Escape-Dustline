using System;
using System.Collections.Generic;

namespace Dustline.Coop
{
    // What a message is about. The numbers go over the line: only add at the end.
    public enum CoopKind : byte
    {
        Start, Ready, Go, Look, Player, Shot, Throw,
        Enemy, EnemiesDone, EnemyMove, EnemyLife, EnemyDown, EnemyShot, EnemyRise,
        Hit, PropHit, PropDown, DoorOpen, Hurt,
        Ask, Open, Grant, Refuse, Done, Opened,
        Item, ItemCount, ItemGone, ItemUndo,
        Raise, Out, Clock, Mismatch, Prop, Ack
    }

    // Collects the small messages of some frames and sends them as one, because the server takes 60 a second and drops the
    // rest. What has happened gets a number and is kept until everybody it is for has said that it arrived; if that takes too
    // long it goes out again. So a line that breaks, or a server that drops something, loses nothing and changes no order.
    // Where somebody stands is old a moment later: that is never sent twice.
    // The head of a bundle: a byte for the line, the row it is numbered in (CoopInbox), the number.
    public sealed class CoopOutbox
    {
        public const float Every = 0.05f;
        // below the 8 KB of the server and the 60 a second
        public const int MostBytes = 6000, MostPerSecond = 45;
        public const int Head = 6;
        // what goes out for the second time: so big, so many at once
        const int MostInPack = 7800, MostPacks = 6;
        // without a word about it for so long, it is sent again; earlier when the other side says that something is missing
        public const float AgainAfter = 1.2f, AgainAsked = 0.4f;

        sealed class Part
        {
            public int To;
            public bool Lasting;
            public readonly CoopWriter Data = new CoopWriter();
            // only what has happened, for the second time
            public CoopWriter Kept;
        }

        sealed class Row
        {
            public int Next;
            public readonly Queue<(int number, CoopWriter data)> Kept = new Queue<(int, CoopWriter)>();
        }

        // how far a seat is in a row
        sealed class Mark
        {
            public int Has;
            public float Since;
            public bool Missing;
        }

        readonly Queue<Part> parts = new Queue<Part>();
        readonly Queue<float> sent = new Queue<float>();
        readonly Dictionary<int, Row> rows = new Dictionary<int, Row>();
        readonly Dictionary<(int row, int seat), Mark> marks = new Dictionary<(int, int), Mark>();
        Part last;
        float next;

        public int Waiting => parts.Count;
        // sent, but not everybody has it
        public int Open
        {
            get
            {
                int n = 0;
                foreach (Row row in rows.Values)
                    n += row.Kept.Count;
                return n;
            }
        }
        // for the measurement of a test
        public long BytesSent { get; private set; }
        public int SentAgain { get; private set; }

        public static bool Fleeting(CoopKind kind) => kind == CoopKind.Player || kind == CoopKind.Shot || kind == CoopKind.EnemyMove ||
            kind == CoopKind.EnemyLife || kind == CoopKind.EnemyShot || kind == CoopKind.Clock || kind == CoopKind.Ready || kind == CoopKind.Ack;

        public void Add(int to, CoopKind kind, CoopWriter message)
        {
            int length = message != null ? message.Length : 0;
            if (length > MostBytes)
                throw new ArgumentException($"{kind} has {length} bytes");
            if (last == null || last.To != to || last.Data.Length + length + 3 > MostBytes)
            {
                last = new Part { To = to };
                WriteHead(last.Data);
                parts.Enqueue(last);
            }
            Write(last.Data, kind, message, length);
            if (Fleeting(kind))
                return;
            last.Lasting = true;
            if (last.Kept == null)
                WriteHead(last.Kept = new CoopWriter());
            Write(last.Kept, kind, message, length);
        }

        static void WriteHead(CoopWriter w) => w.Byte(0).Byte(CoopInbox.Loose).Int(0);

        static void Write(CoopWriter w, CoopKind kind, CoopWriter message, int length)
        {
            w.Byte((int)kind).Short(length);
            if (length > 0)
                w.Raw(message.Data, 0, length);
        }

        static void Number(CoopWriter w, int to, int number)
        {
            w.Data[1] = (byte)(to == CoopOp.Others ? CoopInbox.ForAll : CoopInbox.ForOne);
            for (int i = 0; i < 4; i++)
                w.Data[2 + i] = (byte)(number >> (8 * i));
        }

        // The next Flush sends.
        public bool Due(ICoopLine line, float now) => now >= next && line.Up;

        public void Flush(ICoopLine line, float now)
        {
            if (!Due(line, now))
                return;
            // on average exactly so often, whatever the frames are like
            next = Math.Max(next + Every, now + Every * 0.5f);
            while (sent.Count > 0 && now - sent.Peek() >= 1f)
                sent.Dequeue();
            Again(line, now);
            while (parts.Count > 0 && sent.Count < MostPerSecond)
            {
                Part part = parts.Dequeue();
                if (part == last)
                    last = null;
                if (part.Lasting)
                    Keep(line, part, now);
                Send(line, part.To, part.Data, now);
            }
        }

        void Send(ICoopLine line, int to, CoopWriter data, float now)
        {
            line.Send(CoopOp.Bundle, to, data.Data, data.Length);
            BytesSent += data.Length;
            sent.Enqueue(now);
        }

        void Keep(ICoopLine line, Part part, float now)
        {
            if (!rows.TryGetValue(part.To, out Row row))
                rows[part.To] = row = new Row();
            int number = row.Next++;
            Number(part.Data, part.To, number);
            Number(part.Kept, part.To, number);
            bool anybody = false;
            foreach (int seat in SeatsOf(line, part.To))
            {
                anybody = true;
                Mark mark = MarkOf(part.To, seat);
                // everything before has arrived: the patience begins with this one
                if (mark.Has == number)
                    mark.Since = now;
            }
            if (anybody)
                row.Kept.Enqueue((number, part.Kept));
        }

        Mark MarkOf(int row, int seat)
        {
            if (!marks.TryGetValue((row, seat), out Mark mark))
                marks[(row, seat)] = mark = new Mark();
            return mark;
        }

        static IEnumerable<int> SeatsOf(ICoopLine line, int to)
        {
            CoopRoster roster = line.Roster;
            if (roster == null)
                yield break;
            foreach (CoopSeat seat in roster.players)
                if (seat.slot != roster.you && (to == CoopOp.Others || to == seat.slot))
                    yield return seat.slot;
        }

        // What did not arrive goes out once more, from the first missing one on.
        void Again(ICoopLine line, float now)
        {
            foreach (KeyValuePair<int, Row> one in rows)
            {
                Row row = one.Value;
                Trim(line, one.Key, row);
                if (row.Kept.Count == 0)
                    continue;
                foreach (int seat in SeatsOf(line, one.Key))
                {
                    Mark mark = MarkOf(one.Key, seat);
                    if (mark.Has >= row.Next || !line.Roster.Seat(seat).here || now - mark.Since < (mark.Missing ? AgainAsked : AgainAfter))
                        continue;
                    if (Pack(line, row, seat, mark.Has, now))
                    {
                        mark.Since = now;
                        mark.Missing = false;
                    }
                }
            }
        }

        // Many small ones in one message: after a break there may be hundreds of them. False: no room for a message now.
        bool Pack(ICoopLine line, Row row, int seat, int from, float now)
        {
            CoopWriter pack = null;
            int left = MostPacks;
            foreach ((int number, CoopWriter data) in row.Kept)
            {
                if (number < from)
                    continue;
                if (pack != null && pack.Length + data.Length + 2 > MostInPack)
                {
                    Send(line, seat, pack, now);
                    SentAgain++;
                    pack = null;
                    left--;
                }
                if (left == 0 || sent.Count >= MostPerSecond)
                    return left < MostPacks;
                pack ??= new CoopWriter().Byte(0).Byte(CoopInbox.Pack).Int(0);
                pack.Short(data.Length).Raw(data.Data, 0, data.Length);
            }
            if (pack == null)
                return left < MostPacks;
            Send(line, seat, pack, now);
            SentAgain++;
            return true;
        }

        // Whoever has left the group is not waited for.
        void Trim(ICoopLine line, int to, Row row)
        {
            int all = row.Next;
            foreach (int seat in SeatsOf(line, to))
                all = Math.Min(all, MarkOf(to, seat).Has);
            while (row.Kept.Count > 0 && row.Kept.Peek().number < all)
                row.Kept.Dequeue();
        }

        // The seat has everything before this number. missing: later ones came, this one did not.
        public void Arrived(int seat, bool forAll, int before, bool missing, float now)
        {
            Mark mark = MarkOf(forAll ? CoopOp.Others : seat, seat);
            if (before > mark.Has)
            {
                mark.Has = before;
                mark.Since = now;
            }
            mark.Missing = missing;
        }

        public void Clear()
        {
            parts.Clear();
            rows.Clear();
            marks.Clear();
            last = null;
        }

        // Takes a bundle apart.
        public static void Read(byte[] bundle, Action<CoopKind, CoopReader> each)
        {
            int at = Head;
            while (at + 3 <= bundle.Length)
            {
                var kind = (CoopKind)bundle[at];
                int length = bundle[at + 1] | bundle[at + 2] << 8;
                at += 3;
                each(kind, new CoopReader(bundle, at, length));
                at += length;
            }
        }
    }
}
