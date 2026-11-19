using System;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ClassroomPrototypeStep9Setup
{
    [MenuItem("Prototype/09 Refine pacing and spoken subtitles")]
    public static void Install()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ClassroomPrototypeBuilder.ScenePath)
            throw new InvalidOperationException("Open ClassroomPrototype in Edit mode first.");
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var data = new SerializedObject(director);
        var panel = data.FindProperty("dialoguePanel").objectReferenceValue as GameObject;
        var body = data.FindProperty("dialogueText").objectReferenceValue as TMP_Text;
        var events = data.FindProperty("distractions");
        if (panel == null || body == null || events.arraySize != 10)
            throw new InvalidOperationException("Install the ten-part sequence first.");
        if (data.FindProperty("dialogueSpeaker").objectReferenceValue != null)
        { Selection.activeGameObject = panel; return; }

        Undo.RecordObjects(new UnityEngine.Object[] { panel.GetComponent<RectTransform>(), panel.GetComponent<UnityEngine.UI.Image>(), body, body.rectTransform }, "Style spoken subtitles");
        body.fontStyle = FontStyles.Normal;
        body.fontSize = 30; body.fontSizeMin = 26; body.fontSizeMax = 30; body.enableAutoSizing = true;
        body.color = Color.white;
        body.alignment = TextAlignmentOptions.Top;
        body.raycastTarget = false;
        body.rectTransform.anchorMin = Vector2.zero; body.rectTransform.anchorMax = Vector2.one;
        body.rectTransform.offsetMin = new Vector2(12,0); body.rectTransform.offsetMax = new Vector2(-12,-32);
        const string materialPath = "Assets/Art/Prototype/Materials/SpokenSubtitle.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(body.fontSharedMaterial) { name = "SpokenSubtitle" };
            material.SetFloat(ShaderUtilities.ID_OutlineWidth,.17f);
            material.SetColor(ShaderUtilities.ID_OutlineColor,new Color(0,0,0,1));
            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor(ShaderUtilities.ID_UnderlayColor,new Color(0,0,0,.85f));
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY,-.5f);
            material.SetFloat(ShaderUtilities.ID_UnderlaySoftness,.15f);
            AssetDatabase.CreateAsset(material,materialPath);
        }
        body.fontSharedMaterial = material;
        var speakerObject = new GameObject("Speaker",typeof(RectTransform),typeof(TextMeshProUGUI));
        Undo.RegisterCreatedObjectUndo(speakerObject,"Add spoken subtitle speaker");
        speakerObject.transform.SetParent(panel.transform,false);
        var speaker = speakerObject.GetComponent<TextMeshProUGUI>();
        speaker.font = body.font; speaker.fontSharedMaterial = material;
        speaker.fontSize = 18; speaker.fontStyle = FontStyles.Bold; speaker.characterSpacing = 1.5f;
        speaker.color = new Color(1,.85f,.52f);
        speaker.alignment = TextAlignmentOptions.Center; speaker.raycastTarget = false;
        speaker.rectTransform.anchorMin = new Vector2(0,1); speaker.rectTransform.anchorMax = Vector2.one;
        speaker.rectTransform.pivot = new Vector2(.5f,1); speaker.rectTransform.sizeDelta = new Vector2(0,24);
        StyleSubtitlePanel(panel, body, speaker);
        data.FindProperty("dialogueSpeaker").objectReferenceValue = speaker;
        float[] waits = { 8,5,5,6,7,5,6,5,5,5 };
        for (int i=0;i<events.arraySize;i++) events.GetArrayElementAtIndex(i).FindPropertyRelative("delayBeforeCue").floatValue = waits[i];

        var lines = events.GetArrayElementAtIndex(0).FindPropertyRelative("stimulusSubtitles");
        lines.arraySize = 2;
        var first = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Sequence8/ChatA.wav");
        var combined = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Sequence8/GameConversation.wav");
        if (first == null || combined == null) throw new InvalidOperationException("The original two-student conversation clips are missing.");
        Subtitle(lines.GetArrayElementAtIndex(0),"Student 1","Are you signing up for the game this Friday?",0,first.length);
        Subtitle(lines.GetArrayElementAtIndex(1),"Student 2","Yeah! There are still places. You should join us!",first.length+.3f,combined.length);
        data.ApplyModifiedProperties();

        const string lessonPath = "Assets/Audio/Sequence8/LessonExtended.wav";
        var importer = AssetImporter.GetAtPath(lessonPath) as AudioImporter;
        if (importer == null) throw new InvalidOperationException("Generate LessonExtended.wav before installing.");
        importer.forceToMono = true;
        var sample = importer.defaultSampleSettings;
        sample.loadType = AudioClipLoadType.DecompressOnLoad; sample.preloadAudioData = true;
        sample.compressionFormat = AudioCompressionFormat.Vorbis; sample.quality = .8f;
        importer.defaultSampleSettings = sample; importer.SaveAndReimport();
        var teacher = data.FindProperty("teacherInstruction").objectReferenceValue as AudioSource;
        Undo.RecordObject(teacher,"Extend placeholder lesson for longer gaps");
        teacher.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(lessonPath);
        panel.SetActive(false);
        PlayerSettings.Android.bundleVersionCode = Mathf.Max(9,PlayerSettings.Android.bundleVersionCode);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        PrototypeConfigurationSetup.ConfigureScene();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = panel;
    }

    [MenuItem("Prototype/Refresh spoken subtitle style")]
    public static void RefreshSubtitleStyle()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ClassroomPrototypeBuilder.ScenePath)
            throw new InvalidOperationException("Open ClassroomPrototype in Edit mode first.");
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var data = new SerializedObject(director);
        var panel = data.FindProperty("dialoguePanel").objectReferenceValue as GameObject;
        var body = data.FindProperty("dialogueText").objectReferenceValue as TMP_Text;
        var speaker = data.FindProperty("dialogueSpeaker").objectReferenceValue as TMP_Text;
        if (panel == null || body == null || speaker == null)
            throw new InvalidOperationException("Install the spoken subtitles first.");
        StyleSubtitlePanel(panel, body, speaker);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        PrototypeConfigurationSetup.ConfigureScene();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = panel;
    }

    private static void StyleSubtitlePanel(GameObject panel, TMP_Text body, TMP_Text speaker)
    {
        var rect = panel.GetComponent<RectTransform>();
        var background = panel.GetComponent<UnityEngine.UI.Image>();
        Undo.RecordObjects(new UnityEngine.Object[] { rect, background, body.rectTransform, speaker.rectTransform }, "Improve subtitle contrast and placement");
        background.enabled = true;
        background.color = new Color(.035f,.055f,.065f,.84f);
        background.raycastTarget = false;
        // Position below the task label using the safe area's top edge.
        rect.anchorMin = new Vector2(.08f,1); rect.anchorMax = new Vector2(.92f,1);
        rect.pivot = new Vector2(.5f,1);
        rect.anchoredPosition = new Vector2(0,-130);
        rect.sizeDelta = new Vector2(0,126);
        speaker.rectTransform.anchorMin = new Vector2(0,1); speaker.rectTransform.anchorMax = Vector2.one;
        speaker.rectTransform.pivot = new Vector2(.5f,1);
        speaker.rectTransform.anchoredPosition = new Vector2(0,-12);
        speaker.rectTransform.sizeDelta = new Vector2(-48,24);
        body.rectTransform.anchorMin = Vector2.zero; body.rectTransform.anchorMax = Vector2.one;
        body.rectTransform.offsetMin = new Vector2(26,12);
        body.rectTransform.offsetMax = new Vector2(-26,-42);
    }
    private static void Subtitle(SerializedProperty line,string speaker,string text,float start,float end)
    {
        line.FindPropertyRelative("speaker").stringValue = speaker;
        line.FindPropertyRelative("text").stringValue = text;
        line.FindPropertyRelative("startSeconds").floatValue = start;
        line.FindPropertyRelative("endSeconds").floatValue = end;
    }
}
