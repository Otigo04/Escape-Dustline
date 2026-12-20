using Dustline.Audio;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Dustline > Audio Preview: every sound of the library with a play button per variation, to audition them.
    // "Game level" applies the category mix and the default effects volume, so what you hear is what the game plays.
    public sealed class AudioPreviewWindow : EditorWindow
    {
        SoundLibrary library;
        AudioSource source;
        Vector2 scroll;
        float volume = 1f;
        bool gameLevel = true;
        string filter = string.Empty;
        SoundCategory? category;

        [MenuItem("Dustline/Audio Preview")]
        public static void Open() => GetWindow<AudioPreviewWindow>("Audio Preview");

        void OnEnable() => library = Resources.Load<SoundLibrary>(SoundLibrary.ResourcePath);

        void OnDisable()
        {
            if (source != null)
                DestroyImmediate(source.gameObject);
        }

        void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Rebuild library", GUILayout.Width(110)))
                    library = SoundLibraryBuilder.Rebuild(true);
                if (GUILayout.Button("Stop", GUILayout.Width(50)) && source != null)
                    source.Stop();
                gameLevel = GUILayout.Toggle(gameLevel, "Game level", GUILayout.Width(90));
                GUILayout.Label("Volume", GUILayout.Width(48));
                volume = GUILayout.HorizontalSlider(volume, 0f, 1f, GUILayout.Width(120));
                GUILayout.Space(8);
                filter = EditorGUILayout.TextField(filter, EditorStyles.toolbarSearchField);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Toggle(category == null, "All", EditorStyles.miniButtonLeft))
                    category = null;
                foreach (SoundCategory c in System.Enum.GetValues(typeof(SoundCategory)))
                    if (GUILayout.Toggle(category == c, c.ToString(), EditorStyles.miniButtonMid))
                        category = c;
            }

            if (library == null)
            {
                EditorGUILayout.HelpBox("No Resources/Audio/SoundLibrary. Generate the sounds (python tools/audio/build_all.py) and press Rebuild.", MessageType.Info);
                return;
            }

            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (SoundLibrary.Entry e in library.Entries)
            {
                if (category != null && e.category != category)
                    continue;
                if (filter.Length > 0 && e.id.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(e.id, GUILayout.Width(170));
                    GUILayout.Label(e.category.ToString(), EditorStyles.miniLabel, GUILayout.Width(70));
                    if (GUILayout.Button("Random", EditorStyles.miniButton, GUILayout.Width(56)) && e.clips.Length > 0)
                        Play(e, e.clips[Random.Range(0, e.clips.Length)]);
                    for (int i = 0; i < e.clips.Length; i++)
                        if (GUILayout.Button((i + 1).ToString(), EditorStyles.miniButton, GUILayout.Width(24)))
                            Play(e, e.clips[i]);
                    if (e.clips.Length > 0)
                        GUILayout.Label($"{e.clips[0].length:0.00}s", EditorStyles.miniLabel);
                }
            }

            EditorGUILayout.EndScrollView();
        }

        void Play(SoundLibrary.Entry entry, AudioClip clip)
        {
            if (clip == null)
                return;

            // in play mode through the real service (pooling, ducking, settings)
            if (Application.isPlaying && AudioService.Instance != null)
            {
                AudioService.Instance.Play(entry, Vector3.zero, volume, 1f, 0f, true, false);
                return;
            }

            if (source == null)
            {
                var go = new GameObject("Audio Preview") { hideFlags = HideFlags.HideAndDontSave };
                source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
            }

            float gain = volume;
            if (gameLevel)
                gain *= CategoryMix.For(entry.category).Volume * AudioService.DefaultSfxVolume;
            source.Stop();
            source.clip = clip;
            source.volume = gain;
            source.Play();
        }
    }
}
