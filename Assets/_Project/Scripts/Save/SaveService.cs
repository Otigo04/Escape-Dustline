using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Dustline.Save
{
    // Reads and writes the save file in one folder.
    //
    // Writing: JSON goes to save.tmp first, the previous file is kept as save.bak, then the new file takes its place.
    // Reading: save.json, then save.tmp (a write that was cut off after the old file was removed), then save.bak, then the daily copies.
    // On top of that the first write of a day keeps the file as it was before, for the last days (DailyFolder).
    // A file that cannot be read is copied to save.corrupt.json before anything is overwritten, so nothing is lost silently.
    // A file of a newer version of the game is not damaged: it is left alone, neither replaced by an older backup nor
    // overwritten (NewerSave). The player has to update the game.
    public class SaveService
    {
        public const string FileName = "save.json";
        public const string TempFileName = "save.tmp";
        public const string BackupFileName = "save.bak";
        public const string CorruptFileName = "save.corrupt.json";

        public const string DailyFolder = "SaveBackups";
        public const int DaysKept = 5;
        const string DailyPrefix = "save_", DailyPattern = "save_????-??-??.json";

        readonly string directory;
        readonly Func<DateTime> now;

        public SaveService(string directory, Func<DateTime> now = null)
        {
            this.directory = directory;
            this.now = now ?? (() => DateTime.Now);
        }

        public string MainPath => Path.Combine(directory, FileName);
        string TempPath => Path.Combine(directory, TempFileName);
        string BackupPath => Path.Combine(directory, BackupFileName);
        string CorruptPath => Path.Combine(directory, CorruptFileName);

        // True if the last Load found the progress of a newer version of the game. Nothing may be written then.
        public bool NewerSave { get; private set; }

        // Returns null if there is nothing usable (new game, or NewerSave). The warning says what went wrong, or is null.
        public SaveData Load(out string warning)
        {
            warning = null;
            NewerSave = false;
            bool mainExists = File.Exists(MainPath);

            string problem = null;
            if (mainExists)
            {
                if (TryRead(MainPath, out SaveData main, out problem))
                    return main;
                if (NewerSave)
                {
                    warning = NewerWarning(problem);
                    return null;
                }
            }

            var fallbacks = new List<string> { TempPath, BackupPath };
            fallbacks.AddRange(DailyCopies());
            foreach (string fallback in fallbacks)
            {
                if (!File.Exists(fallback))
                    continue;

                if (TryRead(fallback, out SaveData restored, out string fallbackProblem))
                {
                    if (mainExists)
                        KeepCorruptCopy();

                    warning = mainExists
                        ? $"Save file could not be read ({problem}). Restored from {Path.GetFileName(fallback)}."
                        : $"Save file was missing. Restored from {Path.GetFileName(fallback)}.";
                    return restored;
                }

                if (NewerSave)
                {
                    warning = NewerWarning(fallbackProblem);
                    return null;
                }

                problem ??= fallbackProblem;
            }

            if (mainExists)
            {
                KeepCorruptCopy();
                warning = $"Save file could not be read ({problem}). Starting a new game, the old file is kept as {CorruptFileName}.";
            }

            return null;
        }

        static string NewerWarning(string problem) => $"The save file was {problem}. It is left untouched, the game needs an update.";

        public void Write(SaveData data)
        {
            bool mainExists = File.Exists(MainPath);
            bool mainReadable = mainExists && TryRead(MainPath, out _, out _);
            if (mainExists && !mainReadable && NewerSave)
                throw new InvalidOperationException("the save file belongs to a newer version of the game");

            Directory.CreateDirectory(directory);

            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(TempPath, json);

            if (mainExists)
            {
                // Only a readable file becomes the backup, so a damaged file never replaces a good backup.
                if (mainReadable)
                {
                    File.Copy(MainPath, BackupPath, true);
                    KeepDailyCopy();
                }

                File.Delete(MainPath);
            }

            File.Move(TempPath, MainPath);
        }

        // The daily copies, newest first.
        public List<string> DailyCopies()
        {
            string folder = Path.Combine(directory, DailyFolder);
            var files = new List<string>();
            if (Directory.Exists(folder))
                files.AddRange(Directory.GetFiles(folder, DailyPattern));
            files.Sort((a, b) => string.CompareOrdinal(Path.GetFileName(b), Path.GetFileName(a)));
            return files;
        }

        // Best effort: a copy that fails must not stop the save itself.
        void KeepDailyCopy()
        {
            try
            {
                string day = now().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                string path = Path.Combine(directory, DailyFolder, DailyPrefix + day + ".json");
                if (File.Exists(path))
                    return;

                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.Copy(MainPath, path);
                List<string> copies = DailyCopies();
                for (int i = DaysKept; i < copies.Count; i++)
                    File.Delete(copies[i]);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning("No daily copy of the save: " + exception.Message);
            }
        }

        bool TryRead(string path, out SaveData data, out string problem)
        {
            data = null;
            problem = null;
            NewerSave = false;

            try
            {
                string json = File.ReadAllText(path);
                data = JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception exception)
            {
                // Anything can be in a damaged file, so every failure to read it counts as "unreadable".
                problem = exception.GetType().Name;
                return false;
            }

            if (data == null || data.version <= 0)
            {
                problem = "not a Dustline save";
                data = null;
                return false;
            }

            if (data.version > SaveData.CurrentVersion)
            {
                problem = $"saved by a newer version ({data.version})";
                NewerSave = true;
                data = null;
                return false;
            }

            Migrate(data);
            return true;
        }

        // Upgrades old files to the current layout. Version 1 is the first one, so there is nothing to do yet.
        static void Migrate(SaveData data)
        {
            data.storage ??= new System.Collections.Generic.List<SavedStack>();
            data.placed ??= new System.Collections.Generic.List<BaseBuilding.PlacedObject>();
            data.ownedDecorations ??= new System.Collections.Generic.List<SavedDecoration>();
            data.version = SaveData.CurrentVersion;
        }

        void KeepCorruptCopy()
        {
            try
            {
                if (File.Exists(MainPath))
                    File.Copy(MainPath, CorruptPath, true);
            }
            catch (IOException)
            {
                // Best effort only.
            }
        }
    }
}
