using System;
using System.Collections.Generic;
using System.Linq;
using ClassroomPrototype;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

public static class InspectLiveRays
{
    public static object Run()
    {
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var canvas = session.GetComponent<Canvas>();
        var card = canvas.transform.Find("SafeArea/SessionPanel/Card").GetComponent<RectTransform>();
        var caster = canvas.GetComponent<TrackedDeviceGraphicRaycaster>();
        return new {
            playing = Application.isPlaying, mode.IsReady, mode.ActiveMode,
            module = EventSystem.current.currentInputModule != null ? EventSystem.current.currentInputModule.GetType().Name : "none",
            canvas.renderMode, camera = canvas.worldCamera != null ? canvas.worldCamera.name : "none",
            caster.enabled, caster.ignoreReversedGraphics,
            cardPosition = card.position.ToString("F3"), cardRotation = card.eulerAngles.ToString("F1"),
            graphics = canvas.GetComponentsInChildren<UnityEngine.UI.Graphic>().Where(g => g.raycastTarget).Select(g => new { g.name, g.depth, g.canvasRenderer.cull, g.gameObject.layer }).ToArray(),
            hands = UnityEngine.Object.FindObjectsByType<QuestUIPointer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(p => {
                var ray = p.GetComponent<XRRayInteractor>();
                var line = p.GetComponent<LineRenderer>();
                bool modelFound = ray.TryGetUIModel(out var model);
                var plane = new Plane(card.forward, card.position);
                bool planeHit = plane.Raycast(new Ray(ray.transform.position, ray.transform.forward), out float distance);
                Vector3 local = planeHit ? card.InverseTransformPoint(ray.transform.position + ray.transform.forward * distance) : Vector3.zero;
                var eventData = new TrackedDeviceEventData(EventSystem.current) {
                    pointerId = -999, layerMask = ray.raycastMask,
                    rayPoints = new List<Vector3> { ray.transform.position, ray.transform.position + ray.transform.forward * ray.maxRaycastDistance }
                };
                var directResults = new List<RaycastResult>();
                caster.Raycast(eventData, directResults);
                return new { p.name, tracked = p.TrackingInput.enabled ? p.TrackingInput.ReadValue<float>() : -1,
                    ray.enabled, ray.enableUIInteraction, ray.maxRaycastDistance,
                    modelFound, modelPoints = modelFound ? model.raycastPoints.Select(v => v.ToString("F3")).ToArray() : null,
                    modelHit = modelFound && model.currentRaycast.isValid ? model.currentRaycast.gameObject.name : "none",
                    visible = line.enabled, line.useWorldSpace, linePoints = Enumerable.Range(0, line.positionCount).Select(i => line.GetPosition(i).ToString("F3")).ToArray(),
                    planeHit, distance, inside = planeHit && card.rect.Contains(local), local = local.ToString("F1"), facing = Vector3.Dot(ray.transform.forward, card.forward),
                    directHits = directResults.Select(r => r.gameObject.name).ToArray(),
                    controls = p.TrackingInput.controls.Select(c => new { c.path, c.device.added, c.device.enabled, c.device.canRunInBackground, raw = c.ReadValueAsObject() }).ToArray(),
                    trigger = ray.uiPressInput.inputActionValue.ReadValue<float>(), pressed = ray.uiPressInput.ReadIsPerformed()
                };
            }).ToArray()
        };
    }
}
