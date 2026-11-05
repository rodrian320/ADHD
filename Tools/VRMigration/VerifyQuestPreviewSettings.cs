using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.XR.OpenXR;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

public static class VerifyQuestPreviewSettings
{
    public static object Run()
    {
        var failures = new List<OpenXRFeature.ValidationRule>();
        OpenXRProjectValidation.GetCurrentValidationIssues(failures, BuildTargetGroup.Standalone);
        var settings = XRGeneralSettings.Instance;
        var modes = UnityEngine.Object.FindObjectsByType<ExperienceModeController>(FindObjectsSortMode.None);
        var heads = UnityEngine.Object.FindObjectsByType<QuestPreviewViewController>(FindObjectsSortMode.None);
        if (modes.Length != 1 || heads.Length != 1) throw new Exception("Expected one mode controller and one headset provider.");
        if (settings == null || settings.InitManagerOnStart || settings.Manager.automaticLoading || settings.Manager.automaticRunning)
            throw new Exception("XR should be manually initialized only in VR mode.");
        if (!settings.Manager.activeLoaders.Any(l => l is OpenXRLoader)) throw new Exception("OpenXR loader missing.");
        if (heads[0].ViewCamera.GetComponent<TrackedPoseDriver>() == null) throw new Exception("Tracked Pose Driver missing.");
        var result = new {
            platform = EditorUserBuildSettings.activeBuildTarget.ToString(),
            graphics = SystemInfo.graphicsDeviceType.ToString(),
            initOnStartup = settings.InitManagerOnStart,
            activeLoader = settings.Manager.activeLoader != null ? settings.Manager.activeLoader.name : "none",
            renderMode = OpenXRSettings.Instance.renderMode.ToString(),
            mode = modes[0].RequestedMode.ToString(),
            events = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>().EventCount,
            issues = failures.Select(f => new { f.message, f.error }).ToArray()
        };
        Directory.CreateDirectory("Builds/Verification/VRMigrationStep2");
        File.WriteAllLines("Builds/Verification/VRMigrationStep2/Settings.txt", new[] {
            "Platform: " + result.platform, "Graphics: " + result.graphics,
            "Manual XR initialization; OpenXR loader assigned; one headset rig; Tracked Pose Driver configured.",
            "OpenXR validation issues: " + failures.Count,
            string.Join("\n", failures.Select(f => (f.error ? "ERROR: " : "NOTICE: ") + f.message))
        });
        return result;
    }
}
