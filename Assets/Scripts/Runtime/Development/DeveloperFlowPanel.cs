using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace ClassroomPrototype
{
    // Development-only navigation; temporary diagnostic captions are never participant content.
    [DefaultExecutionOrder(200), DisallowMultipleComponent]
    public sealed class DeveloperFlowPanel : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;
        [SerializeField] private ExperienceFlowController flow;
        [SerializeField] private ClassroomExperienceDirector director;
        [SerializeField] private ClassroomConversationController conversation;
        [SerializeField] private LearningQuizController quiz;
        [SerializeField] private UnityEngine.UI.Button skipQuizButton;
        [SerializeField] private UnityEngine.UI.Button nextDialogueButton, replayDialogueButton;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text status;
        [SerializeField] private UnityEngine.UI.Button closeButton;
        [SerializeField] private UnityEngine.UI.Button skipEventButton;
        [SerializeField] private UnityEngine.UI.Button triggerEventButton;
        [SerializeField] private UnityEngine.UI.Button finishClassroomButton;
        [SerializeField] private UnityEngine.UI.Button endSessionButton;
        // Array order is FlowStage.Ready .. Completed (Ended is not a destination).
        [SerializeField] private UnityEngine.UI.Button[] stageButtons;
        [SerializeField] private UnityEngine.UI.Button[] eventButtons;
        [SerializeField] private Key toggleKey = Key.P, closeKey = Key.Escape;
        [SerializeField] private UnityEngine.UI.Button openingMeetingButton, memoryButton;
        private readonly List<(UnityEngine.UI.Button button, UnityAction action)> bindings =
            new List<(UnityEngine.UI.Button, UnityAction)>();
        private bool resumeOnClose;
        private HomeworkLessonPlayer homework;
        private ScenarioSelectionController scenarios;
        private TMP_Text eventHeader;
        private UnityEngine.UI.Button classroomScenarioButton, homeworkScenarioButton;
        private bool IsHomework => flow.Definition.scenarioId == "homework";
        private int EventCount => IsHomework && homework != null ? homework.Content.events.Length : director.EventCount;
        private int CurrentEvent => IsHomework && homework != null ? homework.EventIndex : director.DistractionIndex;

        public bool IsOpen => panel != null && panel.activeSelf;
        public static bool IsAvailable => Application.isEditor || Debug.isDebugBuild;

        private void OnEnable()
        {
            panel.SetActive(false);
            if (!IsAvailable)
                return;
            homework = FindFirstObjectByType<HomeworkLessonPlayer>();
            scenarios = FindFirstObjectByType<ScenarioSelectionController>();
            BuildScenarioControls();
            Bind(closeButton, Close);
            Bind(skipEventButton, () => Execute(() => { if (IsHomework) JumpEvent(Mathf.Clamp(CurrentEvent + 1, 0, EventCount - 1)); else EnsureClassroom(() => director.DeveloperSkipEvent()); }));
            Bind(triggerEventButton, () => Execute(() => JumpEvent(Mathf.Clamp(CurrentEvent, 0, EventCount - 1))));
            Bind(finishClassroomButton, () => Execute(() => { if (IsHomework) flow.DeveloperGoTo(ExperienceFlowController.FlowStage.ReturnToMeeting); else EnsureClassroom(session.CompleteClassroom); }));
            Bind(endSessionButton, () => Execute(session.EndSession));
            Bind(nextDialogueButton, () => Execute(() => { if (session.IsPaused) session.BeginOrResume(); conversation.DeveloperNextLine(); }));
            Bind(replayDialogueButton, () => Execute(() => { if (session.IsPaused) session.BeginOrResume(); conversation.DeveloperReplay(); }));
            Bind(skipQuizButton, () => Execute(() => { if (session.IsPaused) session.BeginOrResume(); quiz.DeveloperSkipQuestion(); }));
            Bind(openingMeetingButton, () => Execute(() => flow.DeveloperGoTo(ExperienceFlowController.FlowStage.OpeningMeeting)));
            Bind(memoryButton, () => Execute(() => flow.DeveloperGoTo(ExperienceFlowController.FlowStage.ClassroomMemory)));
            for (int i = 0; i < stageButtons.Length; i++)
            {
                int slot = i;
                Bind(stageButtons[i], () => Execute(() => flow.DeveloperGoTo(StageAt(slot))));
            }
            for (int i = 0; i < eventButtons.Length; i++)
            {
                int index = i;
                Bind(eventButtons[i], () => Execute(() => JumpEvent(index)));
            }
        }

        private ExperienceFlowController.FlowStage StageAt(int slot) => IsHomework && slot == 1
            ? ExperienceFlowController.FlowStage.HomeworkRoom : (ExperienceFlowController.FlowStage)slot;
        private void JumpEvent(int index)
        {
            if (IsHomework)
            {
                if (homework != null)
                    homework.DeveloperJumpToEvent(index);
            }
            else
                EnsureClassroom(() => director.DeveloperJumpToEvent(index));
        }
        private static void Label(UnityEngine.UI.Button button, string value)
        {
            if (button != null)
                button.GetComponentInChildren<TMP_Text>(true).text = value;
        }
        private void SwitchScenario(bool home)
        {
            if (scenarios == null)
                return;
            StartCoroutine(SwitchAfterReturn(home));
        }
        private System.Collections.IEnumerator SwitchAfterReturn(bool home)
        {
            scenarios.ReturnToSelection();
            while (session.IsTransitioning)
                yield return null;
            if (home)
                scenarios.PreviewHomework();
            else
                scenarios.SelectClassroom();
            Toggle();
        }
        private void BuildScenarioControls()
        {
            // Reuse the authored uGUI styling and existing VR panel hierarchy.
            var parent = openingMeetingButton.transform.parent;
            classroomScenarioButton = parent.Find("GMClassroom")?.GetComponent<UnityEngine.UI.Button>();
            if (classroomScenarioButton == null)
            {
                classroomScenarioButton = Instantiate(openingMeetingButton, parent);
                classroomScenarioButton.name = "GMClassroom";
            }
            homeworkScenarioButton = parent.Find("GMHomework")?.GetComponent<UnityEngine.UI.Button>();
            if (homeworkScenarioButton == null)
            {
                homeworkScenarioButton = Instantiate(openingMeetingButton, parent);
                homeworkScenarioButton.name = "GMHomework";
            }
            classroomScenarioButton.onClick.RemoveAllListeners();
            homeworkScenarioButton.onClick.RemoveAllListeners();
            Label(classroomScenarioButton, "Classroom");
            Label(homeworkScenarioButton, "Homework");
            classroomScenarioButton.transform.SetAsFirstSibling();
            homeworkScenarioButton.transform.SetSiblingIndex(1);
            Bind(classroomScenarioButton, () => Execute(() => SwitchScenario(false)));
            Bind(homeworkScenarioButton, () => Execute(() => SwitchScenario(true)));
            foreach (var text in panel.GetComponentsInChildren<TMP_Text>(true))
                if (text.text == "CLASSROOM CONTROLS")
                    eventHeader = text;
            int count = Mathf.Max(director.EventCount, homework != null ? homework.Content.events.Length : 0);
            var buttons = new List<UnityEngine.UI.Button>(eventButtons);
            while (buttons.Count < count)
            {
                var row = Instantiate(eventButtons[0].transform.parent, eventButtons[0].transform.parent.parent);
                row.name = "GMEvents" + buttons.Count;
                foreach (var button in row.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                {
                    button.onClick.RemoveAllListeners();
                    if (buttons.Count < count)
                        buttons.Add(button);
                    else
                        button.gameObject.SetActive(false);
                }
            }
            eventButtons = buttons.ToArray();
        }

        private void OnDisable()
        {
            foreach (var binding in bindings)
                if (binding.button != null)
                    binding.button.onClick.RemoveListener(binding.action);
            bindings.Clear();
            Close();
        }

        private void Bind(UnityEngine.UI.Button button, UnityAction action)
        {
            if (button == null)
                return;
            button.onClick.AddListener(action);
            bindings.Add((button, action));
        }

        private void Update()
        {
            if (!IsAvailable)
                return;
            if (Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame)
                Toggle();
            else if (Keyboard.current != null && IsOpen && Keyboard.current[closeKey].wasPressedThisFrame)
                Close();
            if (IsOpen)
                RefreshStatus();
        }

        public void Toggle()
        {
            if (!IsAvailable)
                return;
            if (IsOpen)
            {
                Close();
                return;
            }
            if (session.IsTransitioning)
                return;
            session.CloseSettings();
            resumeOnClose = session.CanPause && !session.IsPaused;
            if (resumeOnClose)
                session.PauseSession();
            UIInteraction.ClearSelection();
            session.IsDeveloperMenuOpen = true;
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
            RefreshStatus();
        }

        public void Close()
        {
            if (panel != null)
                panel.SetActive(false);
            UIInteraction.ClearSelection();
            if (session != null)
                session.IsDeveloperMenuOpen = false;
            bool resume = resumeOnClose;
            resumeOnClose = false;
            if (resume && session != null && session.isActiveAndEnabled && session.IsPaused)
                session.BeginOrResume();
        }

        private void Execute(System.Action action)
        {
            if (!IsAvailable || !session.IsViewReady || session.IsTransitioning)
                return;
            resumeOnClose = false;
            session.IsDeveloperMenuOpen = false;
            panel.SetActive(false);
            UIInteraction.ClearSelection();
            action();
        }

        private void EnsureClassroom(System.Action action)
        {
            if (!session.IsClassroomActive || session.IsOpening || session.IsTransitioning)
                session.StartClassroomImmediately(action);
            else
            {
                if (session.IsPaused)
                    session.BeginOrResume();
                action();
            }
        }

        private void RefreshStatus()
        {
            status.text = "Scenario: " + flow.Definition.scenarioId + "   |   " + flow.Definition.contentVersion + "\nStage: " + flow.LabelFor(flow.Stage) +
                "   |   " + (session.IsPaused ? "Paused" : session.IsTransitioning ? "Changing perspective" : session.IsRunning ? "Running" : "Waiting") +
                (!IsHomework && session.IsClassroomActive ? "\nEvent " + (director.DistractionIndex + 1) + "/" + director.EventCount +
                    ": " + director.CurrentEventName + "   |   " + director.Phase + "   |   Lecture " + director.LectureElapsed.ToString("F1") + "s" : "");
            if (IsHomework && homework != null && homework.IsLessonActive)
                status.text += "\nLesson " + homework.Elapsed.ToString("F1") + "/" + homework.Content.duration.ToString("F1") + "s | " + (homework.CurrentCourseId ?? "start") + " | Event: " + (homework.CurrentEventId ?? "none");
            if (conversation != null && conversation.IsActive)
                status.text += "\nDialogue: " + conversation.Phase + " / attempt " + conversation.AttemptNumber +
                    " / first: " + (conversation.FirstChoiceId ?? "none");
            if (quiz != null && quiz.IsActive)
                status.text += "\nQuiz: " + (quiz.QuestionIndex + 1) + "/" + quiz.Content.questions.Length +
                    " / " + quiz.Phase + " / answers: " + quiz.Results[quiz.QuestionIndex].Attempts.Count;
            foreach (var binding in bindings)
                if (binding.button != null && binding.button != closeButton)
                    binding.button.interactable = session.IsViewReady && !session.IsTransitioning;
            for (int i = 0; i < stageButtons.Length; i++)
            {
                var stage = StageAt(i);
                bool visible = stage == ExperienceFlowController.FlowStage.Ready || stage == ExperienceFlowController.FlowStage.Completed ||
                    (!IsHomework && stage == ExperienceFlowController.FlowStage.Classroom) || flow.Definition.Get(stage) != null;
                stageButtons[i].gameObject.SetActive(visible);
                Label(stageButtons[i], stage == ExperienceFlowController.FlowStage.Ready ? "Restart current scenario" : flow.LabelFor(stage) + (!IsHomework && (i == 2 || i == 3) ? " (Legacy)" : ""));
                int order = IsHomework && i == 3 ? 4 : IsHomework && i == 4 ? 3 : i;
                stageButtons[i].transform.SetSiblingIndex(order + 1);
            }
            Label(openingMeetingButton, flow.LabelFor(ExperienceFlowController.FlowStage.OpeningMeeting));
            Label(memoryButton, IsHomework ? "The night before" : "Classroom memory");
            Label(finishClassroomButton, IsHomework ? "Finish lesson > Return to meeting" : "Finish classroom > Return to meeting");
            Label(triggerEventButton, "Replay current event");
            Label(skipEventButton, "Next event");
            if (eventHeader != null)
                eventHeader.text = IsHomework ? "HOMEWORK CONTROLS" : "CLASSROOM CONTROLS";
            for (int i = 0; i < eventButtons.Length; i++)
            {
                bool visible = i < EventCount;
                eventButtons[i].gameObject.SetActive(visible);
                if (visible)
                    Label(eventButtons[i], (i + 1) + ". " + (IsHomework ? HomeworkEventLabel(homework.Content.events[i].id) : director.EventNameAt(i)));
            }
            if (classroomScenarioButton != null)
                classroomScenarioButton.interactable &= IsHomework;
            if (homeworkScenarioButton != null)
                homeworkScenarioButton.interactable &= !IsHomework && homework != null;
            if (IsHomework && CurrentEvent >= EventCount - 1)
                skipEventButton.interactable = false;
            bool active = conversation != null && conversation.IsActive && !session.IsTransitioning;
            if (nextDialogueButton != null)
                nextDialogueButton.interactable = active &&
                (conversation.Phase == ClassroomConversationController.ConversationPhase.Introduction ||
                 conversation.Phase == ClassroomConversationController.ConversationPhase.SelectedResponse ||
                 conversation.Phase == ClassroomConversationController.ConversationPhase.Consequence);
            if (replayDialogueButton != null)
                replayDialogueButton.interactable = active;
            if (skipQuizButton != null)
                skipQuizButton.interactable = quiz != null && quiz.IsActive &&
                quiz.Phase != LearningQuizController.QuizPhase.WaitingForSeat && !session.IsTransitioning;
        }
        private static string HomeworkEventLabel(string id)
        {
            switch (id)
            {
                case "begin":
                    return "Start lesson";
                case "outside":
                    return "Dog / car door";
                case "time_jump":
                    return "Notice 8:40";
                case "english":
                    return "English binder";
                case "mom":
                    return "Mom knocks";
                default:
                    return id.Replace('_', ' ');
            }
        }
    }
}
