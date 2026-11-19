using System;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ClassroomTeacherPerspectiveSetup
{
    [MenuItem("Prototype/19 Prepare teacher perspective and Aaron")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play before installing.");
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var view = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var studentSeat = GameObject.Find("VRSeatAnchor")?.transform;
        var people = GameObject.Find("PlaceholderArt/People")?.transform;
        var source = people != null ? people.Find("FocusedStudent/PlaceholderVisual") : null;
        if (session == null || flow == null || view == null || studentSeat == null || source == null)
            throw new InvalidOperationException("Open the classroom scene with experience flow installed.");

        var seats = GameObject.Find("ExperienceSeats")?.transform;
        if (seats == null) seats = MakeTransform("ExperienceSeats", null);
        var teacherSeat = seats.Find("TeacherConversationSeat");
        if (teacherSeat == null)
        {
            teacherSeat = MakeTransform("TeacherConversationSeat", seats);
            teacherSeat.position = new Vector3(1.15f, studentSeat.position.y, .8f);
            teacherSeat.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(studentSeat.position - teacherSeat.position, Vector3.up), Vector3.up);
        }

        var aaron = people.Find("AaronPlaceholder");
        if (aaron == null)
        {
            aaron = MakeTransform("AaronPlaceholder", people);
            aaron.position = new Vector3(studentSeat.position.x, 0, studentSeat.position.z);
            aaron.rotation = Quaternion.Euler(0, 180, 0);
            var visual = UnityEngine.Object.Instantiate(source.gameObject, aaron, false);
            visual.name = "PlaceholderVisual";
            Undo.RegisterCreatedObjectUndo(visual, "Create Aaron placeholder");
            foreach (var motion in visual.GetComponentsInChildren<PlaceholderCharacterMotion>(true)) Undo.DestroyObjectImmediate(motion);
            var navy = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Prototype/Materials/StudentNavy.mat");
            foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true))
                if (renderer.name == "Torso" || renderer.name == "Arm") renderer.sharedMaterial = navy;
            var label = new GameObject("Name", typeof(TextMeshPro)).GetComponent<TextMeshPro>();
            label.transform.SetParent(aaron, false);
            label.transform.position = aaron.position + Vector3.up * 1.68f;
            label.transform.rotation = Quaternion.LookRotation(label.transform.position - teacherSeat.position, Vector3.up);
            label.text = "AARON";
            label.font = TMP_Settings.defaultFontAsset;
            label.fontSharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Prototype/Materials/BoardTextVR.mat");
            label.fontSize = 4;
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(1.1f, .22f);
            label.color = new Color(1, .86f, .5f);
        }
        var aaronLabel = aaron.Find("Name").GetComponent<TextMeshPro>();
        aaronLabel.fontSize = 1.25f;
        aaronLabel.textWrappingMode = TextWrappingModes.NoWrap;
        aaronLabel.rectTransform.sizeDelta = new Vector2(1, .18f);
        aaron.gameObject.SetActive(false);

        var perspective = view.GetComponent<ClassroomPerspectiveController>();
        if (perspective == null) perspective = Undo.AddComponent<ClassroomPerspectiveController>(view.gameObject);
        Set(perspective, "session", session); Set(perspective, "view", view);
        Set(perspective, "studentSeat", studentSeat); Set(perspective, "teacherSeat", teacherSeat);
        Set(perspective, "aaron", aaron.gameObject);
        Set(perspective, "teacherVisual", people.Find("Teacher/PlaceholderVisual").gameObject);
        Set(perspective, "fadeMaterial", AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Prototype/Materials/VRPanel.mat"));
        Set(session, "perspective", perspective); Set(flow, "perspective", perspective);

        var canvas = session.GetComponent<Canvas>();
        var panel = canvas.transform.Find("TeacherConversationPanel");
        if (panel == null)
        {
            var font = canvas.GetComponentInChildren<TMP_Text>(true).font;
            var rect = MakeRect("TeacherConversationPanel", canvas.transform);
            panel = rect;
            Stretch(rect, new Vector2(.13f, .025f), new Vector2(.87f, .27f));
            rect.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(.035f, .065f, .09f, .96f);
            var title = MakeText("Role", rect, "YOU ARE THE TEACHER", font, 28);
            title.color = new Color(1, .84f, .48f);
            Stretch(title.rectTransform, new Vector2(.04f, .64f), new Vector2(.96f, .95f));
            var message = MakeText("Message", rect, "Aaron is sitting across from you.", font, 24);
            Stretch(message.rectTransform, new Vector2(.04f, .35f), new Vector2(.96f, .64f));
            var buttons = MakeRect("Buttons", rect);
            Stretch(buttons, new Vector2(.04f, .06f), new Vector2(.96f, .31f));
            var layout = buttons.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            layout.spacing = 12; layout.childControlHeight = layout.childControlWidth = true;
            layout.childForceExpandHeight = layout.childForceExpandWidth = true;
            MakeButton("Recenter", buttons, "Recenter view", font);
            MakeButton("Pause", buttons, "Pause / stop", font);
            MakeButton("Continue", buttons, "Continue", font);
        }
        panel.gameObject.SetActive(false);
        Set(session, "conversationPanel", panel.gameObject);
        Set(session, "conversationContinue", panel.Find("Buttons/Continue").GetComponent<UnityEngine.UI.Button>());
        Set(session, "conversationPause", panel.Find("Buttons/Pause").GetComponent<UnityEngine.UI.Button>());
        Set(session, "conversationRecenter", panel.Find("Buttons/Recenter").GetComponent<UnityEngine.UI.Button>());
        var vr = view.GetComponent<VRClassroomUI>();
        if (vr != null) Set(vr, "conversationPanel", panel.gameObject);
        EditorSceneManager.MarkSceneDirty(session.gameObject.scene);
        PrototypeConfigurationSetup.ConfigureScene();
        if (!EditorSceneManager.SaveScene(session.gameObject.scene)) throw new InvalidOperationException("Scene save failed.");
        Debug.Log("Teacher seat, Aaron placeholder and faded perspective transitions are installed.");
    }

    private static void Set(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        var data = new SerializedObject(target); data.FindProperty(field).objectReferenceValue = value; data.ApplyModifiedProperties();
    }
    private static Transform MakeTransform(string name, Transform parent)
    {
        var go = new GameObject(name); Undo.RegisterCreatedObjectUndo(go, "Create teacher perspective");
        go.transform.SetParent(parent, false); return go.transform;
    }
    private static RectTransform MakeRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform)); Undo.RegisterCreatedObjectUndo(go, "Create conversation panel");
        go.layer = 5; go.transform.SetParent(parent, false); return (RectTransform)go.transform;
    }
    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    private static TextMeshProUGUI MakeText(string name, Transform parent, string value, TMP_FontAsset font, float size)
    {
        var text = MakeRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        text.text = value; text.font = font; text.fontSize = size; text.color = Color.white;
        text.alignment = TextAlignmentOptions.MidlineLeft; text.raycastTarget = false;
        return text;
    }
    private static void MakeButton(string name, Transform parent, string label, TMP_FontAsset font)
    {
        var rect = MakeRect(name, parent);
        var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = Color.white;
        var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = new Color(.13f, .3f, .36f);
        colors.highlightedColor = new Color(.23f, .48f, .55f);
        colors.pressedColor = new Color(.16f, .39f, .46f); colors.selectedColor = colors.highlightedColor;
        button.colors = colors;
        rect.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1;
        var text = MakeText("Label", rect, label, font, 21); text.alignment = TextAlignmentOptions.Center;
        Stretch(text.rectTransform, Vector2.zero, Vector2.one);
        text.rectTransform.offsetMin = new Vector2(6, 3); text.rectTransform.offsetMax = new Vector2(-6, -3);
    }
}
