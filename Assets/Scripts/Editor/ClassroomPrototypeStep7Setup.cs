using System;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ClassroomPrototypeStep7Setup
{
    [MenuItem("Prototype/07 Reveal the student's perspective")]
    public static void Install()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ClassroomPrototypeBuilder.ScenePath)
            throw new InvalidOperationException("Open ClassroomPrototype in Edit mode first.");
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var opening = UnityEngine.Object.FindFirstObjectByType<ClassroomOpeningSequence>();
        if (session == null || opening == null)
            throw new InvalidOperationException("Install the contextual opening first.");
        var sessionData = new SerializedObject(session);
        if (sessionData.FindProperty("arrivalHint").objectReferenceValue != null)
        {
            Selection.activeGameObject = opening.gameObject;
            return;
        }
        var panel = sessionData.FindProperty("sessionPanel").objectReferenceValue as GameObject;
        var hud = sessionData.FindProperty("hud").objectReferenceValue as GameObject;
        var look = sessionData.FindProperty("look").objectReferenceValue as ClassroomViewController;
        var referenceText = sessionData.FindProperty("inputHint").objectReferenceValue as TMP_Text;
        var desk = GameObject.Find("PlaceholderArt/Furniture/Desk_0_1");
        if (panel == null || hud == null || look == null || referenceText == null || desk == null)
            throw new InvalidOperationException("The classroom UI or student's desk is missing.");

        var panelGroup = panel.GetComponent<CanvasGroup>();
        if (panelGroup == null) panelGroup = Undo.AddComponent<CanvasGroup>(panel);
        panelGroup.alpha = 1;
        sessionData.FindProperty("sessionPanelGroup").objectReferenceValue = panelGroup;

        var hintObject = new GameObject("ArrivalHint", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(CanvasGroup));
        Undo.RegisterCreatedObjectUndo(hintObject, "Add student arrival hint");
        hintObject.transform.SetParent(hud.transform, false);
        var rect = hintObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.18f, 0.7f);
        rect.anchorMax = new Vector2(0.82f, 0.7f);
        rect.sizeDelta = new Vector2(0, 78);
        var image = hintObject.GetComponent<UnityEngine.UI.Image>();
        image.color = new Color(0.08f, 0.16f, 0.18f, 0.94f);
        image.raycastTarget = false;
        var hintGroup = hintObject.GetComponent<CanvasGroup>();
        hintGroup.alpha = 0;
        hintGroup.interactable = hintGroup.blocksRaycasts = false;
        var textObject = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(hintObject.transform, false);
        var text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = referenceText.font;
        text.text = "You're sitting in class.\nTry to follow your teacher.";
        text.fontSize = 26;
        text.enableAutoSizing = true;
        text.fontSizeMin = 20;
        text.fontSizeMax = 26;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.97f, 0.96f, 0.91f);
        text.raycastTarget = false;
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = new Vector2(20, 8);
        text.rectTransform.offsetMax = new Vector2(-20, -8);
        sessionData.FindProperty("arrivalHint").objectReferenceValue = hintGroup;
        sessionData.ApplyModifiedProperties();

        var openingData = new SerializedObject(opening);
        openingData.FindProperty("look").objectReferenceValue = look;
        openingData.FindProperty("blackHoldSeconds").floatValue = 0.3f;
        openingData.FindProperty("revealSeconds").floatValue = 0.8f;
        openingData.FindProperty("lookUpSeconds").floatValue = 0.6f;
        openingData.FindProperty("initialDownwardPitch").floatValue = 8;
        openingData.ApplyModifiedProperties();

        if (desk.transform.Find("Pencil") == null)
        {
            var pencil = new GameObject("Pencil");
            Undo.RegisterCreatedObjectUndo(pencil, "Add placeholder pencil");
            pencil.transform.SetParent(desk.transform, false);
            pencil.transform.localPosition = new Vector3(0.24f, 0.845f, -0.04f);
            pencil.transform.localRotation = Quaternion.Euler(0, 45, 0);
            PencilPart(pencil.transform, "Wood", Vector3.zero, new Vector3(0.014f, 0.014f, 0.20f), "Teacher");
            PencilPart(pencil.transform, "Graphite", new Vector3(0, 0, 0.107f), new Vector3(0.007f, 0.007f, 0.014f), "Dark");
        }
        PlayerSettings.Android.bundleVersionCode = Mathf.Max(7, PlayerSettings.Android.bundleVersionCode);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        PrototypeConfigurationSetup.ConfigureScene();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = opening.gameObject;
        Debug.Log("Student arrival installed: greeting > black hold > desk reveal > gentle look-up > free look.");
    }

    private static void PencilPart(Transform parent, string name, Vector3 position, Vector3 scale, string material)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Prototype/Materials/" + material + ".mat");
        UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
    }
}
