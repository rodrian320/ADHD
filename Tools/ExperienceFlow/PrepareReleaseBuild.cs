using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ClassroomPrototype;
public static class PrepareReleaseBuild
{
    public static object PC() => SetMode(0);
    public static object VR() => SetMode(1);
    static object SetMode(int mode)
    {
        if(Application.isPlaying)throw new Exception("Stop Play mode first.");
        var scene=EditorSceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes/ClassroomPrototype.unity")throw new Exception("Unexpected scene.");
        Directory.CreateDirectory("Temp/restore/Release20261202");
        if(!File.Exists("Temp/restore/Release20261202/ClassroomPrototype.unity"))
            EditorSceneManager.SaveScene(scene,"Temp/restore/Release20261202/ClassroomPrototype.unity",true);
        var controller=UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var data=new SerializedObject(controller);data.FindProperty("requestedMode").enumValueIndex=mode;data.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        return new {mode=controller.RequestedMode.ToString(), activeTarget=EditorUserBuildSettings.activeBuildTarget.ToString(), apk=!EditorUserBuildSettings.buildAppBundle};
    }
}
