using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

public static class InspectQuestLink
{
    public static object Prepare()
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play first.");
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var data = new SerializedObject(mode);
        data.FindProperty("requestedMode").enumValueIndex = (int)ExperienceModeController.ExperienceMode.VR;
        data.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(mode.gameObject.scene);
        Selection.activeGameObject = mode.gameObject;
        return new { requested = mode.RequestedMode.ToString() };
    }

    public static async Task<object> Read()
    {
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        float deadline = Time.realtimeSinceStartup + 20;
        while (!mode.IsReady && Time.realtimeSinceStartup < deadline) await Task.Delay(100);
        var displays = new List<XRDisplaySubsystem>();
        SubsystemManager.GetSubsystems(displays);
        var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
        head.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked);
        head.TryGetFeatureValue(CommonUsages.userPresence, out bool present);
        var result = new {
            ready = mode.IsReady,
            requested = mode.RequestedMode.ToString(),
            active = mode.ActiveMode.ToString(),
            reason = mode.FallbackReason,
            runtime = OpenXRRuntime.name,
            loader = XRGeneralSettings.Instance.Manager.activeLoader?.name,
            head = head.name,
            validHead = head.isValid,
            tracked,
            present,
            runningDisplays = displays.Count(d => d.running),
            stereoCamera = mode.ViewCamera.stereoEnabled,
            eyePosition = mode.ViewCamera.transform.position.ToString(),
            enabledCameras = Camera.allCameras.Count(c => c.enabled),
            enabledListeners = UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(l => l.isActiveAndEnabled)
        };
        Directory.CreateDirectory("Builds/Verification/VRMigrationStep2");
        File.WriteAllText("Builds/Verification/VRMigrationStep2/HeadsetConnection.txt", result.ToString());
        return result;
    }
}
