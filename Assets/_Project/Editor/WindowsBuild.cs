using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Dustline.EditorTools
{
    // The game for a Windows PC, as players get it: no cheat menu, all scenes from the build settings.
    // The editor goes to Windows before the build: Unity picks the shaders to keep by the quality levels of the target
    // the editor stands on, and a build started from Android showed no world at all. Afterwards it goes back.
    public static class WindowsBuild
    {
        static string Output => $"Builds/Windows/EscapeDustline-{PlayerSettings.bundleVersion}/EscapeDustline.exe";

        const string Before = "Dustline.WindowsBuild.Before";

        [MenuItem("Dustline/Build Windows Release")]
        public static void BuildRelease()
        {
            BuildTarget before = EditorUserBuildSettings.activeBuildTarget;
            if (before == BuildTarget.StandaloneWindows64)
            {
                Build();
                return;
            }

            // the switch reloads the scripts, GoOn takes over after that
            SessionState.SetString(Before, before.ToString());
            if (EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                return;
            SessionState.EraseString(Before);
            Debug.LogError("[WindowsBuild] could not switch to Windows");
        }

        [InitializeOnLoadMethod]
        static void GoOn()
        {
            if (SessionState.GetString(Before, "") != "")
                EditorApplication.delayCall += AfterSwitch;
        }

        static void AfterSwitch()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64 ||
                !System.Enum.TryParse(SessionState.GetString(Before, ""), out BuildTarget before))
                return;
            SessionState.EraseString(Before);
            try
            {
                Build();
            }
            finally
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(before), before);
            }
        }

        static void Build()
        {
            string output = Output;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            });
            BuildSummary summary = report.summary;
            Debug.Log($"[WindowsBuild] {summary.result}: {output}, {summary.totalSize / (1024f * 1024f):0.0} MB, " +
                      $"{summary.totalErrors} errors, {summary.totalTime.TotalMinutes:0.0} min");
        }
    }
}
