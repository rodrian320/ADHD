using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using ClassroomPrototype;
using TMPro;
public static class InstallSubtitleStack
{
    static T Ref<T>(UnityEngine.Object obj,string name)where T:UnityEngine.Object=>(T)new SerializedObject(obj).FindProperty(name).objectReferenceValue;
    public static object Run()
    {
        if(Application.isPlaying)throw new Exception("Stop Play before installing subtitle layout.");
        var scene=EditorSceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/ClassroomPrototype.unity")throw new Exception("Unexpected scene");
        var director=UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();var lecture=UnityEngine.Object.FindFirstObjectByType<LectureSubtitlePresenter>();
        var spoken=Ref<GameObject>(director,"dialoguePanel");var thought=Ref<GameObject>(director,"innerThoughtPanel");var teacher=Ref<GameObject>(lecture,"panel");
        if(spoken.transform.parent!=thought.transform.parent||teacher.transform.parent!=thought.transform.parent)throw new Exception("Subtitle parents differ");
        Directory.CreateDirectory("Temp/restore/SubtitleOverlap");EditorSceneManager.SaveScene(scene,"Temp/restore/SubtitleOverlap/ClassroomPrototype.unity",true);
        var thoughtLayout=thought.GetComponent<CaptionLayout>()??thought.AddComponent<CaptionLayout>();var data=new SerializedObject(thoughtLayout);
        data.FindProperty("speaker").objectReferenceValue=thought.transform.Find("SourceLabel").GetComponent<TMP_Text>();
        data.FindProperty("body").objectReferenceValue=Ref<TMP_Text>(director,"innerThoughtText");
        data.FindProperty("minimumHeight").floatValue=140;data.ApplyModifiedProperties();
        var stack=thought.transform.parent.GetComponent<SubtitleStackLayout>()??thought.transform.parent.gameObject.AddComponent<SubtitleStackLayout>();
        var state=new SerializedObject(stack);var captions=state.FindProperty("bottomToTop");captions.arraySize=3;
        captions.GetArrayElementAtIndex(0).objectReferenceValue=teacher.GetComponent<CaptionLayout>();
        captions.GetArrayElementAtIndex(1).objectReferenceValue=thoughtLayout;
        captions.GetArrayElementAtIndex(2).objectReferenceValue=spoken.GetComponent<CaptionLayout>();state.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return new{saved=true,captions=3};
    }
}
