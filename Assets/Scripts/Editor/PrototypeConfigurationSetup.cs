using System;
using System.Linq;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using Stage = ClassroomPrototype.ExperienceFlowController.FlowStage;

// TEMPORARY prototype authoring/migration only. Defaults are seeded once; runtime reads assets.
// Preserve existing authored assets and Inspector adjustments on subsequent runs.
public static class PrototypeConfigurationSetup
{
    private const string Root = "Assets/Resources/";
    [MenuItem("Prototype/23 Migrate runtime configuration and validate references")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play before migrating.");
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        ConfigureScene();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        if (flow != null && !flow.Definition.Validate(out string reason)) throw new InvalidOperationException(reason);
        ValidateSceneReferences();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Scene save failed.");
    }
    public static void ValidateSceneReferences()
    {
        foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) != 0)
                    throw new InvalidOperationException("Missing script on " + child.name);
        Require(UnityEngine.Object.FindFirstObjectByType<PrototypeSession>(), "look", "safeArea", "sessionPanel", "hud", "title", "message",
            "primaryLabel", "inputHint", "primaryButton", "endButton", "recenterButton", "pauseButton", "presentation");
        Require(UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>(), "session", "perspective", "conversationController", "quizOne", "definition");
        Require(UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>(), "session", "presentation", "aaronPose", "teacherVoice", "aaronVoice",
            "choices", "dimmer", "heading", "message", "difficulty", "nextLabel", "nextButton");
        Require(UnityEngine.Object.FindFirstObjectByType<LearningQuizController>(), "session", "presentation", "panel", "answers", "feedback",
            "progress", "question", "feedbackHeading", "feedbackText", "nextLabel", "nextButton", "pauseButton", "recenterButton", "view");
        Require(UnityEngine.Object.FindFirstObjectByType<ExperienceEndingController>(), "session", "flow", "view", "ending", "reflectionPanel", "completionPanel",
            "progress", "question", "instruction", "nextButton", "skipButton", "pauseButton", "recenterButton", "completionTitle", "completionMessage",
            "completionProgress", "endButton", "reviewButton", "restartButton", "backButton", "reviewNextButton");
        var vr = UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>();
        Require(vr, "mode", "session", "mainCanvas", "hud", "sessionPanel", "menuCard", "desktopInput", "xrInput", "textShader", "panelMaterial", "layout", "presentation", "recenterLabel");
        if (vr != null)
        {
            var data = new SerializedObject(vr);
            foreach (var name in new[] { "rectLayouts", "textLayouts" })
            {
                var array = data.FindProperty(name);
                if (array.arraySize == 0) throw new InvalidOperationException("Missing VR layout bindings: " + name);
                for (int i = 0; i < array.arraySize; i++)
                    if (array.GetArrayElementAtIndex(i).FindPropertyRelative("target").objectReferenceValue == null)
                        throw new InvalidOperationException("Missing VR target: " + name + "[" + i + "]");
            }
        }
        var ui = LoadOrCreateUI();
        string.Format(ui.answerFeedbackFormat, string.Empty, string.Empty);
        string.Format(ui.questionProgressFormat, string.Empty, 1, 1);
    }
    private static void Require(UnityEngine.Object target, params string[] fields)
    {
        if (target == null) return; // Historical scenes may intentionally omit newer systems.
        var data = new SerializedObject(target);
        foreach (var name in fields)
        {
            var field = data.FindProperty(name);
            if (field == null || field.objectReferenceValue == null) throw new InvalidOperationException(target.GetType().Name + "." + name + " is missing.");
        }
    }
    public static void ConfigureScene()
    {
        var ui = LoadOrCreateUI();
        foreach (var view in UnityEngine.Object.FindObjectsByType<ClassroomViewController>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Set(view, "presentation", ui);
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        if (session == null) return;
        Set(session, "presentation", ui);
        var sessionData = new SerializedObject(session);
        if (string.IsNullOrEmpty(sessionData.FindProperty("introductionTitle").stringValue))
            sessionData.FindProperty("introductionTitle").stringValue = "Classroom Experience - Context";
        if (string.IsNullOrEmpty(sessionData.FindProperty("introductionText").stringValue))
            sessionData.FindProperty("introductionText").stringValue = "You're a student in a classroom setting, and your teacher says \"get ready to listen carefully.\" Your goal is to pay attention to the teacher.";
        sessionData.ApplyModifiedProperties();
        var conversation = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        if (conversation != null) Set(conversation, "presentation", ui);
        var quiz = UnityEngine.Object.FindFirstObjectByType<LearningQuizController>();
        if (quiz != null) Set(quiz, "presentation", ui);
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        if (director != null) Set(director, "presentation", ui);
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        if (flow != null)
        {
            Set(flow, "definition", LoadOrCreateFlow());
            var firstQuiz = flow.Definition.Get(Stage.QuizOne);
            if (firstQuiz != null && firstQuiz.kind == FlowStepKind.Quiz && firstQuiz.quiz == null)
            { firstQuiz.quiz = AssetDatabase.LoadAssetAtPath<ClassroomQuiz>(Root + "ClassroomQuizOne.asset"); EditorUtility.SetDirty(flow.Definition); }
        }
        foreach (var guid in AssetDatabase.FindAssets("t:ClassroomConversation"))
        {
            var content = AssetDatabase.LoadAssetAtPath<ClassroomConversation>(AssetDatabase.GUIDToAssetPath(guid));
            if (content.schemaVersion >= 1) continue;
            foreach (var line in content.introduction.Concat(content.responses.SelectMany(r => r.consequence)))
                line.role = string.Equals(line.speaker, "Teacher", StringComparison.OrdinalIgnoreCase) ? ConversationSpeaker.Teacher : ConversationSpeaker.Aaron;
            content.schemaVersion = 1; EditorUtility.SetDirty(content);
        }
        var perspective = UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
        if (perspective != null)
        {
            var data = new SerializedObject(perspective);
            if (string.IsNullOrEmpty(data.FindProperty("meetingBoardText").stringValue))
                data.FindProperty("meetingBoardText").stringValue = "AFTER CLASS\nMissing assignment";
            data.ApplyModifiedProperties();
        }
        var vr = UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>();
        if (vr != null) ConfigureVR(vr, session, ui);
    }
    public static ExperienceFlowDefinition LoadOrCreateFlow()
    {
        var asset = AssetDatabase.LoadAssetAtPath<ExperienceFlowDefinition>(Root + "ExperienceFlow.asset");
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<ExperienceFlowDefinition>();
        asset.firstAfterClassroom = Stage.DialogueOne;
        asset.labels = new[] {
            Label(Stage.Ready, "Start screen"), Label(Stage.Classroom, "Classroom experience"), Label(Stage.DialogueOne, "Conversation 1"),
            Label(Stage.QuizOne, "Quiz 1"), Label(Stage.ReturnToMeeting, "Return to meeting"), Label(Stage.DialogueTwo, "Conversation 2"),
            Label(Stage.QuizTwo, "Quiz 2"), Label(Stage.Reflection, "Reflection"), Label(Stage.Completed, "Experience complete"), Label(Stage.Ended, "Session stopped")
        };
        asset.steps = new[] {
            Step(Stage.DialogueOne, Stage.QuizOne, FlowStepKind.Conversation),
            Step(Stage.QuizOne, Stage.ReturnToMeeting, FlowStepKind.Quiz),
            Step(Stage.ReturnToMeeting, Stage.DialogueTwo, FlowStepKind.Card),
            Step(Stage.DialogueTwo, Stage.QuizTwo, FlowStepKind.Conversation),
            Step(Stage.QuizTwo, Stage.Reflection, FlowStepKind.Card),
            Step(Stage.Reflection, Stage.Completed, FlowStepKind.Card)
        };
        asset.steps[0].conversation = AssetDatabase.LoadAssetAtPath<ClassroomConversation>(Root + "ClassroomConversationOne.asset");
        asset.steps[3].conversation = AssetDatabase.LoadAssetAtPath<ClassroomConversation>(Root + "ClassroomConversationTwo.asset");
        asset.steps[2].heading = "Back with Aaron";
        asset.steps[2].body = "Same moment. A different understanding.\n\nYou are back in your original conversation with Aaron about the missing assignment, from your own perspective as the teacher.\n\nThe classroom memory has ended. Take a moment before continuing the conversation.";
        asset.steps[2].meetingContext = asset.steps[2].replayTransition = true;
        asset.steps[3].meetingContext = true;
        asset.steps[4].body = "Next: check understanding of the second conversation.\n\nQuestions and feedback have not been added yet.";
        asset.steps[5].body = "Next: reflect on Aaron's experience and review the key ideas.\n\nReflection questions and the review have not been added yet.";
        asset.steps[5].action = "Finish prototype";
        foreach (var step in asset.steps) if (string.IsNullOrEmpty(step.heading)) step.heading = asset.LabelFor(step.stage) + " - placeholder";
        AssetDatabase.CreateAsset(asset, Root + "ExperienceFlow.asset");
        return asset;
    }
    private static ExperienceFlowStep Step(Stage stage, Stage next, FlowStepKind kind) => new ExperienceFlowStep { stage = stage, next = next, kind = kind, action = "Continue", body = string.Empty };
    private static FlowStageLabel Label(Stage stage, string text) => new FlowStageLabel { stage = stage, text = text };
    public static ExperienceUIContent LoadOrCreateUI()
    {
        var asset = AssetDatabase.LoadAssetAtPath<ExperienceUIContent>(Root + "ExperienceUI.asset");
        if (asset != null)
        {
            if (asset.schemaVersion == 0) { asset.humming = "Humming…"; asset.schemaVersion = 1; EditorUtility.SetDirty(asset); }
            return asset;
        }
        asset = ScriptableObject.CreateInstance<ExperienceUIContent>();
        asset.schemaVersion = 1;
        asset.begin = "Begin"; asset.continueAction = "Continue"; asset.retry = "Try again"; asset.nextLine = "Next";
        asset.nextQuestion = "Next question"; asset.restart = "Start again"; asset.pauseAction = "Pause";
        asset.pausedTitle = "Paused"; asset.endedTitle = "Session ended";
        asset.pausedMessage = "Take a break whenever you need.\nYou can continue or end the session here.";
        asset.canPauseMessage = "You can pause or stop at any time."; asset.openingHint = "Settling into your seat...";
        asset.chooseResponse = "HOW WOULD YOU RESPOND?"; asset.teacherName = "Teacher"; asset.humming = "Humming…";
        asset.correctFeedback = "That's right"; asset.incorrectFeedback = "Let's look again";
        asset.answerFeedbackFormat = "Your answer: {0}\n\n{1}"; asset.questionProgressFormat = "{0}   |   Question {1} of {2}";
        asset.recenterSeat = "Recenter seat";
        asset.desktopIntroduction = "Hold the left mouse button and drag to look around.\nPress Esc to pause.";
        asset.vrIntroduction = "Sit comfortably and look around by moving your head.\nPoint either controller at Begin and press the trigger.\nPress B or Y to pause.";
        asset.desktopEnd = "Thank you.\nYou can restart or close the experience."; asset.vrEnd = "Thank you.\nYou can take off your headset now.";
        asset.desktopHint = "Drag to look around. R: face teacher. Esc: pause.";
        asset.vrHint = "Point and press trigger to select. B / Y: pause. R: calibrate seat."; asset.connectingHint = "Connecting to headset...";
        asset.phoneMotionHint = "Turn your phone to look around."; asset.phoneStartingHint = "Motion input unavailable or starting. Drag to look around.";
        asset.phoneDesktopHint = "Drag to look around. Press R to face the teacher.";
        AssetDatabase.CreateAsset(asset, Root + "ExperienceUI.asset"); return asset;
    }
    private static void ConfigureVR(VRClassroomUI vr, PrototypeSession session, ExperienceUIContent ui)
    {
        var layout = AssetDatabase.LoadAssetAtPath<VRInterfaceLayout>(Root + "VRInterfaceLayout.asset");
        if (layout == null)
        {
            layout = ScriptableObject.CreateInstance<VRInterfaceLayout>();
            layout.canvasSize = new Vector2(1280, 800); layout.menuScale = .002f; layout.subtitleScale = .0016f;
            layout.menuAnchorMin = new Vector2(.08f, .05f); layout.menuAnchorMax = new Vector2(.92f, .95f);
            layout.menuSortingOrder = 30; layout.subtitleSortingOrder = 20;
            layout.subtitleFollowSpeed = 5; layout.subtitleSettleAngle = 2; layout.subtitlePitchRange = new Vector2(-20, 25);
            AssetDatabase.CreateAsset(layout, Root + "VRInterfaceLayout.asset");
        }
        Set(vr, "layout", layout); Set(vr, "presentation", ui);
        var data = new SerializedObject(vr);
        var hud = ((RectTransform)data.FindProperty("hud").objectReferenceValue);
        var card = ((RectTransform)data.FindProperty("menuCard").objectReferenceValue);
        if (hud == null || card == null) throw new InvalidOperationException("The VR HUD or menu card is missing.");
        var rects = data.FindProperty("rectLayouts");
        if (rects.arraySize == 0)
        {
            rects.arraySize = 5;
            RectLayout(rects, 0, hud.Find("SpokenDialogue"), new Vector2(1000, 150), new Vector2(0, 195));
            RectLayout(rects, 1, hud.Find("InnerThoughtPanel"), new Vector2(1000, 166), new Vector2(0, -195));
            RectLayout(rects, 2, hud.Find("ArrivalHint"), new Vector2(850, 92), Vector2.zero);
            RectLayout(rects, 3, hud.Find("FaceTeacher"), new Vector2(340, 74), new Vector2(-190, -345));
            RectLayout(rects, 4, hud.Find("Pause"), new Vector2(300, 74), new Vector2(150, -345));
        }
        var texts = data.FindProperty("textLayouts");
        if (texts.arraySize == 0)
        {
            texts.arraySize = 6;
            TextLayout(texts, 0, card.Find("Content/Title"), 38); TextLayout(texts, 1, card.Find("Content/Message"), 30);
            TextLayout(texts, 2, hud.Find("InnerThoughtPanel/Thought"), 32); TextLayout(texts, 3, hud.Find("InnerThoughtPanel/SourceLabel"), 20);
            TextLayout(texts, 4, hud.Find("SpokenDialogue/Dialogue"), 32); TextLayout(texts, 5, hud.Find("SpokenDialogue/Speaker"), 20);
        }
        var hidden = data.FindProperty("desktopOnlyElements");
        if (hidden.arraySize == 0)
        {
            hidden.arraySize = 2; hidden.GetArrayElementAtIndex(0).objectReferenceValue = hud.Find("Task").gameObject;
            hidden.GetArrayElementAtIndex(1).objectReferenceValue = hud.Find("InputHint").gameObject;
        }
        if (data.FindProperty("recenterLabel").objectReferenceValue == null)
            data.FindProperty("recenterLabel").objectReferenceValue = hud.Find("FaceTeacher").GetComponentInChildren<TMP_Text>(true);
        data.ApplyModifiedProperties();
        var input = typeof(VRClassroomUI).GetField("pauseAction", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var action = (InputAction)input.GetValue(vr);
        if (action.bindings.Count == 0)
        {
            action.AddBinding("<XRController>{LeftHand}/secondaryButton"); action.AddBinding("<XRController>{RightHand}/secondaryButton");
            EditorUtility.SetDirty(vr);
        }
    }
    private static void RectLayout(SerializedProperty array, int i, Transform target, Vector2 size, Vector2 position)
    {
        var item = array.GetArrayElementAtIndex(i); item.FindPropertyRelative("target").objectReferenceValue = target;
        item.FindPropertyRelative("size").vector2Value = size; item.FindPropertyRelative("position").vector2Value = position;
    }
    private static void TextLayout(SerializedProperty array, int i, Transform target, float size)
    {
        var item = array.GetArrayElementAtIndex(i); item.FindPropertyRelative("target").objectReferenceValue = target.GetComponent<TMP_Text>();
        item.FindPropertyRelative("fontSize").floatValue = size;
    }
    private static void Set(UnityEngine.Object target, string name, UnityEngine.Object value)
    {
        var data = new SerializedObject(target);
        var field = data.FindProperty(name);
        if (field.objectReferenceValue != null) return;
        field.objectReferenceValue = value;
        data.ApplyModifiedProperties();
    }
}
