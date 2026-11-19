using System;
using System.Linq;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// TEMPORARY prototype authoring seeds. Participant content is read from the generated assets.
public static class ClassroomEndingSetup
{
    [MenuItem("Prototype/24 Prepare quiz two reflection and ending")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play before installing.");
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var canvas = session.GetComponent<Canvas>();
        var source = canvas.transform.Find("LearningQuizPanel");
        if (source == null) throw new InvalidOperationException("Install the first learning quiz first.");
        var quiz = Quiz(); var reflection = Reflection(); var ending = Ending();
        if (!quiz.Validate(out string reason) || !reflection.Validate(out reason) || !ending.Validate(out reason)) throw new InvalidOperationException(reason);
        var panel = canvas.transform.Find("ReflectionPanel");
        if (panel == null)
        {
            panel = UnityEngine.Object.Instantiate(source.gameObject, canvas.transform, false).transform;
            panel.name = "ReflectionPanel"; Undo.RegisterCreatedObjectUndo(panel.gameObject, "Create reflection interface");
            UnityEngine.Object.DestroyImmediate(panel.Find("Card/Feedback").gameObject);
            var font = panel.GetComponentInChildren<TMP_Text>(true).font;
            var options = panel.Find("Card/Answers");
            int count = reflection.questions.Max(q => q.options.Length);
            for (int i = options.childCount; i < count; i++)
            {
                var button = PrototypeUIAuthoring.CreateButton("Answer" + i, options, string.Empty, font, 24);
                button.GetComponent<UnityEngine.UI.LayoutElement>().flexibleHeight = 1;
            }
            Text("Instruction", panel.Find("Card"), font, 18, new Vector2(.05f, .155f), new Vector2(.95f, .20f));
            var skip = PrototypeUIAuthoring.CreateButton("Skip", panel.Find("Card/Buttons"), reflection.skipLabel, font, 22);
            skip.transform.SetSiblingIndex(2);
            foreach (var label in panel.Find("Card/Buttons").GetComponentsInChildren<TMP_Text>(true)) label.fontSize = 22;
        }
        var completion = canvas.transform.Find("CompletionPanel");
        if (completion == null)
        {
            completion = UnityEngine.Object.Instantiate(source.gameObject, canvas.transform, false).transform;
            completion.name = "CompletionPanel"; Undo.RegisterCreatedObjectUndo(completion.gameObject, "Create completion interface");
            UnityEngine.Object.DestroyImmediate(completion.Find("Card/Answers").gameObject);
            UnityEngine.Object.DestroyImmediate(completion.Find("Card/Feedback").gameObject);
            UnityEngine.Object.DestroyImmediate(completion.Find("Card/Buttons").gameObject);
            var card = completion.Find("Card"); var font = card.GetComponentInChildren<TMP_Text>(true).font;
            Stretch((RectTransform)card.Find("Question"), new Vector2(.05f, .70f), new Vector2(.95f, .88f));
            card.Find("Question").GetComponent<TMP_Text>().fontSize = 32;
            Text("Message", card, font, 26, new Vector2(.05f, .20f), new Vector2(.95f, .70f));
            var buttons = new GameObject("Buttons", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup)).GetComponent<RectTransform>();
            buttons.gameObject.layer = 5; buttons.SetParent(card, false); Stretch(buttons, new Vector2(.05f, .045f), new Vector2(.95f, .15f));
            var layout = buttons.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>(); layout.spacing = 12;
            layout.childControlWidth = layout.childControlHeight = layout.childForceExpandWidth = layout.childForceExpandHeight = true;
            foreach (var name in new[] { "End", "Review", "Restart", "Back", "Next" }) PrototypeUIAuthoring.CreateButton(name, buttons, string.Empty, font, 24);
        }
        var controller = flow.GetComponent<ExperienceEndingController>();
        if (controller == null) controller = Undo.AddComponent<ExperienceEndingController>(flow.gameObject);
        Set(controller, "session", session); Set(controller, "flow", flow); Set(controller, "view", UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>());
        Set(controller, "ending", ending); Set(controller, "reflectionPanel", panel.gameObject); Set(controller, "completionPanel", completion.gameObject);
        Set(controller, "progress", panel.Find("Card/Progress").GetComponent<TMP_Text>());
        Set(controller, "question", panel.Find("Card/Question").GetComponent<TMP_Text>());
        Set(controller, "instruction", panel.Find("Card/Instruction").GetComponent<TMP_Text>());
        SetButton(controller, "nextButton", "nextLabel", panel.Find("Card/Buttons/Continue"));
        SetButton(controller, "skipButton", "skipLabel", panel.Find("Card/Buttons/Skip"));
        Set(controller, "pauseButton", panel.Find("Card/Buttons/Pause").GetComponent<UnityEngine.UI.Button>());
        Set(controller, "recenterButton", panel.Find("Card/Buttons/Recenter").GetComponent<UnityEngine.UI.Button>());
        var data = new SerializedObject(controller); var answers = data.FindProperty("answerButtons");
        var answerRoot = panel.Find("Card/Answers"); answers.arraySize = answerRoot.childCount;
        for (int i = 0; i < answers.arraySize; i++) answers.GetArrayElementAtIndex(i).objectReferenceValue = answerRoot.GetChild(i).GetComponent<UnityEngine.UI.Button>();
        data.ApplyModifiedProperties();
        Set(controller, "completionProgress", completion.Find("Card/Progress").GetComponent<TMP_Text>());
        Set(controller, "completionTitle", completion.Find("Card/Question").GetComponent<TMP_Text>());
        Set(controller, "completionMessage", completion.Find("Card/Message").GetComponent<TMP_Text>());
        SetButton(controller, "endButton", "endLabel", completion.Find("Card/Buttons/End"));
        SetButton(controller, "reviewButton", "reviewLabel", completion.Find("Card/Buttons/Review"));
        SetButton(controller, "restartButton", "restartLabel", completion.Find("Card/Buttons/Restart"));
        SetButton(controller, "backButton", "backLabel", completion.Find("Card/Buttons/Back"));
        SetButton(controller, "reviewNextButton", "reviewNextLabel", completion.Find("Card/Buttons/Next"));
        Set(flow, "ending", controller); Set(UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>(), "ending", controller);
        var definition = flow.Definition;
        var quizStep = definition.Get(ExperienceFlowController.FlowStage.QuizTwo);
        quizStep.kind = FlowStepKind.Quiz; quizStep.quiz = quiz; quizStep.meetingContext = true; quizStep.body = string.Empty; quizStep.heading = quiz.title;
        var reflectionStep = definition.Get(ExperienceFlowController.FlowStage.Reflection);
        reflectionStep.kind = FlowStepKind.Reflection; reflectionStep.reflection = reflection; reflectionStep.meetingContext = true;
        reflectionStep.body = string.Empty; reflectionStep.heading = reflection.title;
        EditorUtility.SetDirty(definition);
        panel.gameObject.SetActive(false); completion.gameObject.SetActive(false);
        PrototypeConfigurationSetup.ConfigureScene();
        if (!definition.Validate(out reason)) throw new InvalidOperationException(reason);
        PrototypeConfigurationSetup.ValidateSceneReferences();
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(session.gameObject.scene);
        if (!EditorSceneManager.SaveScene(session.gameObject.scene)) throw new InvalidOperationException("Scene save failed.");
    }
    private static ClassroomQuiz Quiz()
    {
        const string path = "Assets/Resources/ClassroomQuizTwo.asset";
        var asset = AssetDatabase.LoadAssetAtPath<ClassroomQuiz>(path); if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<ClassroomQuiz>(); asset.quizId = "missing_assignment_understanding"; asset.title = "Learning check 2";
        asset.questions = new[] {
            Q("starting_barrier", "Why was telling Aaron to manage his time better not enough to help him?",
                A("importance", "Aaron did not know that the assignment was important.", false, "Aaron already knew it mattered. He needed help identifying a manageable starting point."),
                A("starting_and_organizing", "The advice did not address his difficulty beginning and organizing the task.", true, "Aaron already understood that the assignment mattered. He needed help identifying a manageable starting point."),
                A("longer_deadline", "Aaron needed a longer deadline for every assignment.", false, "A different deadline alone would not identify the barrier shown here: getting started and organizing the work."),
                A("teacher_does_work", "The teacher needed to complete the first question for him.", false, "Aaron could do the work. Choosing a first step together offered structure without doing it for him.")),
            Q("missing_assignment_difficulties", "Which difficulties contributed most directly to the missing assignment?",
                A("task_and_time", "Task paralysis and time blindness", true, "Starting felt overwhelming, while judging how much time had passed or remained was difficult."),
                A("hearing_and_tiredness", "Hearing loss and physical tiredness", false, "The scene does not establish these as causes. It shows difficulty beginning and tracking time."),
                A("defiance", "Lack of interest and defiance", false, "Aaron wanted to do the work. Avoidance alone did not show a lack of concern or deliberate defiance."),
                A("reading_and_attendance", "Reading difficulty and poor attendance", false, "The scene does not establish these as causes. Aaron described getting stuck before beginning and losing track of time.")),
            Q("first_step_effect", "What did choosing one first step help Aaron do?",
                A("avoid", "Avoid the assignment", false, "The chosen step gave Aaron a place to begin the assignment rather than avoid it."),
                A("begin", "Begin without organizing the entire task at once", true, "Choosing one step reduced the number of decisions Aaron needed to manage before beginning."),
                A("teacher_responsibility", "Make the teacher responsible for the work", false, "Aaron still did the work. The teacher helped him identify a starting point and offered a check-in."),
                A("finish_immediately", "Finish the complete assignment immediately", false, "One step did not finish the whole task. It made beginning more manageable.")),
            Q("supportive_response", "What would be the most supportive response in a similar situation?",
                A("try_harder", "You need to try harder next time.", false, "This does not identify what is making the task difficult. Ask about the barrier and choose a manageable first step."),
                A("compare", "Everyone else completed the assignment.", false, "Comparison can add embarrassment without clarifying the barrier. Ask what feels difficult and offer structure."),
                A("ask_and_choose", "What part feels difficult, and can we choose the first step together?", true, "Asking about the barrier and identifying one first step supports the student without assuming a lack of effort."),
                A("already_understand", "You should already understand what to do.", false, "Assuming understanding does not resolve the difficulty. A question about the barrier can open a more useful conversation."))
        };
        AssetDatabase.CreateAsset(asset, path); return asset;
    }
    private static ReflectionContent Reflection()
    {
        const string path = "Assets/Resources/ClassroomReflection.asset";
        var asset = AssetDatabase.LoadAssetAtPath<ReflectionContent>(path); if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<ReflectionContent>(); asset.title = "Reflection";
        asset.progressFormat = "{0}   |   Question {1} of {2}"; asset.selectedOptionFormat = "Selected: {0}";
        asset.nextLabel = "Continue"; asset.finishLabel = "Finish reflection"; asset.skipLabel = "Skip question";
        asset.singleChoiceHint = "Optional: choose one. This is not scored."; asset.multipleChoiceHint = "Optional: choose any that fit. This is not scored.";
        asset.questions = new[] {
            new ReflectionQuestion { id = "changed_perspective", prompt = "What changed most after seeing Aaron's perspective?", optional = true, options = new[] {
                O("hidden_difficulties", "I understood that his behaviour could involve difficulties that were not visible."),
                O("try_harder", "I still believe he mainly needed to try harder."), O("no_difference", "I did not notice a difference."), O("unsure", "I am unsure.") } },
            new ReflectionQuestion { id = "future_response", prompt = "What would you be most likely to do differently with a real student?", optional = true, allowMultiple = true, options = new[] {
                O("ask_barrier", "Ask what part feels difficult."), O("manageable_step", "Help identify one manageable first step."),
                O("repeat_firmly", "Repeat the original instruction more firmly."), O("consequence", "Give an immediate consequence."), O("unsure", "I am unsure.") } }
        };
        AssetDatabase.CreateAsset(asset, path); return asset;
    }
    private static ExperienceEndingContent Ending()
    {
        const string path = "Assets/Resources/ClassroomEnding.asset";
        var asset = AssetDatabase.LoadAssetAtPath<ExperienceEndingContent>(path); if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<ExperienceEndingContent>(); asset.title = "Thank you for taking Aaron's perspective";
        asset.completedMessage = "You have reached the end of Aaron's classroom story.\n\nAaron represents one possible experience. Different students may experience different difficulties and need different support.";
        asset.facilitatorPrompt = "For optional discussion: What could you ask before assuming that a student did not try?";
        asset.endLabel = "End Experience"; asset.reviewLabel = "Review Key Ideas"; asset.restartLabel = "Restart Experience";
        asset.backLabel = "Back to end screen"; asset.nextLabel = "Next idea"; asset.finishReviewLabel = "Back to end screen";
        asset.reviewProgressFormat = "Key idea {0} of {1}"; asset.endedTitle = "Experience ended";
        asset.endedMessage = "Thank you for taking part.\n\nYou can take off your headset when you are ready.";
        asset.ideas = new[] {
            I("Executive dysfunction", "Holding instructions in mind, organizing steps and returning after an interruption can take effort. Ask which part was missed and offer one current step."),
            I("Task paralysis", "Wanting to complete a task and being able to begin it are not always the same. A smaller starting point can reduce the number of decisions a student needs to make."),
            I("Time blindness", "Judging how much time has passed or remains can be difficult. A specific starting point and an agreed check-in can offer more structure than general advice to manage time better."),
            I("Rejection sensitivity", "Aaron's fear of criticism or disappointment made asking for help harder in this story. Responding privately and without comparison can reduce embarrassment. Students' experiences differ."),
            I("Ask about barriers", "Before assuming a student did not try, ask what part feels difficult. Their answer can help you understand what support would be useful."),
            I("Choose one manageable step", "Identify one action the student can begin now, such as reading the first question or writing a few ideas. Agree on a check-in instead of requiring the whole plan at once."),
            I("Respond without blame", "Describe the difficulty without making assumptions about effort. Keep the student involved in choosing an action and make it easier to ask for further help.")
        };
        AssetDatabase.CreateAsset(asset, path); return asset;
    }
    private static QuizQuestion Q(string id, string prompt, params QuizAnswer[] answers) => new QuizQuestion { id = id, prompt = prompt, answers = answers };
    private static QuizAnswer A(string id, string text, bool correct, string feedback) => new QuizAnswer { id = id, text = text, correct = correct, feedback = feedback };
    private static ReflectionOption O(string id, string text) => new ReflectionOption { id = id, text = text };
    private static ReviewIdea I(string title, string text) => new ReviewIdea { title = title, explanation = text };
    private static void SetButton(UnityEngine.Object target, string buttonField, string labelField, Transform button)
    { Set(target, buttonField, button.GetComponent<UnityEngine.UI.Button>()); Set(target, labelField, button.GetComponentInChildren<TMP_Text>(true)); }
    private static void Set(UnityEngine.Object target, string name, UnityEngine.Object value)
    { var data = new SerializedObject(target); data.FindProperty(name).objectReferenceValue = value; data.ApplyModifiedProperties(); }
    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    private static TMP_Text Text(string name, Transform parent, TMP_FontAsset font, float size, Vector2 min, Vector2 max)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); go.layer = 5; go.transform.SetParent(parent, false);
        var text = go.GetComponent<TMP_Text>(); text.font = font; text.fontSize = size; text.color = Color.white; text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.Normal; text.alignment = TextAlignmentOptions.MidlineLeft; Stretch(text.rectTransform, min, max); return text;
    }
}
