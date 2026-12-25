using System;
using System.Collections;
using System.IO;
using Dustline.Core;
using Dustline.Hub;
using Dustline.Profile;
using Dustline.Raid;
using Dustline.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.UI
{
    // Bug reports of the testers: remembers the last warnings and errors from the start of the game, takes the picture and
    // gathers the facts. Everything stays on the device, nothing is ever sent. The window is BugReportWindow.
    // After a crash (CrashWatch) the next start turns the last facts into a report by itself.
    public class BugReporter : MonoBehaviour
    {
        const float FpsWindow = 1f;
        // how old the facts of a crash can be
        const float WatchEvery = 10f;

        static BugReporter instance;

        readonly LogTail log = new LogTail();
        float fps, windowStart;
        int frames;
        CrashWatch watch;
        float nextWatch;

        // The folder of the report about the crash of the last session, null if it ended normally.
        public static string LastCrash { get; private set; }

        static bool crashNotice;

        // True once after a start that found a crash.
        public static bool TakeCrashNotice()
        {
            bool notice = crashNotice;
            crashNotice = false;
            return notice;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            var go = new GameObject("Bug Reporter") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<BugReporter>();
            instance.StartWatch();
        }

        void OnEnable()
        {
            Application.logMessageReceivedThreaded += OnLog;
            windowStart = Time.unscaledTime;
        }

        // Not in the editor: there every stopped script or closed window would count as a crash.
        void StartWatch()
        {
            LastCrash = null;
            crashNotice = false;
            if (Application.isEditor)
                return;

            watch = new CrashWatch(Application.persistentDataPath);
            string facts = watch.TakeLast();
            if (facts == null)
                return;

            try
            {
                LastCrash = BugReportStore.Write(Root, DateTime.Now, "The game went down while it was running. The last facts before that:\n\n" + facts, null);
                crashNotice = true;
                BugReportStore.Prune(Root);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Crash report not saved: " + e.Message);
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused)
                watch?.Left();
            // back in the game: the next Update writes again
            nextWatch = 0f;
        }

        void OnApplicationQuit()
        {
            watch?.Left();
            watch = null;
        }

        void OnDisable() => Application.logMessageReceivedThreaded -= OnLog;

        void OnLog(string message, string stack, LogType type) => log.Add(type, message, stack, DateTime.Now);

        void Update()
        {
            frames++;
            float passed = Time.unscaledTime - windowStart;
            if (passed < FpsWindow)
                return;

            fps = frames / passed;
            frames = 0;
            windowStart = Time.unscaledTime;
            if (watch == null || Time.unscaledTime < nextWatch)
                return;

            nextWatch = Time.unscaledTime + WatchEvery;
            watch.Running(BugReportText.Build(Gather()));
        }

        public static string Root => Path.Combine(Application.persistentDataPath, BugReportStore.FolderName);

        // Takes the picture first, then opens the window in its own layer. With "veil" the window below is left out of the
        // picture (the button lies in it); F8 shows the screen as it is. Run it as a coroutine of the screen.
        public static IEnumerator Open(ModalHost host, ModalHost veil = null)
        {
            if (veil != null)
            {
                veil.Veiled = true;
                yield return null;
            }

            BugReportInfo info = Gather();
            yield return new WaitForEndOfFrame();
            Texture2D shot = null;
            try
            {
                shot = Opaque(ScreenCapture.CaptureScreenshotAsTexture());
            }
            catch (Exception e)
            {
                // the text alone is still worth a report
                Debug.LogWarning("Bug report without a picture: " + e.Message);
            }

            if (veil != null)
                veil.Veiled = false;
            if (host.IsOpen)
            {
                if (shot != null)
                    Destroy(shot);
                yield break;
            }

            host.Open(new BugReportWindow(info, shot));
        }

        // The picture may carry the see-through values of the render target, which would leave holes in the PNG.
        static Texture2D Opaque(Texture2D source)
        {
            var solid = new Texture2D(source.width, source.height, TextureFormat.RGB24, false) { name = "Bug Report Picture" };
            solid.SetPixels32(source.GetPixels32());
            solid.Apply(false);
            Destroy(source);
            return solid;
        }

        static BugReportInfo Gather()
        {
            string scene = SceneManager.GetActiveScene().name;
            var info = new BugReportInfo
            {
                Time = DateTime.Now,
                Version = Application.version + (Debug.isDebugBuild ? " (development)" : ""),
                Scene = scene,
                Map = scene == SceneNames.Base ? "Camp" : scene == SceneNames.RaidTutorial ? "Tutorial" : RaidMaps.ForScene(scene)?.Name,
                Width = Screen.width,
                Height = Screen.height,
                Os = SystemInfo.operatingSystem,
                // the model only: deviceName is often the name of the owner
                Device = $"{SystemInfo.deviceModel}, {SystemInfo.processorType}, {SystemInfo.graphicsDeviceName}, {SystemInfo.systemMemorySize} MB",
                Graphics = GraphicsLevels.Names[(int)GraphicsApplier.Level]
            };

            RaidManager raid = RaidManager.Instance;
            if (raid != null)
            {
                if (raid.Player != null)
                    info.Position = raid.Player.transform.position;
                info.RaidSeconds = RaidEscalation.Elapsed;
                info.Night = RaidTimeChoice.Current == RaidTime.Night;
                if (DayNightCycle.Instance != null)
                    info.Hour = DayNightCycle.Instance.Hour;
            }
            else if (HubController.Current != null && HubController.Current.Player != null)
                info.Position = HubController.Current.Player.transform.position;

            GameState state = GameSession.Current;
            if (state != null)
            {
                if (state.Settings.graphics < 0)
                    info.Graphics += " (Auto)";
                foreach (Quests.SavedQuest quest in state.QuestsSave.quests)
                    if (quest.state == Quests.QuestState.Active)
                        info.Quests.Add(quest.id);
            }

            if (instance != null)
            {
                info.Fps = instance.fps;
                info.Log = instance.log.Lines(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
            }

            return info;
        }
    }
}
