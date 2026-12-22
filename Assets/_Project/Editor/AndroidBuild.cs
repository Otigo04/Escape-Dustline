using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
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
        public static void BuildDev() => Build(DefaultOutput, BuildOptions.Development);

        // What players get: no cheat menu and smaller. Still signed with the debug key, so it installs over the dev APK.
        [MenuItem("Dustline/Build Android Release APK")]
        public static void BuildRelease() => Build("Builds/Android/Dustline-release.apk", BuildOptions.None);

        static void Build(string defaultOutput, BuildOptions buildOptions)
        {
            string output = OutputFromArgs() ?? defaultOutput;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));

            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.Android.useCustomKeystore = false;
            // smaller: no vertex data that no material reads, native code built for size
            PlayerSettings.stripUnusedMeshComponents = true;
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSize);

            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = buildOptions,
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
