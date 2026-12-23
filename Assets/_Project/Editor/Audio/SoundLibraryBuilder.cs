using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Audio;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Import settings for everything under Assets/_Project/Audio and the SoundLibrary that lists it.
    //   Sfx: mono, Vorbis. Short clips (< ~200 KB as PCM) Decompress On Load (no per-play CPU), longer ones Compressed In
    //   Memory. Preloaded. Mobile: footsteps, foley and UI at 32 kHz (they carry nothing above 16 kHz), weapons and impacts
    //   keep 44.1 kHz for the transients.
    //   Music: stereo, Streaming, load in background. Ambience: stereo beds, Compressed In Memory.
    // The library is rebuilt automatically after files there change (WAV, OGG or MP3; names see Scripts/Audio/SoundIds.cs).
    public class SoundLibraryBuilder : AssetPostprocessor
    {
        public const string AudioRoot = "Assets/_Project/Audio";
        public const string LibraryPath = "Assets/_Project/Resources/Audio/SoundLibrary.asset";

        static bool scheduled;

        static bool IsOurs(string path) => path.Replace('\\', '/').StartsWith(AudioRoot + "/");

        static bool IsAudio(string path)
        {
            string ending = Path.GetExtension(path).ToLowerInvariant();
            return ending == ".wav" || ending == ".ogg" || ending == ".mp3";
        }

        // a new number imports every sound again
        public override uint GetVersion() => 4;

        void OnPreprocessAudio()
        {
            if (!IsOurs(assetPath))
                return;

            var importer = (AudioImporter)assetImporter;
            string path = assetPath.Replace('\\', '/');
            bool music = path.Contains("/Music/");
            bool ambience = path.Contains("/Ambience/");
            long bytes = File.Exists(path) ? new FileInfo(path).Length : 0;

            importer.forceToMono = !(music || (ambience && path.Contains("/Beds/")));
            // The files carry their level. Unity would lift every mono sound to full scale, a footstep as loud as a shot.
            var raw = new SerializedObject(importer);
            raw.FindProperty("m_Normalize").boolValue = false;
            raw.ApplyModifiedPropertiesWithoutUndo();
            importer.loadInBackground = music;
            importer.ambisonic = false;

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            // Unity does not get smaller than this with less quality; what counts is the length of the tracks (at most 90 s)
            settings.quality = music ? 0.4f : 0.5f;
            settings.preloadAudioData = !music;
            if (music)
                settings.loadType = AudioClipLoadType.Streaming;
            else if (ambience)
                settings.loadType = AudioClipLoadType.CompressedInMemory;
            else
                settings.loadType = bytes < 200 * 1024 ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            importer.defaultSampleSettings = settings;

            bool light = path.Contains("/Footsteps/") || path.Contains("/Foley/") || path.Contains("/UI/") || ambience;
            AudioImporterSampleSettings mobile = settings;
            // music: nothing above 16 kHz, no phone speaker plays that
            if (light || music)
            {
                mobile.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
                mobile.sampleRateOverride = 32000;
            }

            importer.SetOverrideSampleSettings("Android", mobile);
            importer.SetOverrideSampleSettings("iOS", mobile);
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (scheduled)
                return;
            if (!imported.Concat(deleted).Concat(moved).Concat(movedFrom).Any(p => IsOurs(p) && IsAudio(p)))
                return;
            scheduled = true;
            EditorApplication.delayCall += () =>
            {
                scheduled = false;
                Rebuild(false);
            };
        }

        [MenuItem("Dustline/Audio/Rebuild Sound Library")]
        public static void RebuildMenu() => Rebuild(true);

        [MenuItem("Dustline/Audio/Reimport Audio (import settings)")]
        public static void Reimport()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
            Rebuild(true);
        }

        public static SoundLibrary Rebuild(bool log)
        {
            var groups = new SortedDictionary<string, (SoundCategory category, List<AudioClip> clips)>();
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null)
                    continue;

                // the category is the first folder under Sfx/, Music/ or Ambience/
                string rel = path.Substring(AudioRoot.Length + 1);
                string[] parts = rel.Split('/');
                SoundCategory category;
                if (parts[0] == "Music")
                    category = SoundCategory.Music;
                else if (parts[0] == "Ambience")
                    category = SoundCategory.Ambience;
                else if (parts.Length < 3 || !SoundLibrary.TryCategory(parts[1], out category))
                    continue;

                string id = SoundLibrary.IdFromFileName(Path.GetFileNameWithoutExtension(path));
                if (!groups.TryGetValue(id, out var group))
                    groups[id] = group = (category, new List<AudioClip>());
                group.clips.Add(clip);
            }

            var entries = new List<SoundLibrary.Entry>();
            foreach (var kv in groups)
                entries.Add(new SoundLibrary.Entry { id = kv.Key, category = kv.Value.category, clips = kv.Value.clips.OrderBy(c => c.name).ToArray() });

            var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>(LibraryPath);
            if (library == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LibraryPath));
                library = ScriptableObject.CreateInstance<SoundLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            library.SetEntries(entries);
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssetIfDirty(library);
            if (log)
                Debug.Log($"Sound library: {entries.Count} sounds, {entries.Sum(e => e.clips.Length)} clips.");
            return library;
        }
    }
}
