using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Dustline.Core
{
    // What a bug report says about the moment it was made. Null or empty values are left out of the text.
    public sealed class BugReportInfo
    {
        public DateTime Time;
        public string Note;
        public string Version;
        public string Scene;
        public string Map;
        public Vector3? Position;
        public float? RaidSeconds;
        public bool? Night;
        public float? Hour;
        public List<string> Quests = new List<string>();
        public float Fps;
        public string Graphics;
        public int Width, Height;
        public string Os;
        public string Device;
        public List<string> Log = new List<string>();
    }

    // The text of a report (report.txt and "Copy text"). Pure, no engine state.
    public static class BugReportText
    {
        public static string Build(BugReportInfo info)
        {
            var text = new StringBuilder();
            text.Append("Escape Dustline bug report\n\n");
            string note = OneLine(info.Note);
            Line(text, "What happened", note.Length > 0 ? note : "(nothing written)");
            Line(text, "Time", info.Time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            Line(text, "Version", info.Version);
            Line(text, "Map", string.IsNullOrEmpty(info.Map) ? info.Scene : $"{info.Map} ({info.Scene})");
            if (info.Position.HasValue)
            {
                Vector3 p = info.Position.Value;
                Line(text, "Player position", FormattableString.Invariant($"x {p.x:0.0}, y {p.y:0.0}, z {p.z:0.0}"));
            }

            if (info.RaidSeconds.HasValue)
                Line(text, "Raid time", Clock(info.RaidSeconds.Value));
            if (info.Night.HasValue)
                Line(text, "Day or night", (info.Night.Value ? "Night raid" : "Day raid") + (info.Hour.HasValue ? $", {HourText(info.Hour.Value)}" : ""));
            Line(text, "Active quests", info.Quests.Count > 0 ? string.Join(", ", info.Quests) : "none");
            Line(text, "FPS", info.Fps.ToString("0", CultureInfo.InvariantCulture));
            Line(text, "Graphics", info.Graphics);
            Line(text, "Resolution", $"{info.Width} x {info.Height}");
            Line(text, "System", info.Os);
            Line(text, "Device", info.Device);

            text.Append("\nLast warnings and errors:\n");
            if (info.Log.Count == 0)
                text.Append("none\n");
            foreach (string line in info.Log)
                text.Append(line).Append('\n');
            return text.ToString();
        }

        static void Line(StringBuilder text, string name, string value)
        {
            if (!string.IsNullOrEmpty(value))
                text.Append(name).Append(": ").Append(value).Append('\n');
        }

        static string OneLine(string s) => string.IsNullOrEmpty(s) ? "" : Regex.Replace(s, @"\s+", " ").Trim();

        static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{s / 60:00}:{s % 60:00}";
        }

        static string HourText(float hour)
        {
            int minutes = Mathf.FloorToInt(Mathf.Repeat(hour, 24f) * 60f);
            return $"{minutes / 60:00}:{minutes % 60:00}";
        }
    }

    // Takes the player's home folder, and with it the name of the account, out of a text.
    public static class PathCleaner
    {
        // C:\Users\Name, C:/Users/Name, /Users/Name, /home/Name, /c/Users/Name. A name may hold spaces, so everything
        // up to the next slash, quote or line end goes.
        static readonly Regex AnyHome = new Regex(@"(?:(?<![A-Za-z])[A-Za-z]:[\\/]+Users|(?<![A-Za-z0-9_]{2})/(?:Users|home))[\\/]+[^\\/\r\n""'<>|:*?]+",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static string Clean(string text, string home = null)
        {
            if (string.IsNullOrEmpty(text))
                return "";

            // a home folder can lie anywhere (D:\Profiles\Name), so the real one goes first, with any kind of slash
            string[] parts = string.IsNullOrEmpty(home) ? new string[0] : home.Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
            {
                string lead = home[0] == '/' || home[0] == '\\' ? @"[\\/]+" : "";
                string pattern = lead + string.Join(@"[\\/]+", Array.ConvertAll(parts, Regex.Escape)) + @"(?![\w-])";
                text = Regex.Replace(text, pattern, "~", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            }

            return AnyHome.Replace(text, "~");
        }
    }

    // The last warnings and errors. The same message again only raises its count, so one broken Update does not push out
    // everything else. Messages come from any thread.
    public sealed class LogTail
    {
        public const int MaxLength = 500;
        const int StackLines = 3;

        sealed class Entry
        {
            public string Time, Kind, Text, Stack;
            public int Count = 1;
        }

        readonly int max;
        readonly List<Entry> entries = new List<Entry>();

        public LogTail(int max = 40) => this.max = Mathf.Max(1, max);

        public void Add(LogType type, string message, string stack, DateTime time)
        {
            if (type == LogType.Log)
                return;

            string text = Cut(message);
            string kind = type.ToString();
            string at = time.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            lock (entries)
            {
                int known = entries.FindIndex(e => e.Kind == kind && e.Text == text);
                Entry entry = known >= 0 ? entries[known] : new Entry { Kind = kind, Text = text, Stack = Top(stack) };
                if (known >= 0)
                {
                    entries.RemoveAt(known);
                    entry.Count++;
                }

                entry.Time = at;
                entries.Add(entry);
                if (entries.Count > max)
                    entries.RemoveAt(0);
            }
        }

        // Oldest first.
        public List<string> Lines(string home = null)
        {
            var lines = new List<string>();
            lock (entries)
                foreach (Entry e in entries)
                    lines.Add(PathCleaner.Clean($"[{e.Time}] {e.Kind}{(e.Count > 1 ? $" x{e.Count}" : "")}: {e.Text}{e.Stack}", home));
            return lines;
        }

        static string Cut(string s)
        {
            s = (s ?? "").Trim();
            return s.Length > MaxLength ? s.Substring(0, MaxLength) + "..." : s;
        }

        static string Top(string stack)
        {
            var text = new StringBuilder();
            string[] lines = (stack ?? "").Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length && i < StackLines; i++)
                text.Append("\n    ").Append(Cut(lines[i]));
            return text.ToString();
        }
    }

    // The folders with the reports, one per report, named by the time. Only the newest are kept.
    public static class BugReportStore
    {
        public const string FolderName = "BugReports", ShotFile = "screenshot.png", TextFile = "report.txt";
        public const int Keep = 20;

        // only folders with such a name are ever deleted
        static readonly Regex Name = new Regex(@"^\d{4}-\d{2}-\d{2}_\d{2}-\d{2}-\d{2}(_\d{2})?$", RegexOptions.CultureInvariant);

        // Writes a report and returns its folder. Without a picture (null) only the text is written.
        public static string Write(string root, DateTime time, string text, byte[] picture)
        {
            string stamp = time.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);
            string folder = Path.Combine(root, stamp);
            for (int i = 2; Directory.Exists(folder); i++)
                folder = Path.Combine(root, $"{stamp}_{i:00}");

            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, TextFile), text);
            if (picture != null)
                File.WriteAllBytes(Path.Combine(folder, ShotFile), picture);
            return folder;
        }

        // The names of the reports that have to go: all but the newest. Other folders are never among them.
        public static List<string> TooOld(IEnumerable<string> names, int keep = Keep)
        {
            var reports = new List<string>();
            foreach (string name in names)
                if (Name.IsMatch(name))
                    reports.Add(name);
            reports.Sort(string.CompareOrdinal);
            return reports.GetRange(0, Mathf.Max(0, reports.Count - Mathf.Max(0, keep)));
        }

        public static void Prune(string root, int keep = Keep)
        {
            if (!Directory.Exists(root))
                return;

            foreach (string name in TooOld(Array.ConvertAll(Directory.GetDirectories(root), Path.GetFileName), keep))
                Directory.Delete(Path.Combine(root, name), true);
        }
    }
}
