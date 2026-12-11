using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Builds the Windows (PC VR / OpenXR) player from the menu or from batch mode.</summary>
public static class BrainLabBuild
{
    const string OutputFolder = "Builds/Windows";
    const string ExeName = "BrainAnatomyVR.exe";

    [MenuItem("Brain Anatomy/Build Windows Player")]
    public static void BuildWindows()
    {
        var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        Directory.CreateDirectory(OutputFolder);

        // Mono needs no extra Unity module or C++ toolchain, so the teacher can build with a plain editor install.
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(OutputFolder, ExeName),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        // XR Management edits the preloaded assets during a build; keep the project settings as they were.
        var preloaded = PlayerSettings.GetPreloadedAssets();
        var report = BuildPipeline.BuildPlayer(options);
        PlayerSettings.SetPreloadedAssets(preloaded);
        AssetDatabase.SaveAssets();
        var summary = report.summary;
        Debug.Log($"Build {(summary.result == BuildResult.Succeeded ? "succeeded" : "failed")}: {summary.result}, " +
                  $"{summary.totalErrors} errors, {summary.totalSize / (1024 * 1024)} MB, {summary.totalTime}");

        if (Application.isBatchMode)
            EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
