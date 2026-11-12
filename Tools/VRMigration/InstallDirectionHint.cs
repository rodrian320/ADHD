using System;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class InstallDirectionHint
{
    public static object Run()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play before installing.");
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        if (director == null || mode == null || session == null) throw new InvalidOperationException("Open the classroom scene first.");
        var hint = director.GetComponent<AttentionDirectionHint>();
        if (hint == null) hint = Undo.AddComponent<AttentionDirectionHint>(director.gameObject);
        var data = new SerializedObject(hint);
        data.FindProperty("director").objectReferenceValue = director;
        data.FindProperty("view").objectReferenceValue = mode;
        data.FindProperty("session").objectReferenceValue = session;
        data.FindProperty("panelMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Prototype/Materials/VRPanel.mat");
        data.ApplyModifiedProperties();
        Undo.RecordObject(hint, "Enable direction guidance");
        hint.enabled = true;
        var closeup = director.GetComponent<AttentionCloseupWindow>();
        if (closeup != null) { Undo.RecordObject(closeup, "Disable closeup experiment"); closeup.enabled = false; }
        data = new SerializedObject(director);
        data.FindProperty("directionHint").objectReferenceValue = hint;
        data.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(director.gameObject.scene);
        if (!EditorSceneManager.SaveScene(director.gameObject.scene)) throw new InvalidOperationException("Scene save failed.");
        return "Direction hint installed; closeup disabled; current Desktop/VR selection preserved.";
    }
}
