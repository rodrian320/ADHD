using System;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ClassroomConversationSetup
{
    [MenuItem("Prototype/20 Prepare first conversation branches")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play before installing.");
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var perspective = UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
        if (session == null || flow == null || perspective == null) throw new InvalidOperationException("Install the teacher perspective first.");
        var canvas = session.GetComponent<Canvas>();
        var panel = canvas.transform.Find("TeacherConversationPanel") as RectTransform;
        if (panel == null) throw new InvalidOperationException("The conversation panel is missing.");
        var font = panel.GetComponentInChildren<TMP_Text>(true).font;
        var aaron = perspective.Aaron.transform;
        var visual = aaron.Find("PlaceholderVisual/UpperBodyPivot");
        if (visual == null) throw new InvalidOperationException("Aaron's placeholder pivots are missing.");
        var pose = aaron.GetComponent<AaronConversationPose>();
        if (pose == null) pose = Undo.AddComponent<AaronConversationPose>(aaron.gameObject);
        Set(pose, "session", session); Set(pose, "body", visual); Set(pose, "head", visual.Find("HeadPivot"));
        Set(pose, "leftArm", visual.Find("LeftShoulder")); Set(pose, "rightArm", visual.Find("RightShoulder"));

        const string contentPath = "Assets/Resources/ClassroomConversationOne.asset";
        var content = AssetDatabase.LoadAssetAtPath<ClassroomConversation>(contentPath);
        if (content == null)
        {
            content = ScriptableObject.CreateInstance<ClassroomConversation>();
            content.conversationId = "classroom_reentry";
            content.difficultyLabel = "Executive dysfunction / Rejection sensitivity";
            content.introduction = new[] {
                Line("Teacher", "Aaron, are you following along?", ConversationPose.Neutral),
                Line("Aaron", "I think so.", ConversationPose.Hesitant)
            };
            content.responses = new[] {
                new ConversationResponse {
                    id = "compare_with_classmates",
                    text = "Aaron, you need to pay attention. Everyone else seems to understand.",
                    consequence = new[] { Line("Aaron", "No, it's okay. I understand.", ConversationPose.Withdrawn) },
                    finalPose = ConversationPose.Withdrawn,
                    explanationTitle = "Why Aaron withdrew",
                    explanation = "Aaron was trying to follow the lesson, but competing information made the instructions hard to hold in mind. Comparing him with classmates can increase embarrassment. He says he understands to avoid more attention, while his confusion remains. A response that offers a current step can make asking for help easier.",
                    allowsProgress = false
                },
                new ConversationResponse {
                    id = "repeat_current_step",
                    text = "You may have lost track. Would it help if I repeated the current step?",
                    consequence = new[] {
                        Line("Aaron", "I heard the part about the essay, but I missed what we're supposed to do first.", ConversationPose.Relieved),
                        Line("Teacher", "Start by writing the heading and reading the first question. I can check back with you in a few minutes.", ConversationPose.Writing)
                    },
                    finalPose = ConversationPose.Writing,
                    explanationTitle = "One clear point of re-entry",
                    explanation = "The teacher checks what Aaron needs instead of assuming he chose to ignore the lesson. Repeating one current step gives him a manageable place to restart. Responding without blame reduces embarrassment and makes it easier for him to explain what he missed and stay involved in the task.",
                    allowsProgress = true
                }
            };
            AssetDatabase.CreateAsset(content, contentPath);
        }
        if (!content.Validate(out string reason)) throw new InvalidOperationException(reason);

        Stretch(panel, new Vector2(.1f, .025f), new Vector2(.9f, .38f));
        Stretch((RectTransform)panel.Find("Role"), new Vector2(.04f, .84f), new Vector2(.96f, .98f));
        Stretch((RectTransform)panel.Find("Message"), new Vector2(.04f, .31f), new Vector2(.96f, .83f));
        panel.Find("Role").GetComponent<TMP_Text>().fontSize = 26;
        panel.Find("Message").GetComponent<TMP_Text>().fontSize = 24;
        panel.Find("Message").GetComponent<TMP_Text>().textWrappingMode = TextWrappingModes.Normal;
        Stretch((RectTransform)panel.Find("Buttons"), new Vector2(.04f, .035f), new Vector2(.96f, .18f));
        var choiceRoot = panel.Find("Choices");
        if (choiceRoot == null)
        {
            choiceRoot = Rect("Choices", panel);
            Stretch((RectTransform)choiceRoot, new Vector2(.04f, .24f), new Vector2(.96f, .81f));
            var layout = choiceRoot.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            layout.spacing = 16; layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;
            for (int i = 0; i < 2; i++) Button("Response" + i, choiceRoot, content.responses[i].text, font, 24);
        }
        foreach (var text in choiceRoot.GetComponentsInChildren<TMP_Text>(true)) text.textWrappingMode = TextWrappingModes.Normal;
        var difficulty = panel.Find("Difficulty");
        if (difficulty == null)
        {
            difficulty = Rect("Difficulty", panel);
            var text = difficulty.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font; text.fontSize = 18; text.color = new Color(.72f, .83f, .9f);
            text.raycastTarget = false; text.alignment = TextAlignmentOptions.MidlineLeft;
        }
        Stretch((RectTransform)difficulty, new Vector2(.04f, .19f), new Vector2(.96f, .30f));
        var dimmer = canvas.transform.Find("ConversationDimmer");
        if (dimmer == null)
        {
            dimmer = Rect("ConversationDimmer", canvas.transform);
            Stretch((RectTransform)dimmer, Vector2.zero, Vector2.one);
            var image = dimmer.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = new Color(0, 0, 0, .18f); image.raycastTarget = false;
            dimmer.SetSiblingIndex(panel.GetSiblingIndex());
        }

        var controller = flow.GetComponent<ClassroomConversationController>();
        if (controller == null) controller = Undo.AddComponent<ClassroomConversationController>(flow.gameObject);
        var teacherVoice = Voice("ConversationTeacherVoice", flow.transform, false);
        var aaronVoice = Voice("ConversationAaronVoice", visual.Find("HeadPivot"), true);
        Set(controller, "session", session); Set(controller, "aaronPose", pose);
        Set(controller, "teacherVoice", teacherVoice); Set(controller, "aaronVoice", aaronVoice);
        Set(controller, "panel", panel.gameObject); Set(controller, "choices", choiceRoot.gameObject); Set(controller, "dimmer", dimmer.gameObject);
        Set(controller, "heading", panel.Find("Role").GetComponent<TMP_Text>());
        Set(controller, "message", panel.Find("Message").GetComponent<TMP_Text>());
        Set(controller, "difficulty", difficulty.GetComponent<TMP_Text>());
        var next = panel.Find("Buttons/Continue").GetComponent<UnityEngine.UI.Button>();
        Set(controller, "nextButton", next); Set(controller, "nextLabel", next.GetComponentInChildren<TMP_Text>());
        var data = new SerializedObject(controller);
        var buttons = data.FindProperty("responseButtons"); buttons.arraySize = 2;
        for (int i = 0; i < 2; i++) buttons.GetArrayElementAtIndex(i).objectReferenceValue = choiceRoot.Find("Response" + i).GetComponent<UnityEngine.UI.Button>();
        data.ApplyModifiedProperties();
        Set(flow, "conversationController", controller);
        var definition = PrototypeConfigurationSetup.LoadOrCreateFlow();
        definition.Get(ExperienceFlowController.FlowStage.DialogueOne).conversation = content;
        EditorUtility.SetDirty(definition);

        var gm = flow.GetComponent<DeveloperFlowPanel>();
        var stageRoot = canvas.transform.Find("DeveloperPanel/Content/Stages");
        var tools = stageRoot.Find("DialogueTools");
        if (tools == null)
        {
            tools = Rect("DialogueTools", stageRoot);
            tools.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 35;
            var layout = tools.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            layout.spacing = 7; layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;
            Button("NextLine", tools, "Next dialogue line", font, 18);
            Button("Replay", tools, "Replay dialogue", font, 18);
        }
        Set(gm, "conversation", controller);
        foreach (var text in tools.GetComponentsInChildren<TMP_Text>(true))
        {
            text.rectTransform.offsetMin = new Vector2(8, 2);
            text.rectTransform.offsetMax = new Vector2(-8, -2);
        }
        Set(gm, "nextDialogueButton", tools.Find("NextLine").GetComponent<UnityEngine.UI.Button>());
        Set(gm, "replayDialogueButton", tools.Find("Replay").GetComponent<UnityEngine.UI.Button>());
        panel.gameObject.SetActive(false); choiceRoot.gameObject.SetActive(false);
        difficulty.gameObject.SetActive(false); dimmer.gameObject.SetActive(false);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(session.gameObject.scene);
        PrototypeConfigurationSetup.ConfigureScene();
        if (!EditorSceneManager.SaveScene(session.gameObject.scene)) throw new InvalidOperationException("Scene save failed.");
        Debug.Log("First conversation branches, consequences, explanation and local replay installed. Existing recordings and event sequence preserved.");
    }

    private static ConversationLine Line(string speaker, string text, ConversationPose pose) => new ConversationLine {
        speaker = speaker, role = speaker == "Teacher" ? ConversationSpeaker.Teacher : ConversationSpeaker.Aaron, text = text, pose = pose };
    private static void Set(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        var data = new SerializedObject(target); data.FindProperty(field).objectReferenceValue = value; data.ApplyModifiedProperties();
    }
    private static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform)); Undo.RegisterCreatedObjectUndo(go, "Create conversation interface");
        go.layer = 5; go.transform.SetParent(parent, false); return (RectTransform)go.transform;
    }
    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    private static void Button(string name, Transform parent, string label, TMP_FontAsset font, float size)
        => PrototypeUIAuthoring.CreateButton(name, parent, label, font, size);
    private static AudioSource Voice(string name, Transform parent, bool spatial)
    {
        var existing = parent.Find(name);
        if (existing != null) return existing.GetComponent<AudioSource>();
        var go = new GameObject(name, typeof(AudioSource)); Undo.RegisterCreatedObjectUndo(go, "Create conversation voice source");
        go.transform.SetParent(parent, false);
        var voice = go.GetComponent<AudioSource>(); voice.playOnAwake = voice.loop = false;
        voice.spatialBlend = spatial ? 1 : 0; voice.volume = .9f;
        voice.minDistance = 1; voice.maxDistance = 8;
        voice.rolloffMode = AudioRolloffMode.Linear;
        return voice;
    }
}
