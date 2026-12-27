using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DeadSignal.EditorTools
{
    /// <summary>
    /// One-click standalone macOS (ARM64) build pipeline tool for Dead Signal.
    /// Outputs to Builds/macOS/DeadSignal.app (gitignored).
    /// </summary>
    public static class BuildPipelineTool
    {
        public const string MainScenePath = "Assets/_Project/Scenes/DeadSignal_Main.unity";
        public const string MacOutputPath = "Builds/macOS/DeadSignal.app";

        [MenuItem("DeadSignal/Build macOS App (ARM64)")]
        public static void BuildMacOSArm64()
        {
            string validation = ValidateBuildSetup();
            if (!validation.StartsWith("OK"))
            {
                Debug.LogError($"[BuildPipelineTool] Validation failed: {validation}");
                return;
            }

            string outDir = Path.GetDirectoryName(MacOutputPath);
            if (!string.IsNullOrEmpty(outDir) && !Directory.Exists(outDir))
            {
                Directory.CreateDirectory(outDir);
            }

            PlayerSettings.SetArchitecture(UnityEditor.Build.NamedBuildTarget.Standalone, 1); // 1 = ARM64 on macOS
            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = MacOutputPath,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None
            };

            BuildReport report = UnityEditor.BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[BuildPipelineTool] Build SUCCEEDED: {MacOutputPath} ({summary.totalSize / (1024f * 1024f):F1} MB, {summary.totalTime.TotalSeconds:F1} s)");
            }
            else
            {
                Debug.LogError($"[BuildPipelineTool] Build {summary.result}: {summary.totalErrors} errors, {summary.totalWarnings} warnings.");
            }
        }

        [MenuItem("DeadSignal/Validate Build Setup (Dry Run)")]
        public static string ValidateBuildSetup()
        {
            if (EditorBuildSettings.scenes == null || EditorBuildSettings.scenes.Length == 0)
            {
                return "FAIL: EditorBuildSettings.scenes is empty.";
            }
            if (!EditorBuildSettings.scenes[0].enabled || EditorBuildSettings.scenes[0].path != MainScenePath)
            {
                return $"FAIL: Scene[0] expected {MainScenePath}, got {EditorBuildSettings.scenes[0].path} (enabled={EditorBuildSettings.scenes[0].enabled}).";
            }
            if (!File.Exists(MainScenePath))
            {
                return $"FAIL: Missing scene file at {MainScenePath}.";
            }
            bool macSupported = UnityEditor.BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX);
            if (!macSupported)
            {
                return "FAIL: StandaloneOSX build support module is not installed.";
            }

            string summary = $"OK: scene={MainScenePath} target=StandaloneOSX output={MacOutputPath} company={PlayerSettings.companyName} product={PlayerSettings.productName}";
            Debug.Log($"[BuildPipelineTool] {summary}");
            return summary;
        }
    }
}
