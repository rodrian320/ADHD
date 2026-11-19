using System;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ClassroomPrototypeStep2Setup
{
    private const string TeacherClip = "Assets/Audio/Prototype/TeacherInstruction.wav";
    private const string ChatClip = "Assets/Audio/Prototype/ClassmateConversation.wav";

    [MenuItem("Prototype/02 Add first distraction")]
    public static void Install()
    {
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("Stop Play mode before updating the scene.");
        if (SceneManager.GetActiveScene().path != ClassroomPrototypeBuilder.ScenePath)
            throw new InvalidOperationException("Open ClassroomPrototype before adding its first distraction.");
        var existing = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        if (existing != null)
        {
            Selection.activeGameObject = existing.gameObject;
            Debug.Log("The distraction is already installed. Adjust its values on Experience in the Inspector.");
            return;
        }

        PrototypeSession session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        PhoneLookController look = UnityEngine.Object.FindFirstObjectByType<PhoneLookController>();
        Transform offset = GameObject.Find("StudentSeat/AttentionOffset")?.transform;
        Transform teacherTarget = GameObject.Find("DistractionTargets/TeacherTarget")?.transform;
        Transform talkingTarget = GameObject.Find("DistractionTargets/TalkingTarget")?.transform;
        Transform hud = GameObject.Find("PrototypeUI/SafeArea/HUD")?.transform;
        if (session == null || look == null || offset == null || teacherTarget == null || talkingTarget == null || hud == null)
            throw new InvalidOperationException("The classroom camera, targets, or HUD are missing.");
        AudioClip teacherClip = LoadClip(TeacherClip);
        AudioClip chatClip = LoadClip(ChatClip);

        var experience = new GameObject("Experience");
        Undo.RegisterCreatedObjectUndo(experience, "Add classroom distraction");
        var pull = experience.AddComponent<AttentionPullController>();
        Set(pull, ("session", session), ("attentionOffset", offset), ("viewCamera", Camera.main));
        var cueObject = new GameObject("DistractionCue", typeof(RectTransform), typeof(CanvasRenderer), typeof(DistractionCueGraphic));
        Undo.RegisterCreatedObjectUndo(cueObject, "Add distraction circle");
        cueObject.transform.SetParent(hud, false);
        var cueRect = cueObject.GetComponent<RectTransform>();
        cueRect.anchorMin = cueRect.anchorMax = cueRect.pivot = Vector2.one * 0.5f;
        cueRect.sizeDelta = new Vector2(110, 110);
        var cue = cueObject.GetComponent<DistractionCueGraphic>();
        cue.color = new Color(1f, 0.76f, 0.3f, 0.95f);
        cue.raycastTarget = false;
        Set(cue, ("viewCamera", Camera.main), ("session", session));
        cueObject.SetActive(false);

        AudioSource teacher = CreateSource("TeacherInstruction", teacherTarget, teacherClip, 0.82f, 4f, 22f);
        AudioSource chat = CreateSource("ClassmateConversation", talkingTarget, chatClip, 0.8f, 2f, 12f);
        var director = experience.AddComponent<ClassroomExperienceDirector>();
        Set(director, ("session", session), ("look", look), ("pull", pull), ("cue", cue), ("teacherInstruction", teacher));
        var settings = new SerializedObject(director);
        SerializedProperty events = settings.FindProperty("distractions");
        events.arraySize = 1;
        SerializedProperty first = events.GetArrayElementAtIndex(0);
        first.FindPropertyRelative("name").stringValue = "Classmates talking";
        first.FindPropertyRelative("target").objectReferenceValue = talkingTarget;
        first.FindPropertyRelative("sound").objectReferenceValue = chat;
        first.FindPropertyRelative("delayBeforeCue").floatValue = 8;
        first.FindPropertyRelative("cueSeconds").floatValue = 1.2f;
        first.FindPropertyRelative("pullSeconds").floatValue = 4;
        first.FindPropertyRelative("lingerSeconds").floatValue = 3.2f;
        first.FindPropertyRelative("maximumDegreesPerSecond").floatValue = 24;
        first.FindPropertyRelative("maximumPullAngle").floatValue = 55;
        settings.FindProperty("recoverySeconds").floatValue = 10;
        settings.ApplyModifiedPropertiesWithoutUndo();

        // The friend turns around to face the talking student in the greybox.
        var friend = GameObject.Find("PlaceholderArt/People/TalkingFriend");
        if (friend != null)
        {
            Undo.RecordObject(friend.transform, "Face the classmate");
            friend.transform.localRotation = Quaternion.identity;
        }
        var task = GameObject.Find("PrototypeUI/SafeArea/HUD/Task/TaskText")?.GetComponent<TMPro.TMP_Text>();
        if (task != null)
        {
            Undo.RecordObject(task, "Set the teacher attention task");
            task.text = "Pay attention to the teacher";
        }
        PlayerSettings.Android.bundleVersionCode = 2;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        PrototypeConfigurationSetup.ConfigureScene();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = experience;
        Debug.Log("First distraction installed. Play > Begin; chatting starts after eight seconds. T previews it immediately in the Editor.");
    }

    [MenuItem("Prototype/Preview distraction now")]
    public static void Preview()
    {
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        if (!EditorApplication.isPlaying || director == null || !director.TriggerCurrentDistraction())
            Debug.Log("Enter Play mode and click Begin, then preview while waiting for the next distraction.");
    }

    private static AudioClip LoadClip(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as AudioImporter;
        if (importer == null)
            throw new InvalidOperationException("Missing prototype voice clip: " + path);
        importer.forceToMono = true;
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        settings.preloadAudioData = true;
        settings.loadType = AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = 0.7f;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    private static AudioSource CreateSource(string name, Transform target, AudioClip clip, float volume, float min, float max)
    {
        var go = new GameObject(name, typeof(AudioSource));
        Undo.RegisterCreatedObjectUndo(go, "Add classroom audio");
        go.transform.SetParent(target, false);
        var source = go.GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.clip = clip;
        source.volume = volume;
        source.spatialBlend = 1;
        source.dopplerLevel = 0;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = min;
        source.maxDistance = max;
        return source;
    }

    private static void Set(UnityEngine.Object component, params (string name, UnityEngine.Object value)[] references)
    {
        var settings = new SerializedObject(component);
        foreach (var reference in references)
            settings.FindProperty(reference.name).objectReferenceValue = reference.value;
        settings.ApplyModifiedPropertiesWithoutUndo();
    }
}
