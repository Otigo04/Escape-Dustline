using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Audio
{
    // Every sound of the game: id -> variations. Built by Dustline > Audio > Rebuild Sound Library (and automatically after
    // the files under Assets/_Project/Audio change). The file name gives the id ("shot_rifle_03.wav" -> "shot_rifle"),
    // the folder gives the category.
    [CreateAssetMenu(menuName = "Dustline/Sound Library", fileName = "SoundLibrary")]
    public sealed class SoundLibrary : ScriptableObject
    {
        public const string ResourcePath = "Audio/SoundLibrary";

        [Serializable]
        public sealed class Entry
        {
            public string id;
            public SoundCategory category;
            public AudioClip[] clips = Array.Empty<AudioClip>();
        }

        [SerializeField] List<Entry> entries = new List<Entry>();

        Dictionary<string, Entry> lookup;

        public IReadOnlyList<Entry> Entries => entries;

        public void SetEntries(List<Entry> list)
        {
            entries = list;
            lookup = null;
        }

        public Entry Find(string id)
        {
            if (lookup == null)
            {
                lookup = new Dictionary<string, Entry>(entries.Count);
                foreach (Entry e in entries)
                    if (e != null && !string.IsNullOrEmpty(e.id))
                        lookup[e.id] = e;
            }

            return id != null && lookup.TryGetValue(id, out Entry entry) ? entry : null;
        }

        // "shot_rifle_03" -> "shot_rifle". Names without a two-digit suffix are their own id.
        public static string IdFromFileName(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return fileName;
            int us = fileName.LastIndexOf('_');
            if (us > 0 && us == fileName.Length - 3 && char.IsDigit(fileName[us + 1]) && char.IsDigit(fileName[us + 2]))
                return fileName.Substring(0, us);
            return fileName;
        }

        public static bool TryCategory(string folderName, out SoundCategory category) =>
            Enum.TryParse(folderName, true, out category);
    }
}
