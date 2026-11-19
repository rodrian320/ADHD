using System;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ClassroomPrototypeStep4Setup
{
    [MenuItem("Prototype/04 Add contextual opening")]
    public static void Install()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ClassroomPrototypeBuilder.ScenePath)
            throw new InvalidOperationException("Open ClassroomPrototype in Edit mode before adding the opening.");
        var existing = UnityEngine.Object.FindFirstObjectByType<ClassroomOpeningSequence>();
        if (existing != null)
        {
            Selection.activeGameObject = existing.gameObject;
            Debug.Log("The opening is already installed. Existing scene settings are preserved.");
            return;
        }

        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var experience = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        Canvas canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
        Transform teacher = GameObject.Find("DistractionTargets/TeacherTarget")?.transform;
        const string clipPath = "Assets/Audio/Prototype/TeacherGreeting.wav";
        var importer = AssetImporter.GetAtPath(clipPath) as AudioImporter;
        if (session == null || experience == null || canvas == null || teacher == null || importer == null)
            throw new InvalidOperationException("The classroom setup or TeacherGreeting.wav is missing.");
        importer.forceToMono = true;
        AudioImporterSampleSettings sample = importer.defaultSampleSettings;
        sample.preloadAudioData = true;
        sample.loadType = AudioClipLoadType.DecompressOnLoad;
        sample.compressionFormat = AudioCompressionFormat.Vorbis;
        sample.quality = 0.7f;
        importer.defaultSampleSettings = sample;
        importer.SaveAndReimport();

        var audioObject = new GameObject("TeacherGreeting", typeof(AudioSource));
        Undo.RegisterCreatedObjectUndo(audioObject, "Add teacher greeting");
        audioObject.transform.SetParent(teacher, false);
        var audio = audioObject.GetComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.loop = false;
        audio.spatialBlend = 0;
        audio.volume = 0.8f;
        audio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);

        var curtainObject = new GameObject("OpeningCurtain", typeof(RectTransform), typeof(CanvasRenderer),
            typeof(UnityEngine.UI.Image), typeof(CanvasGroup));
        Undo.RegisterCreatedObjectUndo(curtainObject, "Add opening transition");
        curtainObject.transform.SetParent(canvas.transform, false);
        curtainObject.transform.SetAsFirstSibling();
        var rect = curtainObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var image = curtainObject.GetComponent<UnityEngine.UI.Image>();
        image.color = Color.black;
        image.raycastTarget = false;
        var group = curtainObject.GetComponent<CanvasGroup>();
        group.alpha = 0;
        group.interactable = false;
        group.blocksRaycasts = false;

        var opening = Undo.AddComponent<ClassroomOpeningSequence>(experience.gameObject);
        var openingSettings = new SerializedObject(opening);
        openingSettings.FindProperty("teacherGreeting").objectReferenceValue = audio;
        openingSettings.FindProperty("curtain").objectReferenceValue = group;
        openingSettings.ApplyModifiedPropertiesWithoutUndo();
        var sessionSettings = new SerializedObject(session);
        sessionSettings.FindProperty("opening").objectReferenceValue = opening;
        sessionSettings.ApplyModifiedPropertiesWithoutUndo();

        PlayerSettings.Android.bundleVersionCode = 4;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        PrototypeConfigurationSetup.ConfigureScene();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = experience.gameObject;
        Debug.Log("Opening installed: Begin > teacher greeting > student view > lesson. The opening can be paused or ended.");
    }
}
