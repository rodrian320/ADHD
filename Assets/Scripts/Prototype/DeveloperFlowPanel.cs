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

        public bool IsOpen => panel != null && panel.activeSelf;
        public static bool IsAvailable => Application.isEditor || Debug.isDebugBuild;

        private void OnEnable()
        {
            panel.SetActive(false);
            if (!IsAvailable) return;
            Bind(closeButton, Close);
            Bind(skipEventButton, () => Execute(() => EnsureClassroom(() => director.DeveloperSkipEvent())));
            Bind(triggerEventButton, () => Execute(() => EnsureClassroom(() => director.DeveloperJumpToEvent(Mathf.Clamp(director.DistractionIndex, 0, director.EventCount - 1)))));
            Bind(finishClassroomButton, () => Execute(() => EnsureClassroom(session.CompleteClassroom)));
            Bind(endSessionButton, () => Execute(session.EndSession));
            Bind(nextDialogueButton, () => Execute(() => { if (session.IsPaused) session.BeginOrResume(); conversation.DeveloperNextLine(); }));
            Bind(replayDialogueButton, () => Execute(() => { if (session.IsPaused) session.BeginOrResume(); conversation.DeveloperReplay(); }));
            Bind(skipQuizButton, () => Execute(() => { if (session.IsPaused) session.BeginOrResume(); quiz.DeveloperSkipQuestion(); }));
            Bind(openingMeetingButton, () => Execute(() => flow.DeveloperGoTo(ExperienceFlowController.FlowStage.OpeningMeeting)));
            Bind(memoryButton, () => Execute(() => flow.DeveloperGoTo(ExperienceFlowController.FlowStage.ClassroomMemory)));
            for (int i = 0; i < stageButtons.Length; i++)
            {
                var stage = (ExperienceFlowController.FlowStage)i;
                Bind(stageButtons[i], () => Execute(() => flow.DeveloperGoTo(stage)));
            }
            for (int i = 0; i < eventButtons.Length; i++)
            {
                int index = i;
                Bind(eventButtons[i], () => Execute(() => EnsureClassroom(() => director.DeveloperJumpToEvent(index))));
            }
        }

        private void OnDisable()
        {
            foreach (var binding in bindings) if (binding.button != null) binding.button.onClick.RemoveListener(binding.action);
            bindings.Clear();
            Close();
        }

        private void Bind(UnityEngine.UI.Button button, UnityAction action)
        {
            if (button == null) return;
            button.onClick.AddListener(action);
            bindings.Add((button, action));
        }

        private void Update()
        {
            if (!IsAvailable || Keyboard.current == null) return;
            if (Keyboard.current[toggleKey].wasPressedThisFrame) Toggle();
            else if (IsOpen && Keyboard.current[closeKey].wasPressedThisFrame) Close();
            if (IsOpen) RefreshStatus();
        }

        public void Toggle()
        {
            if (!IsAvailable) return;
            if (IsOpen) { Close(); return; }
            session.CloseSettings();
            resumeOnClose = session.CanPause && !session.IsPaused;
            if (resumeOnClose) session.PauseSession();
            UIInteraction.ClearSelection();
            session.IsDeveloperMenuOpen = true;
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
            RefreshStatus();
        }

        public void Close()
        {
            if (panel != null) panel.SetActive(false);
            UIInteraction.ClearSelection();
            if (session != null) session.IsDeveloperMenuOpen = false;
            bool resume = resumeOnClose;
            resumeOnClose = false;
            if (resume && session != null && session.isActiveAndEnabled && session.IsPaused) session.BeginOrResume();
        }

        private void Execute(System.Action action)
        {
            if (!IsAvailable || !session.IsViewReady) return;
            resumeOnClose = false;
            session.IsDeveloperMenuOpen = false;
            panel.SetActive(false);
            UIInteraction.ClearSelection();
            action();
        }

        private void EnsureClassroom(System.Action action)
        {
            if (!session.IsClassroomActive || session.IsOpening || session.IsTransitioning) session.StartClassroomImmediately(action);
            else
            {
                if (session.IsPaused) session.BeginOrResume();
                action();
            }
        }

        private void RefreshStatus()
        {
            status.text = "Stage: " + flow.LabelFor(flow.Stage) +
                "   |   " + (session.IsPaused ? "Paused" : session.IsTransitioning ? "Changing perspective" : session.IsRunning ? "Running" : "Waiting") +
                (session.IsClassroomActive ? "\nEvent " + (director.DistractionIndex + 1) + "/" + director.EventCount +
                    ": " + director.CurrentEventName + "   |   " + director.Phase + "   |   Lecture " + director.LectureElapsed.ToString("F1") + "s" : "");
            if (conversation != null && conversation.IsActive)
                status.text += "\nDialogue: " + conversation.Phase + " / attempt " + conversation.AttemptNumber +
                    " / first: " + (conversation.FirstChoiceId ?? "none");
            if (quiz != null && quiz.IsActive)
                status.text += "\nQuiz: " + (quiz.QuestionIndex + 1) + "/" + quiz.Content.questions.Length +
                    " / " + quiz.Phase + " / answers: " + quiz.Results[quiz.QuestionIndex].Attempts.Count;
            foreach (var binding in bindings)
                if (binding.button != null && binding.button != closeButton) binding.button.interactable = session.IsViewReady;
            bool active = conversation != null && conversation.IsActive && !session.IsTransitioning;
            if (nextDialogueButton != null) nextDialogueButton.interactable = active &&
                (conversation.Phase == ClassroomConversationController.ConversationPhase.Introduction ||
                 conversation.Phase == ClassroomConversationController.ConversationPhase.SelectedResponse ||
                 conversation.Phase == ClassroomConversationController.ConversationPhase.Consequence);
            if (replayDialogueButton != null) replayDialogueButton.interactable = active;
            if (skipQuizButton != null) skipQuizButton.interactable = quiz != null && quiz.IsActive &&
                quiz.Phase != LearningQuizController.QuizPhase.WaitingForSeat && !session.IsTransitioning;
        }
    }
}
