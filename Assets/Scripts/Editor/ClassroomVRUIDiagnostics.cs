using System;
using System.Collections.Generic;
using System.IO;
using ClassroomPrototype;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Opt-in Editor diagnostics survive Play/Stop so headset feedback can be matched
// to actual tracking, trigger values and ray hits after the wearer removes it.
[InitializeOnLoad]
public static class ClassroomVRUIDiagnostics
{
    static string Key => "ClassroomPrototype.RecordVRUI." + Application.dataPath;
    const string Path = "Logs/VR-UI-input.txt";
    static readonly List<string> pending = new List<string>();
    static double nextSample, nextFlush, started;
    static string lastState;
    static VRClassroomUI ui;
    static ExperienceModeController mode;
    static QuestUIPointer[] pointers;

    static ClassroomVRUIDiagnostics()
    {
        // Read input in the player's render loop. EditorApplication.update uses
        // a separate Input System state buffer and can report false zeroes.
        Application.onBeforeRender += Sample;
        EditorApplication.update += FlushTimed;
        EditorApplication.playModeStateChanged += OnState;
        AssemblyReloadEvents.beforeAssemblyReload += Flush;
    }

    [MenuItem("Prototype/17 Record VR UI diagnostics")]
    public static void Enable()
    {
        EditorPrefs.SetBool(Key, true);
        started = EditorApplication.timeSinceStartup;
        Directory.CreateDirectory("Logs");
        File.AppendAllText(Path, "\n--- Recording enabled " + DateTime.Now.ToString("s") + " ---\n");
    }

    [MenuItem("Prototype/Stop VR UI diagnostics")]
    public static void Disable() { EditorPrefs.SetBool(Key, false); Flush(); }

    static void OnState(PlayModeStateChange state)
    {
        if (!EditorPrefs.GetBool(Key, false)) return;
        pending.Add("--- " + state + " " + DateTime.Now.ToString("s") + " ---");
        Flush();
        ui = null; mode = null; pointers = null; lastState = null;
        if (state == PlayModeStateChange.EnteredPlayMode) started = EditorApplication.timeSinceStartup;
    }

    [BeforeRenderOrder(10000)]
    static void Sample()
    {
        if (!EditorPrefs.GetBool(Key, false) || !EditorApplication.isPlaying || InputState.currentUpdateType == InputUpdateType.Editor) return;
        double now = EditorApplication.timeSinceStartup;
        if (now - started > 300) { Flush(); return; }
        if (now < nextSample) return;
        nextSample = now + .05;
        if (mode == null) mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        if (ui == null) ui = UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>();
        if (mode == null || ui == null || !ui.IsVRLayout) return;
        if (pointers == null) pointers = UnityEngine.Object.FindObjectsByType<QuestUIPointer>(FindObjectsSortMode.None);
        var head = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.Head);
        head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.userPresence, out bool present);
        string state = "inputPhase=" + InputState.currentUpdateType + " present=" + present + " focused=" + Application.isFocused + " menu=" + ui.IsMenuVisible +
            " head=" + mode.ViewCamera.transform.eulerAngles.ToString("F0");
        foreach (var pointer in pointers)
        {
            if (pointer == null) continue;
            var ray = pointer.GetComponent<XRRayInteractor>();
            bool hit = ray.TryGetCurrentUIRaycastResult(out var result);
            bool model = ray.TryGetUIModel(out var data);
            bool visualHit = ray.TryGetHitInfo(out var hitPosition, out _, out int hitIndex, out bool validTarget);
            var renderer = pointer.GetComponent<LineRenderer>();
            Vector3 end = renderer.positionCount > 0 ? renderer.GetPosition(renderer.positionCount - 1) : Vector3.zero;
            state += " | " + pointer.name + " tracked=" + (pointer.TrackingInput.enabled ? pointer.TrackingInput.ReadValue<float>() : -1) +
                " ray=" + ray.isActiveAndEnabled + " model=" + model + " points=" + (model ? data.raycastPoints.Count : 0) +
                " modelIndex=" + (model ? data.currentRaycastEndpointIndex : -1) +
                " trigger=" + ray.uiPressInput.inputActionValue.ReadValue<float>().ToString("F2") +
                " pressEnabled=" + ray.uiPressInput.inputActionPerformed.enabled +
                " pressed=" + ray.uiPressInput.ReadIsPerformed() + " modelSelect=" + (model && data.select) +
                " hit=" + (hit ? result.gameObject.name : "none") + " visualHit=" + visualHit + " valid=" + validTarget + " visualIndex=" + hitIndex +
                " line=" + renderer.enabled + " endError=" + (hit ? Vector3.Distance(end, result.worldPosition).ToString("F3") : "n/a") +
                " origin=" + ray.transform.position.ToString("F2") + " aim=" + ray.transform.eulerAngles.ToString("F0");
        }
        if (state != lastState)
        {
            pending.Add(DateTime.Now.ToString("HH:mm:ss.fff") + " frame=" + Time.frameCount + " " + state);
            lastState = state;
        }
    }

    static void FlushTimed()
    {
        double now = EditorApplication.timeSinceStartup;
        if (now > nextFlush) { Flush(); nextFlush = now + 1; }
    }

    static void Flush()
    {
        if (pending.Count == 0) return;
        Directory.CreateDirectory("Logs");
        File.AppendAllLines(Path, pending);
        pending.Clear();
    }
}
