using System;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class InstallSwarmHint
{
    public static object Run()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play first.");
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        if (director == null) throw new InvalidOperationException("Open classroom scene.");
        var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Art/Prototype/Shaders/AttentionSwarm.shader");
        if (shader == null || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Swarm shader is missing or invalid.");
        const string path = "Assets/Art/Prototype/Materials/AttentionSwarm.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, path); }
        var hint = director.GetComponent<AttentionSwarmHint>();
        if (hint == null) hint = Undo.AddComponent<AttentionSwarmHint>(director.gameObject);
        var data = new SerializedObject(hint);
        data.FindProperty("session").objectReferenceValue = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        data.FindProperty("view").objectReferenceValue = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        data.FindProperty("director").objectReferenceValue = director;
        data.FindProperty("swarmMaterial").objectReferenceValue = material;
        data.ApplyModifiedProperties();
        Undo.RecordObject(hint, "Enable swarm experiment"); hint.enabled = true;
        var arrow = director.GetComponent<AttentionDirectionHint>();
        if (arrow != null) { Undo.RecordObject(arrow, "Disable arrow experiment"); arrow.enabled = false; }
        var closeup = director.GetComponent<AttentionCloseupWindow>();
        if (closeup != null) { Undo.RecordObject(closeup, "Disable closeup experiment"); closeup.enabled = false; }
        data = new SerializedObject(director);
        data.FindProperty("swarmHint").objectReferenceValue = hint;
        data.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(director.gameObject.scene);
        if (!EditorSceneManager.SaveScene(director.gameObject.scene)) throw new InvalidOperationException("Scene save failed.");
        return "Swarm enabled, arrow/closeup disabled, existing mode/audio preserved.";
    }
}
