// TEMP: one-off importer for the approved shortened teacher recording. Timing is authored in ShortTeacherVoiceMapping.json.
using System;
using System.IO;
using System.Reflection;
using ClassroomPrototype;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class InstallShortTeacher
{
    public static object Run()
    {
        if(Application.isPlaying)throw new Exception("Stop Play.");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var mapping=JObject.Parse(File.ReadAllText("Tools/PrototypeAudio/ShortTeacherVoiceMapping.json"));
        var director=UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        if(director==null){EditorSceneManager.OpenScene("Assets/Scenes/ClassroomPrototype.unity");director=UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();}
        EditorSceneManager.SaveScene(director.gameObject.scene,"Builds/Verification/ShortTeacherReview/Before.unity",true);
        var subtitles=Resources.Load<LectureSubtitleContent>("TeacherLectureSubtitles");
        File.Copy(AssetDatabase.GetAssetPath(subtitles),"Builds/Verification/ShortTeacherReview/BeforeSubtitles.asset",true);
        var lecture=AssetDatabase.LoadAssetAtPath<AudioClip>((string)mapping["lecture"]);
        var question=AssetDatabase.LoadAssetAtPath<AudioClip>((string)mapping["question"]);
        var closing=AssetDatabase.LoadAssetAtPath<AudioClip>((string)mapping["closing"]);
        if(lecture==null||question==null||closing==null)throw new Exception("Missing new voice assets");
        var data=new SerializedObject(director);
        var source=(AudioSource)data.FindProperty("teacherInstruction").objectReferenceValue;
        Undo.RecordObject(source,"Replace teacher lecture with AI");source.clip=lecture;
        var events=data.FindProperty("distractions");
        events.GetArrayElementAtIndex(4).FindPropertyRelative("beforeDialogue").GetArrayElementAtIndex(0).FindPropertyRelative("clip").objectReferenceValue=question;
        if(events.arraySize!=10)throw new Exception("Expected unchanged 10 events");
        var q=events.GetArrayElementAtIndex(4).FindPropertyRelative("beforeDialogue").GetArrayElementAtIndex(0);
        q.FindPropertyRelative("text").stringValue=(string)mapping["questionText"];
        var end=events.GetArrayElementAtIndex(9).FindPropertyRelative("afterDialogue").GetArrayElementAtIndex(0);
        end.FindPropertyRelative("clip").objectReferenceValue=closing;
        end.FindPropertyRelative("text").stringValue=(string)mapping["closingText"];
        for(int i=0;i<events.arraySize;i++){
            var e=events.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("minimumLectureSeconds").floatValue=(float)mapping["gates"][i];
            e.FindPropertyRelative("delayBeforeCue").floatValue=(float)mapping["delays"][i];
        }
        Undo.RecordObject(subtitles,"Align captions with AI teacher");
        subtitles.clip=lecture;subtitles.lines=mapping["lines"].ToObject<StimulusSubtitle[]>();
        if(!subtitles.Validate(out string reason))throw new Exception(reason);
        data.ApplyModifiedProperties();EditorUtility.SetDirty(subtitles);AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(director.gameObject.scene);EditorSceneManager.SaveScene(director.gameObject.scene);
        var mode=UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        File.WriteAllText("Builds/Verification/ShortTeacherReview/OriginalMode.txt",mode.RequestedMode.ToString());
        typeof(ExperienceModeController).GetField("requestedMode",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(mode,ExperienceModeController.ExperienceMode.Desktop);
        return new {lectureSeconds=lecture.length,questionSeconds=question.length,captions=subtitles.lines.Length};
    }
}
