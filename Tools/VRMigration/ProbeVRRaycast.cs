using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

public static class ProbeVRRaycast
{
    public static async Task<object> Run()
    {
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var ui = UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>();
        if (!Application.isPlaying || !ui.IsVRLayout) throw new Exception("VR layout must be active.");
        var pointer = UnityEngine.Object.FindObjectsByType<QuestUIPointer>(FindObjectsSortMode.None).First();
        var driver = pointer.GetComponent<TrackedPoseDriver>();
        var ray = pointer.GetComponent<XRRayInteractor>();
        bool pointerEnabled = pointer.enabled, driverEnabled = driver.enabled, rayEnabled = ray.enabled;
        Vector3 oldPosition = pointer.transform.localPosition;
        Quaternion oldRotation = pointer.transform.localRotation;
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var canvas = session.GetComponent<Canvas>();
        var button = (UnityEngine.UI.Button)typeof(PrototypeSession).GetField("primaryButton", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(session);
        try
        {
            pointer.enabled = driver.enabled = false;
            ray.enabled = true;
            pointer.transform.position = mode.ViewCamera.transform.position;
            var rect = button.GetComponent<RectTransform>();
            pointer.transform.rotation = Quaternion.LookRotation(rect.TransformPoint(rect.rect.center) - pointer.transform.position);
            Canvas.ForceUpdateCanvases();
            int frame = Time.frameCount;
            await Task.Delay(400);
            bool hit = ray.TryGetCurrentUIRaycastResult(out var result);
            bool modelFound = ray.TryGetUIModel(out var model);
            var image = button.targetGraphic;
            return new {
                frame, after = Time.frameCount, cameraStereo = mode.ViewCamera.stereoEnabled,
                hit = hit ? result.gameObject.name : "none", modelFound,
                points = modelFound ? model.raycastPoints.Select(p => p.ToString()).ToArray() : null,
                mask = modelFound ? model.raycastLayerMask.value : 0,
                input = EventSystem.current.currentInputModule != null ? EventSystem.current.currentInputModule.GetType().Name : "none",
                button = new { button.interactable, image.depth, image.raycastTarget, image.canvasRenderer.cull, image.gameObject.layer, position = rect.position.ToString(), scale = rect.lossyScale.ToString(), rotation = rect.eulerAngles.ToString() },
                groups = button.GetComponentsInParent<CanvasGroup>().Select(g => new { g.name, g.interactable, g.blocksRaycasts, g.ignoreParentGroups, g.alpha }).ToArray(),
                raycasters = canvas.GetComponents<BaseRaycaster>().Select(r => new { r.name, type = r.GetType().Name, r.isActiveAndEnabled }).ToArray()
            };
        }
        finally
        {
            pointer.transform.localPosition = oldPosition;
            pointer.transform.localRotation = oldRotation;
            driver.enabled = driverEnabled;
            pointer.enabled = pointerEnabled;
            ray.enabled = rayEnabled;
        }
    }
}
