using System;
using System.Collections.Generic;
using Dustline.Loot;

namespace Dustline.Raid
{
    // The food and stims that are working right now. They live as long as the raid. The same item again starts its time
    // anew and never counts twice; of different items that touch the same value only the strongest counts. Plain C#.
    public class ActiveBuffs
    {
        public struct Buff
        {
            public ItemDefinition Item;
            public float Until;
        }

        readonly List<Buff> active = new List<Buff>();

        public IReadOnlyList<Buff> Active => active;

        // What all of them do together: per value the best gain plus the worst loss.
        public GearModifiers Sum { get; private set; }

        // Something started or ran out.
        public event Action Changed;

        // Starts the item's effect. False if it has none.
        public bool Add(ItemDefinition item, float now)
        {
            if (item == null || !item.HasEffect)
                return false;

            active.RemoveAll(b => b.Item == item);
            active.Add(new Buff { Item = item, Until = now + item.EffectSeconds });
            Recount();
            return true;
        }

        public bool IsActive(ItemDefinition item, float now) => Remaining(item, now) > 0f;

        public float Remaining(ItemDefinition item, float now)
        {
            for (int i = 0; i < active.Count; i++)
                if (active[i].Item == item)
                    return Math.Max(0f, active[i].Until - now);
            return 0f;
        }

        // Takes out what has run out. The raid calls it every frame.
        public void Tick(float now)
        {
            bool ended = false;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (active[i].Until > now)
                    continue;
                active.RemoveAt(i);
                ended = true;
            }

            if (ended)
                Recount();
        }

        public void Clear()
        {
            if (active.Count == 0)
                return;
            active.Clear();
            Recount();
        }

        void Recount()
        {
            GearModifiers gain = default, loss = default;
            foreach (Buff buff in active)
                for (int i = 0; i < GearModifiers.Count; i++)
                {
                    gain[i] = Math.Max(gain[i], buff.Item.Modifiers[i]);
                    loss[i] = Math.Min(loss[i], buff.Item.Modifiers[i]);
                }

            Sum = gain + loss;
            Changed?.Invoke();
        }
    }
}
