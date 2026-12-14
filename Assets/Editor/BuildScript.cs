using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Command-line / menu builds. Used by scripts/build-windows.ps1 and scripts/build-webgl.ps1:
///   Unity.exe -batchmode -projectPath . -executeMethod BuildScript.BuildWindows -logFile Logs/build-windows.log
///   Unity.exe -batchmode -projectPath . -executeMethod BuildScript.BuildWebGL   -logFile Logs/build-webgl.log
/// Add "-development" to the command line for a Development build.
/// Scenes come from File > Build Settings (ProjectSettings/EditorBuildSettings.asset).
/// Output goes under Build/ (gitignored). In batch mode the editor exits with 0 on success, 1 on failure.
/// </summary>
public static class BuildScript
{
    private const string ProductFileName = "GreenCityMayor";
    private const string WindowsOutput = "Build/Windows/" + ProductFileName + ".exe";
    private const string WebGLOutput = "Build/WebGL";

    private static string[] EnabledScenes =>
        EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

    [MenuItem("Tools/Build/Windows 64-bit  (Build/Windows)")]
    public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, WindowsOutput);

    [MenuItem("Tools/Build/WebGL  (Build/WebGL)")]
    public static void BuildWebGL() => Build(BuildTarget.WebGL, WebGLOutput);

    private static void Build(BuildTarget target, string outputPath)
    {
        int exitCode = 1;
        try
        {
            string[] scenes = EnabledScenes;
            if (scenes.Length == 0)
            {
                throw new InvalidOperationException("No enabled scenes in Build Settings.");
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = target,
                targetGroup = BuildPipeline.GetBuildTargetGroup(target),
                options = BuildOptions.None,
            };
            if (Environment.GetCommandLineArgs().Contains("-development", StringComparer.OrdinalIgnoreCase))
            {
                options.options |= BuildOptions.Development;
            }

            string outputDir = target == BuildTarget.WebGL ? outputPath : Path.GetDirectoryName(outputPath);
            Directory.CreateDirectory(outputDir);

            Debug.Log($"[BuildScript] Building {target} -> {outputPath} ({scenes.Length} scenes: {string.Join(", ", scenes)})");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log($"[BuildScript] Result: {summary.result}. Size: {summary.totalSize / (1024 * 1024)} MB. " +
                      $"Time: {summary.totalTime:mm\\:ss}. Errors: {summary.totalErrors}. Warnings: {summary.totalWarnings}.");

            exitCode = summary.result == BuildResult.Succeeded ? 0 : 1;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[BuildScript] Build failed with exception: {ex}");
            exitCode = 1;
        }
        finally
        {
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
        }
    }
}
