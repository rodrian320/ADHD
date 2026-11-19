using System;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ClassroomExperienceFlowSetup
{
    [MenuItem("Prototype/18 Prepare experience flow and GM panel")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play before installing.");
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        if (session == null || director == null) throw new InvalidOperationException("Open ClassroomPrototype first.");
        var canvas = session.GetComponent<Canvas>();
        if (canvas == null) throw new InvalidOperationException("The session Canvas is missing.");
        if (UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None).Length != 1)
            throw new InvalidOperationException("Expected one EventSystem.");

        var flow = director.GetComponent<ExperienceFlowController>();
        if (flow == null) flow = Undo.AddComponent<ExperienceFlowController>(director.gameObject);
        Set(flow, "session", session);
        var gm = director.GetComponent<DeveloperFlowPanel>();
        if (gm == null) gm = Undo.AddComponent<DeveloperFlowPanel>(director.gameObject);
        Set(gm, "session", session); Set(gm, "flow", flow); Set(gm, "director", director);

        Transform root = canvas.transform.Find("DeveloperPanel");
        if (root == null)
        {
            var font = canvas.GetComponentInChildren<TMP_Text>(true).font;
            root = MakeRect("DeveloperPanel", canvas.transform);
            Stretch((RectTransform)root, Vector2.zero, Vector2.one);
            root.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(.025f, .04f, .06f, 1);
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Create GM panel");
            var content = MakeRect("Content", root);
            Stretch(content, new Vector2(.045f, .045f), new Vector2(.955f, .955f));
            var title = MakeText("Title", content, "GM / DEVELOPMENT", font, 34);
            Stretch(title.rectTransform, new Vector2(0, .93f), Vector2.one);
            title.color = new Color(1, .78f, .3f);
            var status = MakeText("Status", content, "Stage: Start screen", font, 23);
            Stretch(status.rectTransform, new Vector2(0, .81f), new Vector2(1, .93f));
            var hint = MakeText("Hint", content, "P / Esc: close. Opening pauses playback. Jump buttons close this panel. Later story stages are placeholders.", font, 17);
            Stretch(hint.rectTransform, new Vector2(0, .73f), new Vector2(1, .81f));

            var left = MakeRect("Stages", content);
            Stretch(left, new Vector2(0, .11f), new Vector2(.43f, .73f));
            var stageLayout = left.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            stageLayout.spacing = 5; stageLayout.childControlWidth = stageLayout.childControlHeight = true;
            stageLayout.childForceExpandWidth = true; stageLayout.childForceExpandHeight = false;
            MakeHeader("FLOW STAGES", left, font);
            for (int i = 0; i <= (int)ExperienceFlowController.FlowStage.Completed; i++)
            {
                var stage = (ExperienceFlowController.FlowStage)i;
                string label = stage == ExperienceFlowController.FlowStage.Ready ? "Return to start" :
                    stage == ExperienceFlowController.FlowStage.Classroom ? "Start / restart classroom" : PrototypeConfigurationSetup.LoadOrCreateFlow().LabelFor(stage);
                MakeButton("Stage" + i, left, label, font, 35);
            }

            var right = MakeRect("Classroom", content);
            Stretch(right, new Vector2(.46f, .11f), new Vector2(1, .73f));
            var rightLayout = right.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            rightLayout.spacing = 7; rightLayout.childControlWidth = rightLayout.childControlHeight = true;
            rightLayout.childForceExpandWidth = true; rightLayout.childForceExpandHeight = false;
            MakeHeader("CLASSROOM CONTROLS", right, font);
            MakeButton("SkipEvent", right, "Skip event / next event", font, 35);
            MakeButton("TriggerEvent", right, "Play current event now (skip waiting)", font, 35);
            MakeButton("FinishClassroom", right, "Finish classroom > Conversation 1", font, 35);
            MakeHeader("JUMP TO EVENT", right, font);
            for (int row = 0; row < (director.EventCount + 1) / 2; row++)
            {
                var rowRect = MakeRect("Row" + row, right);
                rowRect.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 42;
                var layout = rowRect.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                layout.spacing = 7; layout.childControlWidth = layout.childControlHeight = true;
                layout.childForceExpandWidth = true; layout.childForceExpandHeight = true;
                for (int col = 0; col < 2; col++)
                {
                    int i = row * 2 + col;
                    if (i < director.EventCount) MakeButton("Event" + i, rowRect, (i + 1) + ". " + director.EventNameAt(i), font, 42);
                }
            }
            var footer = MakeRect("Footer", content);
            Stretch(footer, Vector2.zero, new Vector2(1, .08f));
            var footerLayout = footer.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            footerLayout.spacing = 12; footerLayout.childControlWidth = footerLayout.childControlHeight = true;
            footerLayout.childForceExpandWidth = footerLayout.childForceExpandHeight = true;
            MakeButton("EndSession", footer, "Stop session", font, 42);
            MakeButton("Close", footer, "Close / return", font, 42);
        }

        Set(gm, "panel", root.gameObject);
        root.GetComponent<UnityEngine.UI.Image>().color = new Color(.025f, .04f, .06f, 1);
        Set(gm, "status", root.Find("Content/Status").GetComponent<TMP_Text>());
        Set(gm, "closeButton", root.Find("Content/Footer/Close").GetComponent<UnityEngine.UI.Button>());
        Set(gm, "endSessionButton", root.Find("Content/Footer/EndSession").GetComponent<UnityEngine.UI.Button>());
        Set(gm, "skipEventButton", root.Find("Content/Classroom/SkipEvent").GetComponent<UnityEngine.UI.Button>());
        Set(gm, "triggerEventButton", root.Find("Content/Classroom/TriggerEvent").GetComponent<UnityEngine.UI.Button>());
        Set(gm, "finishClassroomButton", root.Find("Content/Classroom/FinishClassroom").GetComponent<UnityEngine.UI.Button>());
        var data = new SerializedObject(gm);
        var stages = data.FindProperty("stageButtons");
        stages.arraySize = (int)ExperienceFlowController.FlowStage.Completed + 1;
        for (int i = 0; i < stages.arraySize; i++)
            stages.GetArrayElementAtIndex(i).objectReferenceValue = root.Find("Content/Stages/Stage" + i).GetComponent<UnityEngine.UI.Button>();
        var events = data.FindProperty("eventButtons");
        events.arraySize = director.EventCount;
        for (int i = 0; i < events.arraySize; i++)
            events.GetArrayElementAtIndex(i).objectReferenceValue = root.Find("Content/Classroom/Row" + (i / 2) + "/Event" + i).GetComponent<UnityEngine.UI.Button>();
        data.ApplyModifiedProperties();
        var vr = director.GetComponent<VRClassroomUI>();
        if (vr != null) Set(vr, "developerPanel", gm);
        root.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(session.gameObject.scene);
        PrototypeConfigurationSetup.ConfigureScene();
        if (!EditorSceneManager.SaveScene(session.gameObject.scene)) throw new InvalidOperationException("Scene save failed.");
        Debug.Log("Experience flow and P-key GM panel installed. Existing event content, audio and view mode preserved.");
    }

    private static void Set(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        var data = new SerializedObject(target);
        data.FindProperty(field).objectReferenceValue = value;
        data.ApplyModifiedProperties();
    }

    private static RectTransform MakeRect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.gameObject.layer = 5;
        rect.SetParent(parent, false);
        return rect;
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static TextMeshProUGUI MakeText(string name, Transform parent, string value, TMP_FontAsset font, float size)
    {
        var text = MakeRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        text.text = value; text.font = font; text.fontSize = size;
        text.color = new Color(.93f, .96f, 1); text.raycastTarget = false;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        return text;
    }

    private static void MakeHeader(string value, Transform parent, TMP_FontAsset font)
    {
        var text = MakeText("Heading", parent, value, font, 18);
        text.color = new Color(.55f, .75f, .85f);
        text.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 24;
    }

    private static void MakeButton(string name, Transform parent, string label, TMP_FontAsset font, float height)
    {
        var rect = MakeRect(name, parent);
        var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
        image.color = Color.white;
        var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = new Color(.12f, .22f, .31f);
        colors.highlightedColor = new Color(.21f, .39f, .5f);
        colors.pressedColor = new Color(.12f, .5f, .59f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(.12f, .14f, .17f);
        button.colors = colors;
        var nav = button.navigation; nav.mode = UnityEngine.UI.Navigation.Mode.None; button.navigation = nav;
        var element = rect.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredHeight = height; element.flexibleWidth = 1;
        var text = MakeText("Label", rect, label, font, 20);
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true; text.fontSizeMin = 16; text.fontSizeMax = 20;
        Stretch(text.rectTransform, Vector2.zero, Vector2.one);
        text.rectTransform.offsetMin = new Vector2(8, 2); text.rectTransform.offsetMax = new Vector2(-8, -2);
    }
}
