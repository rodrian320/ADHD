using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using ClassroomPrototype;

// Copy into Assets/Scripts/Editor when invoking from Unity batch mode.
public static class OpenTabsReleaseBuild
{
    public static void PC() => Build(false);
    public static void PCVR() => Build(true);
    private static void Build(bool vr)
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/ClassroomPrototype.unity");
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var data = new SerializedObject(mode);
        int original = data.FindProperty("requestedMode").enumValueIndex;
        int workers = AssetDatabase.DesiredWorkerCount;
        string output = vr ? "Builds/Release-2026-12-02/PCVR/OpenTabs-VR.exe" : "Builds/Release-2026-12-02/PC-Verified/OpenTabs.exe";
        try
        {
            if (vr)
            {
                var xr = UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
                if (xr == null || xr.Manager == null || !System.Linq.Enumerable.Any(xr.Manager.activeLoaders, loader => loader is UnityEngine.XR.OpenXR.OpenXRLoader))
                    throw new BuildFailedException("Windows OpenXR loader is missing.");
                var settings = UnityEngine.XR.OpenXR.OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Standalone);
                if (settings == null || !settings.GetFeature<UnityEngine.XR.OpenXR.Features.Interactions.OculusTouchControllerProfile>().enabled)
                    throw new BuildFailedException("Windows Oculus Touch interaction profile is disabled.");
            }
            data.FindProperty("requestedMode").enumValueIndex = vr ? 1 : 0;
            data.ApplyModifiedProperties();
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.DesiredWorkerCount = 0;
            AssetDatabase.ForceToDesiredWorkerCount();
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { scene.path }, locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.StrictMode | BuildOptions.DetailedBuildReport
            });
            File.WriteAllText(Path.ChangeExtension(output,".build.json"), JsonUtility.ToJson(new Summary
            {
                result=report.summary.result.ToString(), errors=report.summary.totalErrors,
                warnings=report.summary.totalWarnings, bytes=report.summary.totalSize,
                seconds=report.summary.totalTime.TotalSeconds
            },true));
            if(report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0)
                throw new BuildFailedException("PC build failed; inspect OpenTabs.build.json and build log.");
        }
        finally
        {
            scene = EditorSceneManager.OpenScene("Assets/Scenes/ClassroomPrototype.unity");
            mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
            data = new SerializedObject(mode);
            data.FindProperty("requestedMode").enumValueIndex = original;
            data.ApplyModifiedProperties();
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.DesiredWorkerCount = workers;
        }
    }
    [Serializable] class Summary { public string result; public int errors, warnings; public ulong bytes; public double seconds; }
}
