using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ModernVRCity.EditorTools
{
    /// <summary>Builds the Meta Quest 3 APK (menu: Modern VR City > Build Quest APK).</summary>
    public static class QuestBuild
    {
        const string ApkPath = "Builds/ModernVRCity.apk";

        [MenuItem("Modern VR City/Build Quest APK", priority = 40)]
        public static void BuildMenu()
        {
            var report = Build();
            if (report.summary.result == BuildResult.Succeeded)
                EditorUtility.RevealInFinder(ApkPath);
        }

        /// <summary>Batch mode: -executeMethod ModernVRCity.EditorTools.QuestBuild.BuildFromCommandLine</summary>
        public static void BuildFromCommandLine()
        {
            var report = Build();
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        static BuildReport Build()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { CityBuilder.ScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log($"[ModernVRCity] Quest build {s.result}: {s.outputPath} ({s.totalSize / (1024f * 1024f):0.0} MB, {s.totalErrors} errors, {s.totalTime})");
            return report;
        }
    }
}
