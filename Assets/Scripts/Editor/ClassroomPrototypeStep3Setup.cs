using System;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ClassroomPrototypeStep3Setup
{
    public const string Thought = "Everyone else seems to know what to do. Why am I already lost? What did the teacher just say?";
    private const string AudioFolder = "Assets/Audio/Prototype/";

    [MenuItem("Prototype/03 Complete three distractions")]
    public static void Install()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ClassroomPrototypeBuilder.ScenePath)
            throw new InvalidOperationException("Open ClassroomPrototype in Edit mode before adding the remaining events.");
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        if (director == null)
            throw new InvalidOperationException("Add the first distraction with Prototype > 02 first.");
        var settings = new SerializedObject(director);
        var events = settings.FindProperty("distractions");
        if (events.arraySize >= 3)
        {
            Selection.activeGameObject = director.gameObject;
            Debug.Log("All three distractions are already installed. Existing parameters and art are preserved.");
            return;
        }

        Transform focused = Require("DistractionTargets/FocusedTarget");
        Transform window = Require("DistractionTargets/WindowTarget");
        Transform car = Require("PlaceholderArt/Outdoors/Car");
        Transform hud = Require("PrototypeUI/SafeArea/HUD");
        AudioSource teacher = Require("DistractionTargets/TeacherTarget/TeacherInstruction").GetComponent<AudioSource>();
        AudioClip thoughtClip = LoadClip("InnerThought.wav");
        AudioClip passingClip = LoadClip("PassingCar.wav");
        AudioClip teacherClip = LoadClip("TeacherInstructionFull.wav");

        var motion = Undo.AddComponent<PassingCarStimulus>(director.gameObject);
        var motionSettings = new SerializedObject(motion);
        Vector3 origin = car.localPosition;
        motionSettings.FindProperty("car").objectReferenceValue = car;
        motionSettings.FindProperty("localStart").vector3Value = origin + Vector3.back * 4.5f;
        motionSettings.FindProperty("localEnd").vector3Value = origin + Vector3.forward * 9.5f;
        motionSettings.FindProperty("travelSeconds").floatValue = 12f;
        motionSettings.ApplyModifiedPropertiesWithoutUndo();

        var thoughtSource = Source("InnerThought", director.transform, thoughtClip, 0.76f, false);
        var passingSource = Source("PassingCarAudio", car, passingClip, 0.45f, true);
        passingSource.transform.localPosition = new Vector3(0, 0.65f, 0);

        var panel = new GameObject("InnerThoughtPanel", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        Undo.RegisterCreatedObjectUndo(panel, "Add inner thought caption");
        panel.transform.SetParent(hud, false);
        var panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0);
        panelRect.pivot = new Vector2(0.5f, 0);
        panelRect.anchoredPosition = new Vector2(0, 122);
        panelRect.sizeDelta = new Vector2(1000, 112);
        var background = panel.GetComponent<UnityEngine.UI.Image>();
        background.color = new Color(0.97f, 0.96f, 0.91f, 0.97f);
        background.raycastTarget = false;
        var textObject = new GameObject("Thought", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(panel.transform, false);
        var text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = 26;
        text.fontStyle = FontStyles.Italic;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.12f, 0.19f, 0.22f);
        text.raycastTarget = false;
        text.text = Thought;
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = new Vector2(26, 14);
        text.rectTransform.offsetMax = new Vector2(-26, -14);
        panel.SetActive(false);

        settings.Update();
        settings.FindProperty("innerThoughtPanel").objectReferenceValue = panel;
        settings.FindProperty("innerThoughtText").objectReferenceValue = text;
        events = settings.FindProperty("distractions");
        events.arraySize = 3;
        Configure(events.GetArrayElementAtIndex(1), "Focused classmate / self-doubt", focused, thoughtSource,
            12f, 1.4f, 4.8f, 5f, 22f, 75f, Thought, null);
        Configure(events.GetArrayElementAtIndex(2), "Passing car outside", window, passingSource,
            12f, 1.4f, 5f, 5.6f, 22f, 65f, string.Empty, motion);
        settings.FindProperty("recoverySeconds").floatValue = 3f;
        settings.ApplyModifiedPropertiesWithoutUndo();

        // Keep a custom recording if one has already replaced the original placeholder.
        AudioClip originalTeacher = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + "TeacherInstruction.wav");
        if (teacher != null && (teacher.clip == null || teacher.clip == originalTeacher))
        {
            Undo.RecordObject(teacher, "Extend the placeholder lesson");
            teacher.clip = teacherClip;
        }
        ImprovePlaceholderCarVisibility();
        PlayerSettings.Android.bundleVersionCode = 3;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        PrototypeConfigurationSetup.ConfigureScene();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = director.gameObject;
        Debug.Log("Three-distraction sequence ready. Default duration is about 67 seconds; T previews the next waiting event in Play mode.");
    }

    public static void ImprovePlaceholderCarVisibility()
    {
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("Adjust the placeholder car in Edit mode.");
        Transform car = Require("PlaceholderArt/Outdoors/Car");
        Renderer body = car.Find("Body")?.GetComponent<Renderer>();
        Renderer cabin = car.Find("Cabin")?.GetComponent<Renderer>();
        if (body == null || cabin == null)
            return;
        Undo.RecordObject(car, "Size the placeholder car");
        if (car.localScale == Vector3.one)
            car.localScale = Vector3.one * 1.6f;
        Undo.RecordObject(body, "Color the placeholder car");
        Undo.RecordObject(cabin, "Color the placeholder windows");
        body.sharedMaterial = CarMaterial("CarBody", new Color(0.82f, 0.36f, 0.17f));
        cabin.sharedMaterial = CarMaterial("CarGlass", new Color(0.10f, 0.20f, 0.25f));
        LowerPlaceholderWindowSill();
    }

    private static void LowerPlaceholderWindowSill()
    {
        Transform room = GameObject.Find("PlaceholderArt/Room")?.transform;
        Transform sill = room != null ? room.Find("WindowSillWall") : null;
        if (sill == null || !Mathf.Approximately(sill.localScale.y, 1f))
            return;
        SetVertical(sill, 0.3f, 0.6f);
        foreach (string name in new[] { "WindowBackWall", "WindowFrontWall" })
        {
            Transform wall = room.Find(name);
            if (wall != null)
                SetVertical(wall, 1.8f, 2.4f);
        }
        foreach (Transform child in room)
        {
            if (child.name != "WindowFrame")
                continue;
            if (child.localScale.y > 1.5f)
                SetVertical(child, 1.8f, 2.4f);
            else if (Mathf.Approximately(child.localPosition.y, 1f))
                SetVertical(child, 0.6f, child.localScale.y);
        }
    }

    private static void SetVertical(Transform target, float center, float height)
    {
        Undo.RecordObject(target, "Open the placeholder window view");
        Vector3 position = target.localPosition;
        position.y = center;
        target.localPosition = position;
        Vector3 scale = target.localScale;
        scale.y = height;
        target.localScale = scale;
    }

    private static Material CarMaterial(string name, Color color)
    {
        string path = "Assets/Art/Prototype/Materials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null)
            return material;
        material = new Material(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.defaultMaterial)
        {
            name = name,
            color = color
        };
        material.SetFloat("_Smoothness", 0.15f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void Configure(SerializedProperty item, string name, Transform target, AudioSource sound,
        float delay, float cue, float pull, float linger, float speed, float angle, string thought, PassingCarStimulus motion)
    {
        item.FindPropertyRelative("name").stringValue = name;
        item.FindPropertyRelative("target").objectReferenceValue = target;
        item.FindPropertyRelative("sound").objectReferenceValue = sound;
        item.FindPropertyRelative("delayBeforeCue").floatValue = delay;
        item.FindPropertyRelative("cueSeconds").floatValue = cue;
        item.FindPropertyRelative("pullSeconds").floatValue = pull;
        item.FindPropertyRelative("lingerSeconds").floatValue = linger;
        item.FindPropertyRelative("maximumDegreesPerSecond").floatValue = speed;
        item.FindPropertyRelative("maximumPullAngle").floatValue = angle;
        item.FindPropertyRelative("innerThought").stringValue = thought;
        item.FindPropertyRelative("movingCar").objectReferenceValue = motion;
    }

    private static Transform Require(string path)
    {
        var go = GameObject.Find(path);
        if (go == null)
            throw new InvalidOperationException("Missing classroom object: " + path);
        return go.transform;
    }

    private static AudioSource Source(string name, Transform parent, AudioClip clip, float volume, bool spatial)
    {
        var go = new GameObject(name, typeof(AudioSource));
        Undo.RegisterCreatedObjectUndo(go, "Add distraction sound");
        go.transform.SetParent(parent, false);
        var source = go.GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.clip = clip;
        source.volume = volume;
        source.spatialBlend = spatial ? 1f : 0f;
        source.dopplerLevel = 0;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 3;
        source.maxDistance = 25;
        return source;
    }

    private static AudioClip LoadClip(string name)
    {
        string path = AudioFolder + name;
        var importer = AssetImporter.GetAtPath(path) as AudioImporter;
        if (importer == null)
            throw new InvalidOperationException("Missing prototype audio: " + path);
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
}
