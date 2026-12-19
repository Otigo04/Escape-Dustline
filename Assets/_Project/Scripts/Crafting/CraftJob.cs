using Dustline.Loot;

namespace Dustline.Crafting
{
    // Something a forge is working on. Times are Unix seconds, so it goes on while the game is closed.
    public class CraftJob
    {
        public readonly ItemDefinition Item;
        public readonly int Count;
        public readonly Workshop Workshop;
        public long StartAt { get; private set; }
        public long ReadyAt { get; private set; }

        public CraftJob(ItemDefinition item, int count, Workshop workshop, long startAt, long readyAt)
        {
            Item = item;
            Count = count;
            Workshop = workshop;
            StartAt = startAt;
            ReadyAt = readyAt;
        }

        // moved up when the job before it is cancelled
        public void Reschedule(long startAt)
        {
            long length = ReadyAt - StartAt;
            StartAt = startAt;
            ReadyAt = startAt + length;
        }

        public bool IsReady(long now) => now >= ReadyAt;
        public long SecondsLeft(long now) => ReadyAt > now ? ReadyAt - now : 0;

        // 0 while waiting for the job before it, 1 when done
        public float Progress(long now)
        {
            if (IsReady(now))
                return 1f;
            if (now <= StartAt || ReadyAt <= StartAt)
                return 0f;
            return (now - StartAt) / (float)(ReadyAt - StartAt);
        }
    }
}
