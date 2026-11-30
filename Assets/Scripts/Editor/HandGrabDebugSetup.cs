using System;
using System.Linq;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class HandGrabDebugSetup
{
    [MenuItem("Prototype/42 Enable hand grab debug")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Exit Play before installing diagnostics.");
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var writing = UnityEngine.Object.FindFirstObjectByType<DeskWritingInteraction>();
        var ui = UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>();
        var hands = UnityEngine.Object.FindObjectsByType<TrackedHandInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(h => h.IsLeftHand ? 0 : 1).ToArray();
        if (mode == null || writing == null || ui == null || hands.Length != 2)
            throw new InvalidOperationException("Open the classroom scene with both tracked hands installed.");
        var debug = mode.GetComponent<HandGrabDebug>();
        if (debug == null) debug = Undo.AddComponent<HandGrabDebug>(mode.gameObject);
        Undo.RecordObject(debug, "Configure hand diagnostics");
        var data = new SerializedObject(debug);
        data.FindProperty("mode").objectReferenceValue = mode;
        data.FindProperty("writing").objectReferenceValue = writing;
        data.FindProperty("ui").objectReferenceValue = ui;
        data.FindProperty("font").objectReferenceValue = TMPro.TMP_Settings.defaultFontAsset;
        data.FindProperty("backgroundShader").objectReferenceValue = Shader.Find("ClassroomPrototype/HandDebugOverlay");
        data.FindProperty("textOverlayShader").objectReferenceValue = Shader.Find("TextMeshPro/Distance Field Overlay");
        var array = data.FindProperty("hands"); array.arraySize = hands.Length;
        for (int i = 0; i < hands.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = hands[i];
        data.ApplyModifiedProperties(); debug.enabled = true;
        EditorSceneManager.MarkSceneDirty(mode.gameObject.scene);
        EditorSceneManager.SaveScene(mode.gameObject.scene);
    }
}
