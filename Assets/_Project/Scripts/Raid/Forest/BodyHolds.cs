using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Who is held (a trap, the water) or slowed (wet boots), as plain rules. Every hold ends by itself, and right after one
    // nobody can be held again: two traps in a row never keep anybody for good.
    public sealed class BodyHolds
    {
        public const float Grace = 1.5f;

        public sealed class Entry
        {
            public object Body;
            // where it is held
            public Vector3 At;
            public float HeldUntil, SlowUntil, Slow;
        }

        readonly List<Entry> entries = new List<Entry>();
        readonly Stack<Entry> spare = new Stack<Entry>();

        public int Count => entries.Count;
        public Entry this[int index] => entries[index];

        Entry Find(object body)
        {
            for (int i = 0; i < entries.Count; i++)
                if (ReferenceEquals(entries[i].Body, body))
                    return entries[i];
            return null;
        }

        Entry Need(object body)
        {
            Entry entry = Find(body);
            if (entry != null)
                return entry;
            entry = spare.Count > 0 ? spare.Pop() : new Entry();
            entry.Body = body;
            entry.HeldUntil = entry.SlowUntil = float.NegativeInfinity;
            entry.Slow = 1f;
            entries.Add(entry);
            return entry;
        }

        public bool IsHeld(object body, float now)
        {
            Entry entry = Find(body);
            return entry != null && now < entry.HeldUntil;
        }

        public bool CanHold(object body, float now)
        {
            Entry entry = Find(body);
            return entry == null || now >= entry.HeldUntil + Grace;
        }

        // False while it is held already, and in the moment after.
        public bool Hold(object body, Vector3 at, float seconds, float now)
        {
            if (seconds <= 0f || !CanHold(body, now))
                return false;
            Entry entry = Need(body);
            entry.At = at;
            entry.HeldUntil = now + seconds;
            return true;
        }

        // factor: how much of its speed is left.
        public void Slow(object body, float factor, float seconds, float now)
        {
            Entry entry = Need(body);
            entry.Slow = Mathf.Clamp(factor, 0.1f, 1f);
            entry.SlowUntil = now + seconds;
        }

        // 0 held, 1 free.
        public float Speed(object body, float now)
        {
            if (entries.Count == 0)
                return 1f;
            Entry entry = Find(body);
            if (entry == null)
                return 1f;
            return now < entry.HeldUntil ? 0f : now < entry.SlowUntil ? entry.Slow : 1f;
        }

        public void Free(object body)
        {
            Entry entry = Find(body);
            if (entry != null)
                Remove(entry);
        }

        // Drops what is over and done with.
        public void Tidy(float now)
        {
            for (int i = entries.Count - 1; i >= 0; i--)
                if (now >= entries[i].HeldUntil + Grace && now >= entries[i].SlowUntil)
                    Remove(entries[i]);
        }

        void Remove(Entry entry)
        {
            entries.Remove(entry);
            entry.Body = null;
            spare.Push(entry);
        }

        public void Clear()
        {
            for (int i = entries.Count - 1; i >= 0; i--)
                Remove(entries[i]);
        }
    }
}
