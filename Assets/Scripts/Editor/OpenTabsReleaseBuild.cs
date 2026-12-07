using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using ClassroomPrototype;

// Shared menu and batch-mode build entry points for the three-scene experience.
public static class OpenTabsReleaseBuild
{
    [MenuItem("Tools/Open Tabs/Build/Windows Desktop")]
    public static void PC() => Build(false);
    [MenuItem("Tools/Open Tabs/Build/Windows PC VR")]
    public static void PCVR() => Build(true);
    private static void Build(bool vr)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new BuildFailedException("Stop Play mode before building.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var scene = EditorSceneManager.OpenScene(ExperienceSceneWorkspace.Entry);
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>(FindObjectsInactive.Include);
        if (mode == null)
            throw new BuildFailedException("SharedSystems is missing its ExperienceModeController.");
        var data = new SerializedObject(mode);
        int original = data.FindProperty("requestedMode").enumValueIndex;
        int workers = AssetDatabase.DesiredWorkerCount;
        string output = vr ? "Builds/PCVR/OpenTabs-VR.exe" : "Builds/Desktop/OpenTabs.exe";
        try
        {
            if (vr)
            {
                var xr = UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
                if (xr == null || xr.Manager == null || !System.Linq.Enumerable.Any(xr.Manager.activeLoaders, loader => loader is UnityEngine.XR.OpenXR.OpenXRLoader))
                    throw new BuildFailedException("Windows OpenXR loader is missing.");
                var settings = UnityEngine.XR.OpenXR.OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Standalone);
                var controllerProfile = settings == null ? null : settings.GetFeature<UnityEngine.XR.OpenXR.Features.Interactions.OculusTouchControllerProfile>();
                if (controllerProfile == null || !controllerProfile.enabled)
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
                scenes = ExperienceSceneWorkspace.Paths,
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.StrictMode | BuildOptions.DetailedBuildReport
            });
            File.WriteAllText(Path.ChangeExtension(output, ".build.json"), JsonUtility.ToJson(new Summary
            {
                result = report.summary.result.ToString(),
                errors = report.summary.totalErrors,
                warnings = report.summary.totalWarnings,
                bytes = report.summary.totalSize,
                seconds = report.summary.totalTime.TotalSeconds
            }, true));
            if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0)
                throw new BuildFailedException("Windows build failed; inspect " + Path.ChangeExtension(output, ".build.json") + " and the build log.");
        }
        finally
        {
            scene = EditorSceneManager.OpenScene(ExperienceSceneWorkspace.Entry);
            mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>(FindObjectsInactive.Include);
            data = new SerializedObject(mode);
            data.FindProperty("requestedMode").enumValueIndex = original;
            data.ApplyModifiedProperties();
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.DesiredWorkerCount = workers;
        }
    }
    [Serializable]
    class Summary
    {
        public string result; public int errors, warnings; public ulong bytes; public double seconds;
    }
}
