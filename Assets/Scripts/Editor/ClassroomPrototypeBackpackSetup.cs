using System;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ClassroomPrototypeBackpackSetup
{
    [MenuItem("Prototype/Refine pen to backpack sequence")]
    public static void Install()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ClassroomPrototypeBuilder.ScenePath)
            throw new InvalidOperationException("Open ClassroomPrototype in Edit mode first.");
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var pen = GameObject.Find("PlaceholderArt/Furniture/Desk_0_1/Pencil");
        var bag = GameObject.Find("DistractionTargets/BackpackTarget");
        if (director == null || pen == null || bag == null)
            throw new InvalidOperationException("The classroom pen, backpack or experience is missing.");
        var data = new SerializedObject(director);
        var events = data.FindProperty("distractions");
        if (events.arraySize != 10)
            throw new InvalidOperationException("Install the ten-part sequence first.");
        var item = events.GetArrayElementAtIndex(1);
        item.FindPropertyRelative("target").objectReferenceValue = pen.transform;
        item.FindPropertyRelative("followUpTarget").objectReferenceValue = bag.transform;
        item.FindPropertyRelative("followUpThoughtSentence").intValue = 1;
        item.FindPropertyRelative("guideVertically").boolValue = true;
        data.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        PrototypeConfigurationSetup.ConfigureScene();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = director.gameObject;
    }
}
