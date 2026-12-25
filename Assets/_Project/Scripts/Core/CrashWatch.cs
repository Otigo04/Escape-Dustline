using System;
using System.IO;

namespace Dustline.Core
{
    // Notices that the game went down while it was on screen. A file holds the latest facts as long as the game runs in the
    // foreground; leaving it in the normal way (home button, quit) deletes the file. If it is still there at the next
    // start, the game crashed, froze or was killed. Stays on the device like every bug report. Plain files, no engine state.
    public sealed class CrashWatch
    {
        public const string FileName = "running.txt";

        readonly string path;

        public CrashWatch(string directory) => path = Path.Combine(directory, FileName);

        // What the last session wrote before it went down, or null after a normal end. Read once, at the start.
        public string TakeLast()
        {
            try
            {
                if (!File.Exists(path))
                    return null;
                string text = File.ReadAllText(path);
                File.Delete(path);
                // a write that was cut off leaves an empty file, that still is a crash
                return text.Length > 0 ? text : "(no details)";
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return null;
            }
        }

        // Watching must never disturb the game: a full disk only means there is no report.
        public void Running(string facts)
        {
            try
            {
                File.WriteAllText(path, facts);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
            }
        }

        public void Left()
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
            }
        }
    }
}
