using System;
using System.IO;
using Dustline.CameraRig;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;

namespace Dustline.EditorTools.Shorts
{
    // Records the Game view as a vertical 1080x1920, 60 fps MP4 (with game audio) for YouTube Shorts and TikTok.
    // Files land in <project>/Recordings/Shorts (git-ignored). Use the menu, or call Record/NightShowcase from scripts.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ShortsRecorder
    {
        public const int Width = 1080;
        public const int Height = 1920;
        public const float Fps = 60f;

        static RecorderController controller;
        static float stopAt;
        // Game view size seen once the recorder has set it up; a change mid-take breaks the UI layout in the clip
        static Vector2Int recordSize;
        static bool sizeWarned;
        static string currentFile;

        public static string OutputFolder =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Recordings", "Shorts"));

        public static bool IsRecording => controller != null && controller.IsRecording();
        public static string LastFile { get; private set; }

        [MenuItem("Dustline/Shorts/Record 15s (Gameplay, 9:16)")]
        static void Record15() => Record("gameplay", 15f);

        [MenuItem("Dustline/Shorts/Record until stopped (9:16)")]
        static void RecordManual() => Record("gameplay", 0f);

        [MenuItem("Dustline/Shorts/Stop Recording")]
        public static void Stop()
        {
            if (controller == null)
                return;
            if (controller.IsRecording())
                controller.StopRecording();
            controller = null;
            EditorApplication.update -= Tick;
            if (ShowcaseCamera.Active != null)
                ShowcaseCamera.Active.End();
            LastFile = currentFile;
            Debug.Log($"[Shorts] Saved {currentFile}");
        }

        [MenuItem("Dustline/Shorts/Dusk Lamp Showcase (12s)")]
        static void NightShowcaseMenu() => NightShowcase(20.5f, 12f);

        // Jumps to dusk or night, hides the HUD, starts over the street lamp nearest the player, glides slowly
        // sideways with a slow zoom-in and records it.
        public static void NightShowcase(float hour, float seconds)
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Shorts] Enter Play Mode in a raid first.");
                return;
            }

            if (Dustline.Raid.DayNightCycle.Instance != null)
                Dustline.Raid.DayNightCycle.Instance.SetHour(hour);

            Camera main = Camera.main;
            float size = main != null ? main.orthographicSize : 8f;
            ShowcaseCamera.Begin(new Vector2(0.6f, 0.2f), size * 1.1f, size * 0.85f, seconds, true, NearestLamp());
            Record("dusk_lamps", seconds);
        }

        // Ground point under the point light closest to the player (street lamps, barrel fires).
        static Vector3? NearestLamp()
        {
            var player = UnityEngine.Object.FindAnyObjectByType<Dustline.Player.PlayerController>();
            Vector3 from = player != null ? player.transform.position : Vector3.zero;
            Light best = null;
            float bestDistance = float.MaxValue;
            foreach (Light l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (l.type != LightType.Point)
                    continue;
                float d = (l.transform.position - from).sqrMagnitude;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = l;
                }
            }
            if (best == null)
                return null;
            Vector3 p = best.transform.position;
            return new Vector3(p.x, 0f, p.z);
        }

        // seconds <= 0 records until Stop is called.
        public static string Record(string name, float seconds)
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Shorts] Enter Play Mode first, the recorder captures the running game.");
                return null;
            }

            if (IsRecording)
                Stop();

            Directory.CreateDirectory(OutputFolder);
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string baseName = $"{name}_{stamp}";
            currentFile = Path.Combine(OutputFolder, baseName + ".mp4");

            var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.name = "Shorts Movie";
            movie.Enabled = true;
            movie.EncoderSettings = new CoreEncoderSettings
            {
                Codec = CoreEncoderSettings.OutputCodec.MP4,
                EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High,
            };
            movie.CaptureAudio = true;
            movie.ImageInputSettings = new GameViewInputSettings
            {
                OutputWidth = Width,
                OutputHeight = Height,
            };
            // the recorder appends the extension itself
            movie.OutputFile = Path.Combine(OutputFolder, baseName);

            settings.AddRecorderSettings(movie);
            settings.SetRecordModeToManual();
            settings.FrameRate = Fps;
            settings.CapFrameRate = true;

            controller = new RecorderController(settings);
            controller.PrepareRecording();
            if (!controller.StartRecording())
            {
                Debug.LogError("[Shorts] Recorder did not start.");
                controller = null;
                return null;
            }

            stopAt = seconds > 0f ? Time.time + seconds : float.PositiveInfinity;
            recordSize = Vector2Int.zero;
            sizeWarned = false;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Debug.Log($"[Shorts] Recording {(seconds > 0 ? seconds + "s" : "until stopped")} -> {currentFile}");
            return currentFile;
        }

        static void Tick()
        {
            if (controller == null)
            {
                EditorApplication.update -= Tick;
                return;
            }

            var size = new Vector2Int(Screen.width, Screen.height);
            if (recordSize == Vector2Int.zero && size.x > 0)
                recordSize = size;
            else if (!sizeWarned && size != recordSize)
            {
                sizeWarned = true;
                Debug.LogWarning($"[Shorts] Game view changed from {recordSize.x}x{recordSize.y} to {size.x}x{size.y} while recording. " +
                                 "The clip will have a broken layout from here on: stop, leave the Game view resolution alone and record again.");
            }

            if (!EditorApplication.isPlaying || Time.time >= stopAt)
                Stop();
        }
    }
}
