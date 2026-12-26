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
        Raise, Out, Clock, Mismatch, Prop
    }

    // Collects the small messages of some frames and sends them as one, because the server takes 60 a second and drops the
    // rest. Nothing is lost here and the order stays, whoever they are for.
    public sealed class CoopOutbox
    {
        public const float Every = 0.05f;
        // below the 8 KB of the server and the 60 a second
        public const int MostBytes = 6000, MostPerSecond = 45;

        sealed class Part
        {
            public int To;
            public readonly CoopWriter Data = new CoopWriter();
        }

        readonly Queue<Part> parts = new Queue<Part>();
        readonly Queue<float> sent = new Queue<float>();
        Part last;
        float next;

        public int Waiting => parts.Count;
        // for the measurement of a test
        public long BytesSent { get; private set; }

        public void Add(int to, CoopKind kind, CoopWriter message)
        {
            int length = message != null ? message.Length : 0;
            if (length > MostBytes)
                throw new ArgumentException($"{kind} has {length} bytes");
            if (last == null || last.To != to || last.Data.Length + length + 3 > MostBytes)
            {
                last = new Part { To = to };
                // the first byte belongs to the line
                last.Data.Byte(0);
                parts.Enqueue(last);
            }
            last.Data.Byte((int)kind).Short(length);
            if (length > 0)
                last.Data.Raw(message.Data, 0, length);
        }

        public void Flush(ICoopLine line, float now)
        {
            if (now < next || !line.Up)
                return;
            next = now + Every;
            while (sent.Count > 0 && now - sent.Peek() >= 1f)
                sent.Dequeue();
            while (parts.Count > 0 && sent.Count < MostPerSecond)
            {
                Part part = parts.Dequeue();
                if (part == last)
                    last = null;
                line.Send(CoopOp.Bundle, part.To, part.Data.Data, part.Data.Length);
                BytesSent += part.Data.Length;
                sent.Enqueue(now);
            }
        }

        public void Clear()
        {
            parts.Clear();
            last = null;
        }

        // Takes a bundle apart.
        public static void Read(byte[] bundle, Action<CoopKind, CoopReader> each)
        {
            int at = 1;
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
