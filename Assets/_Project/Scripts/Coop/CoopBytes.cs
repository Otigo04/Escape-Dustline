using System;
using System.Text;
using UnityEngine;

namespace Dustline.Coop
{
    // Writes one message of a co-op raid as small as it reasonably gets.
    public sealed class CoopWriter
    {
        // places on 1/64 m, enough for maps up to 1 km across
        public const float Grid = 64f;

        byte[] data = new byte[128];

        public int Length { get; private set; }
        public byte[] Data => data;

        public CoopWriter Clear()
        {
            Length = 0;
            return this;
        }

        void Room(int more)
        {
            if (Length + more > data.Length)
                Array.Resize(ref data, Mathf.Max(data.Length * 2, Length + more));
        }

        public CoopWriter Byte(int value)
        {
            Room(1);
            data[Length++] = (byte)value;
            return this;
        }

        public CoopWriter Bool(bool value) => Byte(value ? 1 : 0);

        public CoopWriter Short(int value) => Byte(value & 255).Byte((value >> 8) & 255);

        public CoopWriter Int(int value) => Short(value & 0xffff).Short((value >> 16) & 0xffff);

        public CoopWriter Float(float value) => Int(BitConverter.SingleToInt32Bits(value));

        public CoopWriter Place(Vector3 at) => Short(Cell(at.x)).Short(Cell(at.y)).Short(Cell(at.z));

        static int Cell(float value) => Mathf.Clamp(Mathf.RoundToInt(value * Grid), short.MinValue, short.MaxValue);

        // a direction or anything else within -1 to 1
        public CoopWriter Unit(Vector3 way) => Short(Mathf.RoundToInt(Mathf.Clamp(way.x, -1f, 1f) * 32767f))
            .Short(Mathf.RoundToInt(Mathf.Clamp(way.y, -1f, 1f) * 32767f)).Short(Mathf.RoundToInt(Mathf.Clamp(way.z, -1f, 1f) * 32767f));

        // degrees
        public CoopWriter Angle(float degrees) => Short(Mathf.RoundToInt(Mathf.Repeat(degrees, 360f) / 360f * 65536f) & 0xffff);

        // 0 to 1
        public CoopWriter Share(float value) => Short(Mathf.CeilToInt(Mathf.Clamp01(value) * 65535f));

        public CoopWriter Text(string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text ?? "");
            Short(bytes.Length);
            return Raw(bytes, 0, bytes.Length);
        }

        public CoopWriter Raw(byte[] from, int start, int count)
        {
            Room(count);
            Buffer.BlockCopy(from, start, data, Length, count);
            Length += count;
            return this;
        }
    }

    // Reads it back in the same order. A message that is too short throws, whoever reads messages of others catches it.
    public sealed class CoopReader
    {
        readonly byte[] data;
        readonly int end;
        int at;

        public CoopReader(byte[] data, int start, int count)
        {
            if (start < 0 || count < 0 || start + count > data.Length)
                throw new FormatException("message too short");
            this.data = data;
            at = start;
            end = start + count;
        }

        public int Left => end - at;

        // Another reader, so many bytes further on. This one stays where it is.
        public CoopReader After(int bytes) => new CoopReader(data, Math.Min(at + Math.Max(bytes, 0), end), Math.Max(end - at - Math.Max(bytes, 0), 0));

        public int Byte() => at < end ? data[at++] : throw new FormatException("message too short");
        public bool Bool() => Byte() != 0;
        public int UShort() => Byte() | Byte() << 8;
        public int Short() => (short)UShort();
        public int Int() => UShort() | UShort() << 16;

        // never a number nobody can calculate with
        public float Float()
        {
            float value = BitConverter.Int32BitsToSingle(Int());
            return float.IsNaN(value) || float.IsInfinity(value) ? 0f : value;
        }

        public Vector3 Place() => new Vector3(Short() / CoopWriter.Grid, Short() / CoopWriter.Grid, Short() / CoopWriter.Grid);
        public Vector3 Unit() => new Vector3(Short() / 32767f, Short() / 32767f, Short() / 32767f);
        public float Angle() => UShort() / 65536f * 360f;
        public float Share() => UShort() / 65535f;

        public string Text()
        {
            int count = UShort();
            if (count > Left)
                throw new FormatException("message too short");
            string text = Encoding.UTF8.GetString(data, at, count);
            at += count;
            return text;
        }
    }
}
