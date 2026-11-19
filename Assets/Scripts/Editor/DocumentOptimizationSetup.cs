using System;
using System.IO;
using System.Linq;
using System.Text;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// TEMP placeholder layout and sound migration. Playback reads the saved references and profiles.
public static class DocumentOptimizationSetup
{
    [Serializable]
    private sealed class CaptionFile
    {
        public StimulusSubtitle[] lines;
    }

    [MenuItem("Prototype/38 Apply confirmed document optimizations")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play before applying the scene migration.");
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        if (director == null) throw new InvalidOperationException("Open ClassroomPrototype first.");
        var cues = director.GetComponent<AttentionCueController>();
        var data = new SerializedObject(director);
        var events = data.FindProperty("distractions");
        if (events.arraySize != 10) throw new InvalidOperationException("Expected the existing ten-event prototype.");

        if (cues.Profile.mechanicsRevision < 2)
        {
            ConfigurePenSound(director, events.GetArrayElementAtIndex(1));
            ConfigurePhone(events.GetArrayElementAtIndex(2));
            ConfigureSpeech(director, events.GetArrayElementAtIndex(0));
            var closing = events.GetArrayElementAtIndex(events.arraySize - 1);
            closing.FindPropertyRelative("endFocusTarget").objectReferenceValue = Require("PlaceholderArt/Furniture/Desk_0_1/Paper");
            closing.FindPropertyRelative("endFocusSeconds").floatValue = 3.5f;
            data.ApplyModifiedProperties();
            ConfigureThoughtPlacement(director);
            PlaceClassroomCues();
            cues.Profile.mechanicsRevision = 2;
            EditorUtility.SetDirty(cues.Profile);
        }

        ImportCaptions();
        ReadablePresentationSetup.Install();
        AttentionMechanicsSetup.Install();
        var thoughts = ExperienceComfortSetup.Ref<InnerThoughtPresentation>(director, "innerThoughtPresentation");
        data.Update();
        events = data.FindProperty("distractions");
        for (int i = 0; i < events.arraySize; i++)
        {
            var item = events.GetArrayElementAtIndex(i);
            if (!thoughts.ValidateText(item.FindPropertyRelative("innerThought").stringValue, out string reason))
                throw new InvalidOperationException(item.FindPropertyRelative("name").stringValue + ": " + reason);
        }
        PrototypeConfigurationSetup.ValidateSceneReferences();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(director.gameObject.scene);
        if (!EditorSceneManager.SaveScene(director.gameObject.scene)) throw new InvalidOperationException("Scene save failed.");
    }

    private static void PlaceClassroomCues()
    {
        Transform people = Require("PlaceholderArt/People");
        Move(people.Find("TalkingStudent"), new Vector3(-2.5f, 0, 1.55f));
        Move(people.Find("TalkingFriend"), new Vector3(0, 0, 1.55f));
        Move(people.Find("FrontLeftStudent"), new Vector3(-2.5f, 0, -3.25f));
        Move(people.Find("FrontCenterStudent"), new Vector3(0, 0, -3.25f));
        Move(Require("DistractionTargets/TalkingTarget"), new Vector3(-1.25f, 1.3f, 1.55f));
        Move(people.Find("SneezingStudent"), new Vector3(2.5f, 0, 3.95f));
        Move(Require("DistractionTargets/SneezeTarget"), new Vector3(2.5f, 1.3f, 3.95f));
        // Move the sneezer's desk and chair together to the free front-right position.
        Move(Require("PlaceholderArt/Furniture/Desk_0_2"), new Vector3(2.5f, 0, 4.55f));
        var bag = Require("PlaceholderArt/SequenceProps/Backpack");
        Move(bag, new Vector3(-.85f, bag.position.y, -.35f));
        Move(Require("DistractionTargets/BackpackTarget"), new Vector3(-.85f, .6f, -.35f));
    }

    private static void ConfigurePhone(SerializedProperty item)
    {
        var source = item.FindPropertyRelative("sound").objectReferenceValue as AudioSource;
        if (source == null) throw new InvalidOperationException("Phone sound is missing.");
        source.loop = false;
        EditorUtility.SetDirty(source);
        item.FindPropertyRelative("maximumSoundSeconds").floatValue = .8f;
    }

    private static void ConfigureSpeech(ClassroomExperienceDirector director, SerializedProperty item)
    {
        var source = item.FindPropertyRelative("sound").objectReferenceValue as AudioSource;
        if (source == null) throw new InvalidOperationException("Classmate conversation sound is missing.");
        var filter = source.GetComponent<AudioLowPassFilter>();
        if (filter == null) filter = Undo.AddComponent<AudioLowPassFilter>(source.gameObject);
        var output = source.GetComponent<ComfortAudioOutput>();
        ExperienceComfortSetup.Set(output, "attentionSpeechFilter", filter);
        filter.cutoffFrequency = director.GetComponent<AttentionCueController>().Profile.unattendedSpeechCutoff;
        EditorUtility.SetDirty(filter);
    }

    private static void ConfigurePenSound(ClassroomExperienceDirector director, SerializedProperty item)
    {
        if (item.FindPropertyRelative("sound").objectReferenceValue != null) return;
        const string clipPath = "Assets/Audio/Prototype/TemporaryNarrative/PenScratch_TEMP.wav";
        if (!File.Exists(clipPath)) WriteTemporaryPenSound(clipPath);
        AssetDatabase.ImportAsset(clipPath, ImportAssetOptions.ForceSynchronousImport);
        var target = item.FindPropertyRelative("target").objectReferenceValue as Transform;
        var soundObject = target.Find("PenScratch_TEMP");
        if (soundObject == null)
        {
            soundObject = new GameObject("PenScratch_TEMP").transform;
            Undo.RegisterCreatedObjectUndo(soundObject.gameObject, "Add temporary pen scratch sound");
            soundObject.SetParent(target, false);
        }
        var source = soundObject.GetComponent<AudioSource>();
        if (source == null) source = Undo.AddComponent<AudioSource>(soundObject.gameObject);
        source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
        source.playOnAwake = source.loop = false;
        source.spatialBlend = 1;
        source.volume = .55f;
        source.minDistance = .5f;
        source.maxDistance = 6;
        source.rolloffMode = AudioRolloffMode.Linear;
        var output = source.GetComponent<ComfortAudioOutput>();
        if (output == null) output = Undo.AddComponent<ComfortAudioOutput>(soundObject.gameObject);
        ExperienceComfortSetup.Set(output, "comfort", director.GetComponent<ExperienceComfortController>());
        ExperienceComfortSetup.Set(output, "guidance", director.GetComponent<AttentionCueController>());
        var outputData = new SerializedObject(output);
        outputData.FindProperty("kind").enumValueIndex = (int)ExperienceAudioKind.Effect;
        outputData.ApplyModifiedProperties();
        item.FindPropertyRelative("sound").objectReferenceValue = source;
    }

    private static void WriteTemporaryPenSound(string path)
    {
        // TEMP procedural scratch, replaced by a recorded sound in the final sound pass.
        const int sampleRate = 22050;
        const float seconds = .65f;
        int samples = Mathf.RoundToInt(sampleRate * seconds);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using (var writer = new BinaryWriter(File.Create(path)))
        {
            writer.Write(Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + samples * 2);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16);
            writer.Write((short)1); writer.Write((short)1); writer.Write(sampleRate);
            writer.Write(sampleRate * 2); writer.Write((short)2); writer.Write((short)16);
            writer.Write(Encoding.ASCII.GetBytes("data")); writer.Write(samples * 2);
            var random = new System.Random(38);
            float previous = 0;
            for (int i = 0; i < samples; i++)
            {
                float time = i / (float)sampleRate;
                float noise = (float)random.NextDouble() * 2 - 1;
                float envelope = Mathf.Sin(Mathf.PI * time / seconds) * (.55f + .45f * Mathf.Sin(time * 35));
                float scratch = (noise - previous * .7f) * envelope * .12f;
                writer.Write((short)(Mathf.Clamp(scratch, -1, 1) * short.MaxValue));
                previous = noise;
            }
        }
    }

    private static void ConfigureThoughtPlacement(ClassroomExperienceDirector director)
    {
        var vr = director.GetComponent<VRClassroomUI>();
        var thought = ExperienceComfortSetup.Ref<GameObject>(director, "innerThoughtPanel").GetComponent<RectTransform>();
        var data = new SerializedObject(vr);
        data.FindProperty("thoughtPanel").objectReferenceValue = thought;
        data.FindProperty("thoughtGuidance").objectReferenceValue = director.GetComponent<AttentionCueController>();
        var protectedTargets = data.FindProperty("thoughtProtectedTargets");
        var heads = Require("PlaceholderArt/People").GetComponentsInChildren<Transform>(true)
            .Where(target => target.name == "Head").ToArray();
        protectedTargets.arraySize = heads.Length;
        for (int i = 0; i < heads.Length; i++) protectedTargets.GetArrayElementAtIndex(i).objectReferenceValue = heads[i];
        var rectangles = data.FindProperty("rectLayouts");
        for (int i = 0; i < rectangles.arraySize; i++)
        {
            var rectangle = rectangles.GetArrayElementAtIndex(i);
            if (rectangle.FindPropertyRelative("target").objectReferenceValue == thought)
                rectangle.FindPropertyRelative("size").vector2Value = new Vector2(720, 160);
        }
        data.ApplyModifiedProperties();
        EditorUtility.SetDirty(ExperienceComfortSetup.Ref<VRInterfaceLayout>(vr, "layout"));
    }

    private static void ImportCaptions()
    {
        var content = Resources.Load<LectureSubtitleContent>("TeacherLectureSubtitles");
        if (content.schemaVersion >= 2) return;
        var captions = JsonUtility.FromJson<CaptionFile>(File.ReadAllText("Tools/PrototypeAudio/teacher-lecture-subtitles.json"));
        var previous = content.lines;
        content.lines = captions.lines;
        if (!content.Validate(out string reason))
        {
            content.lines = previous;
            throw new InvalidOperationException(reason);
        }
        content.schemaVersion = 2;
        EditorUtility.SetDirty(content);
    }

    private static Transform Require(string path)
    {
        var found = GameObject.Find(path);
        if (found == null) throw new InvalidOperationException("Missing prototype object " + path);
        return found.transform;
    }

    private static void Move(Transform target, Vector3 position)
    {
        if (target == null) throw new InvalidOperationException("Missing prototype actor.");
        Undo.RecordObject(target, "Place classroom cue within seated viewing range");
        target.position = position;
    }
}
