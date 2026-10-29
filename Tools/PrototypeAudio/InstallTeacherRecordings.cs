using System;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Run with Unity CLI script run, while ClassroomPrototype is open in Edit mode.
public static class InstallTeacherRecordings
{
    const string Folder = "Assets/Audio/TeacherRecordings/";
    public static object Run()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != "Assets/Scenes/ClassroomPrototype.unity")
            throw new InvalidOperationException("Open ClassroomPrototype in Edit mode first.");
        AssetDatabase.Refresh();
        foreach (string name in new[] { "TeacherLecture", "Teacher05", "TeacherEnding" })
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(Folder + name + ".wav");
            if (importer == null) throw new InvalidOperationException("Run ImportTeacherRecordings.py first.");
            var settings = importer.defaultSampleSettings;
            settings.loadType = name == "TeacherLecture" ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.75f;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = true;
            importer.SaveAndReimport();
        }
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var opening = UnityEngine.Object.FindFirstObjectByType<ClassroomOpeningSequence>();
        var data = new SerializedObject(director);
        var events = data.FindProperty("distractions");
        if (events.arraySize != 10) throw new InvalidOperationException("Expected the ten-part sequence.");
        var lecture = (AudioSource)data.FindProperty("teacherInstruction").objectReferenceValue;
        Undo.RecordObject(lecture, "Use recorded teacher lecture");
        lecture.clip = Clip("TeacherLecture");
        lecture.loop = false;
        lecture.playOnAwake = false;
        // Cues follow the recorded lecture clock, retaining the existing 5–8 second minimum gaps.
        float first = Clip("Teacher01").length;
        float second = first + Clip("Teacher02").length;
        float third = second + Clip("Teacher03").length;
        float question = third + Clip("Teacher04").length;
        float seventh = question + Clip("Teacher06").length;
        float eighth = seventh + Clip("Teacher07").length;
        float ninth = eighth + Clip("Teacher08").length;
        float[] cues = { 8, first + 5.5f, second + 6, third + 7, question, seventh, eighth, ninth, ninth + 20, lecture.clip.length };
        for (int i = 0; i < cues.Length; i++)
            events.GetArrayElementAtIndex(i).FindPropertyRelative("minimumLectureSeconds").floatValue = cues[i];
        var teacherQuestion = events.GetArrayElementAtIndex(4).FindPropertyRelative("beforeDialogue").GetArrayElementAtIndex(0);
        teacherQuestion.FindPropertyRelative("clip").objectReferenceValue = Clip("Teacher05");
        var ending = events.GetArrayElementAtIndex(9).FindPropertyRelative("afterDialogue").GetArrayElementAtIndex(0);
        ending.FindPropertyRelative("clip").objectReferenceValue = Clip("TeacherEnding");
        ending.FindPropertyRelative("text").stringValue = "I hope all of this information is clear. Please get your materials ready, and let's begin.";
        data.ApplyModifiedProperties();
        var openingData = new SerializedObject(opening);
        openingData.FindProperty("directFadeToLesson").boolValue = true;
        var greeting = openingData.FindProperty("teacherGreeting").objectReferenceValue as AudioSource;
        if (greeting != null)
        {
            Undo.RecordObject(greeting, "Disable opening speech");
            greeting.playOnAwake = false;
            greeting.clip = null;
        }
        openingData.ApplyModifiedProperties();
        PlayerSettings.Android.bundleVersionCode = Mathf.Max(11, PlayerSettings.Android.bundleVersionCode);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        return new { lecture = lecture.clip.name, duration = lecture.clip.length, cues, question = Clip("Teacher05").length, ending = Clip("TeacherEnding").length };
    }
    static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + name + ".wav")
        ?? throw new InvalidOperationException("Missing teacher recording: " + name);
}
