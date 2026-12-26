using System;
using System.Collections.Generic;

namespace Dustline.Coop
{
    // Who sits where, as the server says (op 100).
    [Serializable]
    public sealed class CoopRoster
    {
        public string map = "";
        public bool started;
        public int you;
        public List<CoopSeat> players = new List<CoopSeat>();

        public CoopSeat Seat(int slot) => players.Find(p => p.slot == slot);
    }

    [Serializable]
    public sealed class CoopSeat
    {
        public int slot;
        public string userId = "", name = "", code = "";
        public int level = 1;
        // false: the line broke, the seat is kept for a while
        public bool here;

        public string Shown => name.Length > 0 ? name : code;
    }

    // The way to the others in a raid. The server only passes on; seat 0 is the host, whose game decides.
    // Everything here happens on the main thread, inside of Tick.
    public interface ICoopLine
    {
        // null until the server has let this player in
        CoopRoster Roster { get; }
        bool Closed { get; }
        // the line is there right now
        bool Up { get; }

        event Action<CoopRoster> RosterChanged;
        // the seat it comes from, the op, the data; its first byte belongs to the line
        event Action<int, int, byte[]> Received;
        // the raid is over for good: HOST_LEFT, CLOSED, or why nobody was let in
        event Action<string> Ended;

        // to: CoopOp.Others or a seat. The first byte of the data is free, the line writes the seat there.
        void Send(int op, int to, byte[] data, int length);
        void Tick(float now);
        void Leave();
    }

    public static class CoopOp
    {
        public const int Bundle = 1;
        public const int Roster = 100, Begin = 101, End = 102;
        public const int Others = 255;
    }
}
