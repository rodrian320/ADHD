using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using ClassroomPrototype;
public static class RefineMeetingPanels
{
    public static object Run()
    {
        if(Application.isPlaying)throw new Exception("Stop Play before editing meeting UI.");
        var scene=EditorSceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/ClassroomPrototype.unity")throw new Exception("Unexpected scene.");
        Directory.CreateDirectory("Temp/restore/MeetingPanelRefinement");EditorSceneManager.SaveScene(scene,"Temp/restore/MeetingPanelRefinement/ClassroomPrototype.unity",true);
        var ending=UnityEngine.Object.FindFirstObjectByType<ExperienceEndingController>();
        var card=ending.CompletionPanel.GetComponentInChildren<ReadingCardLayout>(true);var cardData=new SerializedObject(card);cardData.FindProperty("minimumHeight").floatValue=640;cardData.ApplyModifiedProperties();
        var profile=AssetDatabase.LoadAssetAtPath<ConversationPresentationProfile>("Assets/Resources/ConversationPresentation.asset");
        profile.choiceMin=new Vector2(.12f,.025f);profile.choiceMax=new Vector2(.88f,.465f);
        profile.dialogueMin=new Vector2(.1f,.015f);profile.dialogueMax=new Vector2(.9f,.26f);
        EditorUtility.SetDirty(profile);AssetDatabase.SaveAssetIfDirty(profile);
        var text=AssetDatabase.LoadAssetAtPath<ExperienceUIContent>("Assets/Resources/ExperienceUI.asset");
        text.vrIntroduction=text.vrHint="Point at a button and press the trigger to select.";
        EditorUtility.SetDirty(text);AssetDatabase.SaveAssetIfDirty(text);
        var cc=UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();var mode=UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();var perspective=UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
        var head=perspective.Aaron.GetComponentsInChildren<Transform>(true).First(t=>t.name=="mixamorig:Head");
        var clearance=cc.GetComponent<ConversationFaceClearance>()??cc.gameObject.AddComponent<ConversationFaceClearance>();var data=new SerializedObject(clearance);
        data.FindProperty("conversation").objectReferenceValue=cc;data.FindProperty("view").objectReferenceValue=mode;data.FindProperty("layout").objectReferenceValue=profile;data.FindProperty("head").objectReferenceValue=head;data.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        return new{saved=true,endingMinimumHeight=640,choicesLowered=true,faceClearance=true,vrControls=text.vrIntroduction};
    }
}
