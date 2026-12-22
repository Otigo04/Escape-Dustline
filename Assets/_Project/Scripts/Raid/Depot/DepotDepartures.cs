using System.Collections.Generic;

namespace Dustline.Raid
{
    // What the board and the line in the HUD say about one train.
    public readonly struct Departure
    {
        public readonly string Name;
        public readonly int Track;
        // raid time
        public readonly float Due;
        public readonly string Note;

        public Departure(string name, int track, float due, string note = "")
        {
            Name = name;
            Track = track;
            Due = due;
            Note = note;
        }
    }

    // The words on the board, without a scene.
    public static class DepotDepartures
    {
        public static string NameOf(DepotService service) =>
            service == DepotService.Freight ? "FREIGHT" : service == DepotService.Express ? "EXPRESS" : service == DepotService.The415 ? "THE 4:15" : "SHUNTER";

        // 255 s is 04:15
        public static string BoardTime(float raidTime)
        {
            int s = (int)(raidTime < 0f ? 0f : raidTime);
            return $"{s / 60:00}:{s % 60:00}";
        }

        // "EXPRESS 0:24   THE 4:15 3:02"
        public static string HudLine(List<Departure> next, float now, int most = 2)
        {
            string line = "";
            for (int i = 0; i < next.Count && i < most; i++)
            {
                if (i > 0)
                    line += "   ";
                float wait = next[i].Due - now;
                line += next[i].Name + " " + (wait > 0f ? ExitRules.Clock(wait) : "NOW");
            }
            return line;
        }
    }
}
