using System;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ClassroomPrototypeStep6Setup
{
    [MenuItem("Prototype/06 Clarify inner thoughts")]
    public static void Install()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ClassroomPrototypeBuilder.ScenePath)
            throw new InvalidOperationException("Open ClassroomPrototype in Edit mode first.");
        var existing = UnityEngine.Object.FindFirstObjectByType<InnerThoughtPresentation>();
        if (existing != null)
        {
            Selection.activeGameObject = existing.gameObject;
            return;
        }
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        if (director == null || session == null)
            throw new InvalidOperationException("The classroom experience is missing.");
        var data = new SerializedObject(director);
        var panel = data.FindProperty("innerThoughtPanel").objectReferenceValue as GameObject;
        var body = data.FindProperty("innerThoughtText").objectReferenceValue as TMP_Text;
        if (panel == null || body == null || panel.GetComponent<UnityEngine.UI.Image>() == null)
            throw new InvalidOperationException("Install the three-distraction scene before upgrading the thought card.");

        var rect = panel.GetComponent<RectTransform>();
        var background = panel.GetComponent<UnityEngine.UI.Image>();
        Undo.RecordObjects(new UnityEngine.Object[] { rect, background, body, body.rectTransform }, "Style inner thought card");
        rect.anchorMin = new Vector2(0.12f, 0);
        rect.anchorMax = new Vector2(0.88f, 0);
        rect.pivot = new Vector2(0.5f, 0);
        rect.anchoredPosition = new Vector2(0, 122);
        rect.sizeDelta = new Vector2(0, 142);
        background.color = new Color(0.14f, 0.15f, 0.23f, 0.97f);
        background.raycastTarget = false;
        var group = panel.GetComponent<CanvasGroup>();
        if (group == null) group = Undo.AddComponent<CanvasGroup>(panel);
        group.alpha = 0;
        group.interactable = group.blocksRaycasts = false;

        body.fontStyle = FontStyles.Italic;
        body.fontSize = 28;
        body.enableAutoSizing = true;
        body.fontSizeMin = 24;
        body.fontSizeMax = 28;
        body.alignment = TextAlignmentOptions.MidlineLeft;
        body.overflowMode = TextOverflowModes.Ellipsis;
        body.color = new Color(0.97f, 0.96f, 1);
        body.raycastTarget = false;
        body.rectTransform.anchorMin = Vector2.zero;
        body.rectTransform.anchorMax = Vector2.one;
        body.rectTransform.offsetMin = new Vector2(30, 16);
        body.rectTransform.offsetMax = new Vector2(-30, -48);

        var labelObject = new GameObject("SourceLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
        Undo.RegisterCreatedObjectUndo(labelObject, "Label the player's thoughts");
        labelObject.transform.SetParent(panel.transform, false);
        var label = labelObject.GetComponent<TextMeshProUGUI>();
        label.font = body.font;
        label.text = "MY THOUGHTS";
        label.fontSize = 18;
        label.fontStyle = FontStyles.Bold;
        label.characterSpacing = 3;
        label.color = new Color(0.80f, 0.76f, 0.96f);
        label.raycastTarget = false;
        label.rectTransform.anchorMin = new Vector2(0, 1);
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.pivot = new Vector2(0.5f, 1);
        label.rectTransform.anchoredPosition = new Vector2(0, -17);
        label.rectTransform.sizeDelta = new Vector2(-60, 25);

        var accent = new GameObject("ThoughtAccent", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        Undo.RegisterCreatedObjectUndo(accent, "Distinguish thought card from stimulus cue");
        accent.transform.SetParent(panel.transform, false);
        var accentRect = accent.GetComponent<RectTransform>();
        accentRect.anchorMin = Vector2.zero;
        accentRect.anchorMax = new Vector2(0, 1);
        accentRect.pivot = new Vector2(0, 0.5f);
        accentRect.sizeDelta = new Vector2(4, 0);
        accent.GetComponent<UnityEngine.UI.Image>().color = new Color(0.73f, 0.66f, 0.94f);
        accent.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

        var presentation = Undo.AddComponent<InnerThoughtPresentation>(director.gameObject);
        var settings = new SerializedObject(presentation);
        settings.FindProperty("session").objectReferenceValue = session;
        settings.FindProperty("card").objectReferenceValue = group;
        settings.FindProperty("body").objectReferenceValue = body;
        settings.ApplyModifiedPropertiesWithoutUndo();
        data.Update();
        data.FindProperty("innerThoughtPresentation").objectReferenceValue = presentation;
        var events = data.FindProperty("distractions");
        for (int i = 0; i < events.arraySize; i++)
        {
            var item = events.GetArrayElementAtIndex(i);
            var audio = item.FindPropertyRelative("sound").objectReferenceValue as AudioSource;
            if (item.FindPropertyRelative("innerThought").stringValue != ClassroomPrototypeStep3Setup.Thought ||
                audio == null || AssetDatabase.GetAssetPath(audio.clip) != "Assets/Audio/Prototype/InnerThought.wav")
                continue;
            var times = item.FindPropertyRelative("innerThoughtSentenceStarts");
            if (times.arraySize != 0) continue;
            // Sentence onsets follow the two long pauses in the existing placeholder recording.
            times.arraySize = 3;
            times.GetArrayElementAtIndex(0).floatValue = 0;
            times.GetArrayElementAtIndex(1).floatValue = 2.85f;
            times.GetArrayElementAtIndex(2).floatValue = 5.12f;
        }
        data.ApplyModifiedPropertiesWithoutUndo();
        panel.SetActive(false);
        PlayerSettings.Android.bundleVersionCode = Mathf.Max(6, PlayerSettings.Android.bundleVersionCode);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        PrototypeConfigurationSetup.ConfigureScene();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = director.gameObject;
        Debug.Log("Inner thoughts now use a fixed MY THOUGHTS card with timed phrases.");
    }
}
