using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

public static class DiagnoseVRUI
{
    static T Field<T>(object obj, string name) => (T)obj.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(obj);
    public static object Read()
    {
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var camera = mode.ViewCamera;
        var button = Field<UnityEngine.UI.Button>(session, "primaryButton");
        var rect = button.GetComponent<RectTransform>();
        var board = GameObject.Find("PlaceholderArt/Room/Board").transform;
        var text = GameObject.Find("PlaceholderArt/Room/BoardText").transform;
        var hands = UnityEngine.Object.FindObjectsByType<QuestUIPointer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(p => {
            var ray = p.GetComponent<XRRayInteractor>();
            var press = ray.uiPressInput;
            bool hit = ray.TryGetCurrentUIRaycastResult(out var result);
            return new { p.name, active = ray.isActiveAndEnabled,
                tracking = p.TrackingInput.enabled ? p.TrackingInput.ReadValue<float>() : -1,
                rayPosition = ray.transform.position.ToString(), rayRotation = ray.transform.eulerAngles.ToString(),
                source = press.inputSourceMode.ToString(), actionEnabled = press.inputActionPerformed.enabled,
                controls = press.inputActionPerformed.controls.Select(c => c.path).ToArray(),
                pressValue = press.inputActionPerformed.ReadValue<float>(), performed = press.ReadIsPerformed(),
                hit = hit ? result.gameObject.name : "none", hitPosition = result.worldPosition.ToString()
            };
        }).ToArray();
        ScreenCapture.CaptureScreenshot("Builds/Verification/VRMigrationStep3/Diagnostic-Live.png");
        return new {
            mode = mode.ActiveMode.ToString(), ready = mode.IsReady,
            session.IsRunning, session.IsPaused, session.IsOpening,
            primary = new { button.interactable, position = rect.position.ToString(), rotation = rect.eulerAngles.ToString(), centerViewport = camera.WorldToViewportPoint(rect.TransformPoint(rect.rect.center)).ToString() },
            camera = new { position = camera.transform.position.ToString(), rotation = camera.transform.eulerAngles.ToString(), camera.stereoEnabled },
            board = new { position = board.position.ToString(), rotation = board.eulerAngles.ToString() },
            text = new { position = text.position.ToString(), rotation = text.eulerAngles.ToString(), parent = text.parent.name },
            hands
        };
    }
    public static async Task<object> Sample()
    {
        var hands = UnityEngine.Object.FindObjectsByType<QuestUIPointer>(FindObjectsSortMode.None);
        var rows = new System.Collections.Generic.List<string>();
        float deadline = Time.realtimeSinceStartup + 25;
        string last = "";
        while (Time.realtimeSinceStartup < deadline)
        {
            string state = string.Join(" | ", hands.Select(p => {
                var ray = p.GetComponent<XRRayInteractor>();
                bool hit = ray.TryGetCurrentUIRaycastResult(out var result);
                bool hasModel = ray.TryGetUIModel(out var model);
                var canvas = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>().GetComponent<Canvas>();
                var plane = new Plane(canvas.transform.forward, canvas.transform.position);
                bool intersects = plane.Raycast(new Ray(ray.transform.position, ray.transform.forward), out float distance);
                Vector3 localHit = intersects ? canvas.transform.InverseTransformPoint(ray.transform.position + ray.transform.forward * distance) : Vector3.zero;
                return p.name + ": tracked=" + p.TrackingInput.ReadValue<float>() + " ray=" + ray.enabled + " model=" + hasModel + " points=" + (hasModel ? model.raycastPoints.Count : -1) + " mask=" + (hasModel ? model.raycastLayerMask.value : 0) + " plane=" + intersects + " distance=" + distance.ToString("F1") + " localHit=" + localHit.ToString("F0") + " enabled=" + ray.uiPressInput.inputActionPerformed.enabled + " trigger=" + ray.uiPressInput.inputActionValue.ReadValue<float>().ToString("F2") + " performed=" + ray.uiPressInput.ReadIsPerformed() + " hit=" + (hit ? result.gameObject.name : "none");
            }));
            if (state != last) { rows.Add(state); last = state; }
            await Task.Delay(40);
        }
        File.WriteAllLines("Builds/Verification/VRMigrationStep3/InputDiagnostic.txt", rows);
        return rows.ToArray();
    }
}
