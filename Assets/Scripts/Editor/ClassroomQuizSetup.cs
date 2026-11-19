using System;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ClassroomQuizSetup
{
    [MenuItem("Prototype/21 Prepare first learning quiz")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play before installing.");
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        if (flow == null || session == null || mode == null) throw new InvalidOperationException("Install the experience flow first.");
        var canvas = session.GetComponent<Canvas>();
        var conversationPanel = canvas.transform.Find("TeacherConversationPanel");
        var gmTools = canvas.transform.Find("DeveloperPanel/Content/Stages/DialogueTools");
        if (conversationPanel == null || gmTools == null) throw new InvalidOperationException("Install the first conversation first.");
        var font = conversationPanel.GetComponentInChildren<TMP_Text>(true).font;
        const string path = "Assets/Resources/ClassroomQuizOne.asset";
        var content = AssetDatabase.LoadAssetAtPath<ClassroomQuiz>(path);
        if (content == null)
        {
            content = ScriptableObject.CreateInstance<ClassroomQuiz>();
            content.questions = new[] {
                new QuizQuestion {
                    id = "hiding_confusion", prompt = "Why did Aaron say that he understood even though he was still confused?",
                    answers = new[] {
                        Answer("no_longer_cared", "He no longer cared about the assignment.", false,
                            "Aaron was still trying to follow the lesson. In this scene, saying he understood helped him avoid more attention while feeling embarrassed."),
                        Answer("avoid_attention", "He felt embarrassed and wanted to avoid more attention.", true,
                            "Aaron was still confused, but the teacher's response made admitting that feel embarrassing. Saying he understood allowed him to avoid further attention."),
                        Answer("remembered_all", "He remembered all the instructions.", false,
                            "Aaron had missed information and was still confused. His answer concealed that confusion because admitting it felt embarrassing."),
                        Answer("leave_classroom", "He wanted to leave the classroom.", false,
                            "This scene shows Aaron trying to avoid further attention, rather than trying to leave. He still needed help returning to the instructions.")
                    }
                },
                new QuizQuestion {
                    id = "holding_instructions", prompt = "Which ADHD-related difficulty made it harder for Aaron to hold and return to the instructions?",
                    answers = new[] {
                        Answer("time_blindness", "Time blindness", false,
                            "Time blindness relates to judging or tracking time. Here the question is about holding instructions in mind and returning after an interruption: executive functioning."),
                        Answer("executive_dysfunction", "Executive dysfunction", true,
                            "Executive functioning includes skills such as working memory and managing attention. Difficulties with these skills can make it harder to hold instructions in mind and return after an interruption."),
                        Answer("physical_tiredness", "Physical tiredness", false,
                            "The scene does not establish tiredness as the cause. It shows difficulty holding instructions in mind and returning after an interruption, which involves executive functioning."),
                        Answer("lack_of_interest", "Lack of interest", false,
                            "Aaron repeatedly tried to return to the lesson. Difficulty holding and returning to instructions does not by itself show a lack of interest.")
                    }
                },
                new QuizQuestion {
                    id = "current_step", prompt = "Why was offering Aaron one current step more supportive?",
                    answers = new[] {
                        Answer("completed_for_him", "It completed the assignment for him.", false,
                            "Aaron still did the work himself. The teacher helped him identify a manageable place to restart."),
                        Answer("clear_reentry", "It gave him a clear place to return without blaming him.", true,
                            "The response gave Aaron one manageable point of re-entry while reducing embarrassment and blame. He could begin the current step and ask for further help."),
                        Answer("ignore_lesson", "It allowed him to ignore the rest of the lesson.", false,
                            "The aim was to help Aaron return to the task. A clear current step reconnects him with the lesson rather than asking him to ignore it."),
                        Answer("no_responsibility", "It removed all responsibility from him.", false,
                            "Aaron remained responsible for doing the work. The teacher offered structure and a check-in so that he could get started.")
                    }
                }
            };
            AssetDatabase.CreateAsset(content, path);
        }
        if (!content.Validate(out string reason)) throw new InvalidOperationException(reason);
        var panel = canvas.transform.Find("LearningQuizPanel");
        if (panel == null)
        {
            panel = Rect("LearningQuizPanel", canvas.transform);
            Stretch((RectTransform)panel, Vector2.zero, Vector2.one);
            Image(panel, new Color(0, 0, 0, .18f), false);
            panel.SetSiblingIndex(canvas.transform.Find("DeveloperPanel").GetSiblingIndex());
            var card = Rect("Card", panel);
            Stretch(card, new Vector2(.08f, .08f), new Vector2(.92f, .92f));
            Image(card, new Color(.045f, .09f, .115f, .98f), true);
            Text("Progress", card, font, 24, new Vector2(.05f, .88f), new Vector2(.95f, .97f));
            Text("Question", card, font, 30, new Vector2(.05f, .70f), new Vector2(.95f, .88f));
            var answers = Rect("Answers", card);
            Stretch(answers, new Vector2(.05f, .20f), new Vector2(.95f, .68f));
            var layout = answers.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.spacing = 10; layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;
            for (int i = 0; i < 4; i++) Button("Answer" + i, answers, "Answer " + (i + 1), font);
            var feedback = Rect("Feedback", card);
            Stretch(feedback, new Vector2(.05f, .20f), new Vector2(.95f, .68f));
            Text("Heading", feedback, font, 28, new Vector2(0, .79f), Vector2.one);
            Text("Text", feedback, font, 25, Vector2.zero, new Vector2(1, .78f));
            var buttons = Rect("Buttons", card);
            Stretch(buttons, new Vector2(.05f, .045f), new Vector2(.95f, .15f));
            var row = buttons.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            row.spacing = 12; row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = true;
            Button("Recenter", buttons, "Recenter view", font);
            Button("Pause", buttons, "Pause / stop", font);
            Button("Continue", buttons, "Next question", font);
        }
        var root = panel.Find("Card");
        root.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
        var controller = flow.GetComponent<LearningQuizController>();
        if (controller == null) controller = Undo.AddComponent<LearningQuizController>(flow.gameObject);
        Set(controller, "session", session); Set(controller, "view", mode);
        var definition = PrototypeConfigurationSetup.LoadOrCreateFlow();
        definition.Get(ExperienceFlowController.FlowStage.QuizOne).quiz = content; EditorUtility.SetDirty(definition);
        Set(controller, "panel", panel.gameObject); Set(controller, "answers", root.Find("Answers").gameObject);
        Set(controller, "feedback", root.Find("Feedback").gameObject);
        Set(controller, "progress", root.Find("Progress").GetComponent<TMP_Text>());
        Set(controller, "question", root.Find("Question").GetComponent<TMP_Text>());
        Set(controller, "feedbackHeading", root.Find("Feedback/Heading").GetComponent<TMP_Text>());
        Set(controller, "feedbackText", root.Find("Feedback/Text").GetComponent<TMP_Text>());
        Set(controller, "nextButton", root.Find("Buttons/Continue").GetComponent<UnityEngine.UI.Button>());
        Set(controller, "nextLabel", root.Find("Buttons/Continue").GetComponentInChildren<TMP_Text>(true));
        Set(controller, "pauseButton", root.Find("Buttons/Pause").GetComponent<UnityEngine.UI.Button>());
        Set(controller, "recenterButton", root.Find("Buttons/Recenter").GetComponent<UnityEngine.UI.Button>());
        var data = new SerializedObject(controller);
        var buttonsProperty = data.FindProperty("answerButtons"); buttonsProperty.arraySize = 4;
        for (int i = 0; i < 4; i++) buttonsProperty.GetArrayElementAtIndex(i).objectReferenceValue = root.Find("Answers/Answer" + i).GetComponent<UnityEngine.UI.Button>();
        data.ApplyModifiedProperties();
        Set(flow, "quizOne", controller);
        Set(UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>(), "quizPanel", panel.gameObject);
        var gm = flow.GetComponent<DeveloperFlowPanel>();
        var skip = gmTools.Find("SkipQuizQuestion");
        if (skip == null) skip = Button("SkipQuizQuestion", gmTools, "Skip question", font).transform;
        var skipText = skip.GetComponentInChildren<TMP_Text>(true); skipText.fontSize = 18; skipText.text = "Skip question";
        skipText.rectTransform.offsetMin = new Vector2(8, 2); skipText.rectTransform.offsetMax = new Vector2(-8, -2);
        Set(gm, "quiz", controller); Set(gm, "skipQuizButton", skip.GetComponent<UnityEngine.UI.Button>());
        panel.gameObject.SetActive(false);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(session.gameObject.scene);
        PrototypeConfigurationSetup.ConfigureScene();
        if (!EditorSceneManager.SaveScene(session.gameObject.scene)) throw new InvalidOperationException("Scene save failed.");
        Debug.Log("First learning quiz installed: editable questions, feedback, per-question retries and development skip.");
    }
    private static QuizAnswer Answer(string id, string text, bool correct, string feedback) => new QuizAnswer { id = id, text = text, correct = correct, feedback = feedback };
    private static void Set(UnityEngine.Object target, string field, UnityEngine.Object value)
    { var data = new SerializedObject(target); data.FindProperty(field).objectReferenceValue = value; data.ApplyModifiedProperties(); }
    private static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform)); Undo.RegisterCreatedObjectUndo(go, "Create learning quiz interface");
        go.layer = 5; go.transform.SetParent(parent, false); return (RectTransform)go.transform;
    }
    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    private static void Image(Transform target, Color color, bool raycast)
    { var image = target.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = color; image.raycastTarget = raycast; }
    private static TMP_Text Text(string name, Transform parent, TMP_FontAsset font, float size, Vector2 min, Vector2 max)
    {
        var rect = Rect(name, parent); Stretch(rect, min, max);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font; text.fontSize = size; text.color = Color.white;
        text.textWrappingMode = TextWrappingModes.Normal; text.raycastTarget = false;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        return text;
    }
    private static UnityEngine.UI.Button Button(string name, Transform parent, string label, TMP_FontAsset font)
    {
        var button = PrototypeUIAuthoring.CreateButton(name, parent, label, font, 24);
        button.GetComponent<UnityEngine.UI.LayoutElement>().flexibleHeight = 1;
        return button;
    }
}
