using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ClassroomPrototype;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public static class InspectVRUIHardware
{
    public static async Task<object> Run()
    {
        var mode = Object.FindFirstObjectByType<ExperienceModeController>();
        float deadline = Time.realtimeSinceStartup + 18;
        while (!mode.IsReady && Time.realtimeSinceStartup < deadline) await Task.Delay(100);
        var ui = Object.FindFirstObjectByType<VRClassroomUI>();
        var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
        head.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked);
        head.TryGetFeatureValue(CommonUsages.userPresence, out bool present);
        var pointers = Object.FindObjectsByType<QuestUIPointer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var hands = pointers.Select(pointer => new {
            name = pointer.name,
            active = pointer.isActiveAndEnabled,
            controls = pointer.TrackingInput.controls.Select(c => c.path).ToArray(),
            tracked = pointer.TrackingInput.enabled ? pointer.TrackingInput.ReadValue<float>() : 0,
            poseControls = pointer.GetComponent<TrackedPoseDriver>().positionInput.action.controls.Select(c => c.path).ToArray(),
            triggerControls = pointer.GetComponent<XRRayInteractor>().uiPressInput.inputActionPerformed.controls.Select(c => c.path).ToArray()
        }).ToArray();
        var result = new {
            activeMode = mode.ActiveMode.ToString(), mode.FallbackReason, layout = ui.IsVRLayout,
            headTracked = tracked, present, stereo = mode.ViewCamera.stereoEnabled,
            menu = ui.IsMenuVisible, captionCanvas = ui.SubtitleCanvas != null ? ui.SubtitleCanvas.renderMode.ToString() : "none",
            inputModules = EventSystem.current.GetComponents<BaseInputModule>().Where(m => m.isActiveAndEnabled).Select(m => m.GetType().Name).ToArray(), hands
        };
        Directory.CreateDirectory("Builds/Verification/VRMigrationStep3");
        File.WriteAllText("Builds/Verification/VRMigrationStep3/Hardware.txt",
            $"Mode={result.activeMode}; Layout={result.layout}; HeadTracked={tracked}; Present={present}; Stereo={result.stereo}\n" +
            string.Join("\n", hands.Select(h => h.name + ": active=" + h.active + "; tracked=" + h.tracked + "; controls=" + string.Join(",", h.controls) + "; trigger=" + string.Join(",", h.triggerControls))));
        if (ui.IsVRLayout) ScreenCapture.CaptureScreenshot("Builds/Verification/VRMigrationStep3/Quest-Live-Menu.png");
        return result;
    }
}
