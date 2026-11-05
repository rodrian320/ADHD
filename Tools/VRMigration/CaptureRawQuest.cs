using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;

public static class CaptureRawQuest
{
    public static async Task<object> Run()
    {
        if (!Application.isPlaying) throw new Exception("Keep Play running.");
        var rows = new List<string>();
        string last = null;
        double next = 0;
        Action capture = () => {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < next) return;
            next = now + .04;
            var devices = InputSystem.devices.Where(d => d is XRController).ToArray();
            string state = string.Join(" | ", devices.Select(d => d.name + " " + string.Join(",", d.usages) + " " + string.Join(" ", d.allControls.Where(c => new[] { "trigger", "triggerPressed", "grip", "gripPressed", "primaryButton", "secondaryButton", "isTracked" }.Any(n => n.Equals(c.name, StringComparison.OrdinalIgnoreCase))).Select(c => c.name + "=" + c.ReadValueAsObject()))));
            foreach (var node in new[] { UnityEngine.XR.XRNode.LeftHand, UnityEngine.XR.XRNode.RightHand })
            {
                var d = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(node);
                d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.trigger, out float trigger);
                d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.grip, out float grip);
                d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool primary);
                state += " | native " + node + " valid=" + d.isValid + " trigger=" + trigger.ToString("F2") + " grip=" + grip.ToString("F2") + " primary=" + primary;
            }
            if (state != last) { rows.Add(DateTime.Now.ToString("HH:mm:ss.fff") + " " + state); last = state; }
        };
        InputSystem.onAfterUpdate += capture;
        try { await Task.Delay(45000); }
        finally
        {
            InputSystem.onAfterUpdate -= capture;
            File.WriteAllLines("Logs/VR-raw-controller.txt", rows);
        }
        return new { samples = rows.Count, first = rows.FirstOrDefault(), last = rows.LastOrDefault(), file = "Logs/VR-raw-controller.txt" };
    }
}
