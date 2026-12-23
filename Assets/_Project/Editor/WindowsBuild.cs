using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Dustline.EditorTools
{
    // The game for a Windows PC, as players get it: no cheat menu, all scenes from the build settings.
    // The build target the editor stood on is set again afterwards.
    public static class WindowsBuild
    {
        static string Output => $"Builds/Windows/EscapeDustline-{PlayerSettings.bundleVersion}/EscapeDustline.exe";

        [MenuItem("Dustline/Build Windows Release")]
        public static void BuildRelease()
        {
            BuildTarget before = EditorUserBuildSettings.activeBuildTarget;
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
            if (EditorUserBuildSettings.activeBuildTarget != before)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(before), before);
        }
    }
}
