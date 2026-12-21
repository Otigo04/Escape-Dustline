using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Dustline.EditorTools
{
    // A development APK to sideload on a phone: cheat menu on, debug keystore, all scenes from the build settings.
    // Batch mode: unity build --target Android --execute-method Dustline.EditorTools.AndroidBuild.BuildDev
    public static class AndroidBuild
    {
        const string DefaultOutput = "Builds/Android/Dustline-dev.apk";

        [MenuItem("Dustline/Build Android Dev APK")]
        public static void BuildDev()
        {
            string output = OutputFromArgs() ?? DefaultOutput;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));

            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.Android.useCustomKeystore = false;

            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.Development,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log($"[AndroidBuild] {summary.result}: {output}, {summary.totalSize / (1024f * 1024f):0.0} MB, " +
                      $"{summary.totalErrors} errors, {summary.totalTime.TotalMinutes:0.0} min");
            if (Application.isBatchMode)
                EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        static string OutputFromArgs()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-buildOutput");
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
