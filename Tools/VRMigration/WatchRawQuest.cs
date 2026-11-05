using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;

public static class WatchRawQuest
{
    public static object Start()
    {
        if (!Application.isPlaying) throw new Exception("Keep Play running.");
        const string path = "Logs/VR-raw-controller-live.txt";
        File.AppendAllText(path, "\nSTART " + DateTime.Now.ToString("s") + "\n");
        string last = null;
        double next = 0, deadline = Time.realtimeSinceStartupAsDouble + 300;
        Action capture = null;
        Action<PlayModeStateChange> stateChanged = null;
        Action stop = () => {
            InputSystem.onAfterUpdate -= capture;
            EditorApplication.playModeStateChanged -= stateChanged;
        };
        capture = () => {
            if (!Application.isPlaying || Time.realtimeSinceStartupAsDouble > deadline) { stop(); return; }
            if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < next) return;
            next = now + .04;
            string row = string.Join(" | ", InputSystem.devices.Where(d => d is XRController).Select(d =>
                d.name + " " + string.Join(",", d.usages) + " " + string.Join(" ", d.allControls.Where(c =>
                    new[] { "trigger", "triggerPressed", "grip", "gripPressed", "primaryButton", "secondaryButton", "isTracked" }
                    .Any(n => n.Equals(c.name, StringComparison.OrdinalIgnoreCase))).Select(c => c.name + "=" + c.ReadValueAsObject()))));
            foreach (var node in new[] { UnityEngine.XR.XRNode.LeftHand, UnityEngine.XR.XRNode.RightHand })
            {
                var d = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(node);
                d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.trigger, out float trigger);
                d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.grip, out float grip);
                d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool primary);
                row += " | native " + node + " valid=" + d.isValid + " trigger=" + trigger.ToString("F2") + " grip=" + grip.ToString("F2") + " primary=" + primary;
            }
            if (row != last) { File.AppendAllText(path, DateTime.Now.ToString("HH:mm:ss.fff") + " " + row + "\n"); last = row; }
        };
        stateChanged = state => { if (state == PlayModeStateChange.ExitingPlayMode) stop(); };
        InputSystem.onAfterUpdate += capture;
        EditorApplication.playModeStateChanged += stateChanged;
        return new { recording = true, seconds = 300, path };
    }
}
