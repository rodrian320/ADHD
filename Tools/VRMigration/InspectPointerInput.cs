using System.Linq;
using System.Threading.Tasks;
using ClassroomPrototype;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.XR;

public static class InspectPointerInput
{
    public static async Task<object> Run()
    {
        int before = Time.frameCount;
        await Task.Delay(500);
        var inputDevices = InputSystem.devices.Select(d => new {
            d.name, d.enabled, d.canRunInBackground, usages = d.usages.Select(u => u.ToString()).ToArray(),
            state = d.allControls.Where(c => c.name == "isTracked" || c.name == "trackingState" || c.name == "trigger" || c.name == "triggerPressed").Select(c => c.name + "=" + c.ReadValueAsObject()).ToArray()
        }).ToArray();
        var legacy = new[] { XRNode.LeftHand, XRNode.RightHand }.Select(n => {
            var d = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(n);
            d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool tracked);
            d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.trigger, out float trigger);
            return new { node = n.ToString(), d.isValid, tracked, trigger };
        }).ToArray();
        return new { before, after = Time.frameCount, Time.timeScale, Application.isFocused, Application.runInBackground,
            focusedWindow = UnityEditor.EditorWindow.focusedWindow != null ? UnityEditor.EditorWindow.focusedWindow.GetType().Name : "none",
            background = InputSystem.settings.backgroundBehavior.ToString(), editorInput = InputSystem.settings.editorInputBehaviorInPlayMode.ToString(),
            inputDevices, legacy, pointers = UnityEngine.Object.FindObjectsByType<QuestUIPointer>(FindObjectsSortMode.None).Select(p => new { p.name, p.TrackingInput.enabled, controls = p.TrackingInput.controls.Select(c => new { c.path, c.device.added, c.device.enabled, c.device.canRunInBackground, type = c.device.GetType().FullName, raw = c.ReadValueAsObject() }).ToArray() }).ToArray() };
    }
}
