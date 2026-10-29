using System;
using System.IO;
using ClassroomPrototype;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class InstallParticipantRecordings
{
    const string Folder = "Assets/Audio/RecordedVoices/";
    public static object Run()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != "Assets/Scenes/ClassroomPrototype.unity")
            throw new InvalidOperationException("Open ClassroomPrototype in Edit mode first.");
        AssetDatabase.Refresh();
        var mapping = JObject.Parse(File.ReadAllText("Tools/PrototypeAudio/RecordedVoices/mapping.json"));
        foreach (string path in Directory.GetFiles(Folder, "*.wav"))
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(path.Replace('\\','/'));
            var settings = importer.defaultSampleSettings;
            settings.loadType = Path.GetFileNameWithoutExtension(path) == "TeacherLecture" ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.85f;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = true;
            importer.SaveAndReimport();
        }
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var data = new SerializedObject(director);
        var events = data.FindProperty("distractions");
        if (events.arraySize != 10) throw new InvalidOperationException("Expected ten events.");
        foreach (var item in mapping["thoughts"])
        {
            var ev = events.GetArrayElementAtIndex((int)item["event"]);
            ev.FindPropertyRelative("innerVoice").objectReferenceValue = Clip((string)item["asset"]);
            ev.FindPropertyRelative("innerThought").stringValue = (string)item["text"];
            var starts = ev.FindPropertyRelative("innerThoughtSentenceStarts");
            var times = (JArray)item["starts"];
            starts.arraySize = times.Count;
            for (int i=0;i<times.Count;i++) starts.GetArrayElementAtIndex(i).floatValue = (float)times[i];
        }
        var lecture = (AudioSource)data.FindProperty("teacherInstruction").objectReferenceValue;
        SetSource(lecture, Clip("TeacherLecture"), 0.92f, 6, 25);
        var inner = (AudioSource)data.FindProperty("innerVoice").objectReferenceValue;
        Undo.RecordObject(inner, "Balance recorded inner voice");
        inner.volume = 0.9f;
        data.FindProperty("lectureVolumeDuringThoughts").floatValue = 0.45f;
        data.FindProperty("lectureVolumeDuringConversation").floatValue = 0.55f;
        data.FindProperty("lectureVolumeDuringStimulus").floatValue = 0.45f;
        data.FindProperty("stimulusVolumeDuringThoughts").floatValue = 0.35f;
        events.GetArrayElementAtIndex(8).FindPropertyRelative("hummingClip").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SuppliedEffects/InnerHumming.wav") ?? Clip("InnerHumming");
        var chatEvent = events.GetArrayElementAtIndex(0);
        SetSource((AudioSource)chatEvent.FindPropertyRelative("sound").objectReferenceValue, Clip("GameConversation"), 0.92f, 4, 20);
        float firstLength = Clip("Student1").length;
        float secondStart = firstLength + (float)mapping["conversationGap"];
        var captions = chatEvent.FindPropertyRelative("stimulusSubtitles");
        captions.arraySize = 2;
        for(int i=0;i<2;i++)
        {
            var caption = captions.GetArrayElementAtIndex(i);
            caption.FindPropertyRelative("speaker").stringValue = "Student " + (i+1);
            caption.FindPropertyRelative("text").stringValue = (string)mapping["students"][i]["text"];
            caption.FindPropertyRelative("startSeconds").floatValue = i==0 ? 0 : secondStart;
            caption.FindPropertyRelative("endSeconds").floatValue = i==0 ? firstLength : Clip("GameConversation").length;
        }
        var dialogue = events.GetArrayElementAtIndex(4).FindPropertyRelative("beforeDialogue");
        var question = dialogue.GetArrayElementAtIndex(0);
        question.FindPropertyRelative("clip").objectReferenceValue = Clip("TeacherQuestion");
        SetSource((AudioSource)question.FindPropertyRelative("source").objectReferenceValue, null, 0.95f, 6, 25);
        var answer = dialogue.GetArrayElementAtIndex(1);
        answer.FindPropertyRelative("clip").objectReferenceValue = Clip("Student3");
        answer.FindPropertyRelative("speaker").stringValue = "Student 3";
        answer.FindPropertyRelative("text").stringValue = (string)mapping["students"][2]["text"];
        SetSource((AudioSource)answer.FindPropertyRelative("source").objectReferenceValue, Clip("Student3"), 0.92f, 4, 20);
        var ending = events.GetArrayElementAtIndex(9).FindPropertyRelative("afterDialogue").GetArrayElementAtIndex(0);
        ending.FindPropertyRelative("clip").objectReferenceValue = Clip("TeacherEnding");
        SetSource((AudioSource)ending.FindPropertyRelative("source").objectReferenceValue, null, 0.95f, 6, 25);
        RaiseEffect(events, 2, 0.8f);
        RaiseEffect(events, 5, 0.9f);
        RaiseEffect(events, 8, 0.8f);
        // Keep the clock almost inaudible outside its event, as requested previously.
        events.GetArrayElementAtIndex(7).FindPropertyRelative("focusedVolume").floatValue = 0.9f;
        data.ApplyModifiedProperties();
        PlayerSettings.Android.bundleVersionCode = Mathf.Max(12, PlayerSettings.Android.bundleVersionCode);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        return new { thoughts=9, students=3, conversationSeconds=Clip("GameConversation").length, secondStudentStarts=secondStart,
            lectureVolume=lecture.volume, innerVoiceVolume=inner.volume };
    }
    static void RaiseEffect(SerializedProperty events, int index, float volume)
    {
        var source = (AudioSource)events.GetArrayElementAtIndex(index).FindPropertyRelative("sound").objectReferenceValue;
        Undo.RecordObject(source, "Raise classroom effects"); source.volume = volume;
    }
    static void SetSource(AudioSource source, AudioClip clip, float volume, float min, float max)
    {
        Undo.RecordObject(source, "Use balanced recorded voice");
        if (clip != null) source.clip = clip;
        source.volume = volume; source.minDistance = min; source.maxDistance = max;
        source.playOnAwake = false; source.loop = false;
    }
    static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Folder+name+".wav")
        ?? throw new InvalidOperationException("Missing processed recording: "+name);
}
