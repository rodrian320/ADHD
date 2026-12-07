using System;
using UnityEngine;
using UnityEngine.Serialization;
using TMPro;

namespace ClassroomPrototype
{
    // Chapter orchestration only. Story content and destinations belong to Definition.
    [DisallowMultipleComponent]
    public sealed class ExperienceFlowController : MonoBehaviour
    {
        // Values are persisted in scenes and GM navigation; keep their numeric order stable.
        public enum FlowStage
        {
            Ready, Classroom, DialogueOne, QuizOne, ReturnToMeeting, DialogueTwo, QuizTwo, Reflection, Completed, Ended, OpeningMeeting, ClassroomMemory, OpeningContext, HomeworkRoom
        }
        [Serializable]
        public sealed class PanelBinding
        {
            public FlowStage stage; public GameObject panel;
        }
        [SerializeField] private PanelBinding[] panelBindings = Array.Empty<PanelBinding>();
        [SerializeField] private PrototypeSession session;
        [SerializeField] private ClassroomPerspectiveController perspective;
        [SerializeField] private ClassroomMemoryTransition memory;
        [FormerlySerializedAs("conversationOne"), SerializeField] private ClassroomConversationController conversationController;
        [SerializeField] private LearningQuizController quizOne;
        [SerializeField] private ExperienceFlowDefinition definition;
        [SerializeField] private ExperienceEndingController ending;
        [SerializeField] private GameObject captionPanel;
        [SerializeField] private CanvasGroup captionGroup;
        [SerializeField] private TMP_Text captionText;
        private float captionElapsed;
        private bool captionReady;
        public ExperienceFlowDefinition Definition => definition;
        public void Configure(ExperienceFlowDefinition value)
        {
            if (value == null || !value.Validate(out _))
                throw new ArgumentException("Invalid scenario flow.");
            definition = value;
        }
        public FlowStage Stage { get; private set; } = FlowStage.Ready;
        public event Action<FlowStage> StageChanged;
        public bool IsCaptionStage => definition.Get(Stage) is ExperienceFlowStep step && step.kind == FlowStepKind.Card && step.autoAdvanceSeconds > 0;

        private void Update()
        {
            if (!captionReady || !IsCaptionStage || !session.CanInteractWithFlow)
                return;
            var step = definition.Get(Stage);
            captionElapsed += Time.unscaledDeltaTime;
            float fade = Mathf.Max(.01f, Mathf.Min(step.captionFadeSeconds, step.autoAdvanceSeconds * .5f));
            captionGroup.alpha = Mathf.Min(Mathf.Clamp01(captionElapsed / fade), Mathf.Clamp01((step.autoAdvanceSeconds - captionElapsed) / fade));
            if (captionElapsed >= step.autoAdvanceSeconds)
                EnterStage(step.next);
        }

        private void OnEnable()
        {
            session.SessionStarted += OnClassroomStarted;
            session.ClassroomCompleted += OnClassroomCompleted;
            session.SessionEnded += OnSessionEnded;
            session.ExperienceStartRequested += StartExperience;
        }
        private void OnDisable()
        {
            if (session == null)
                return;
            session.SessionStarted -= OnClassroomStarted;
            session.ClassroomCompleted -= OnClassroomCompleted;
            session.SessionEnded -= OnSessionEnded;
            session.ExperienceStartRequested -= StartExperience;
        }
        private void OnClassroomStarted()
        {
            if (Stage == FlowStage.Ready || Stage == FlowStage.Ended || Stage == FlowStage.Completed)
                ClearResults();
            SetStage(FlowStage.Classroom);
        }
        private void OnClassroomCompleted() => EnterStage(definition.firstAfterClassroom);
        private void StartExperience()
        {
            ClearResults();
            if (definition.Get(definition.openingStage) != null)
                EnterStage(definition.openingStage);
            else
                session.StartClassroomImmediately();
        }
        private void OnSessionEnded()
        {
            if (Stage != FlowStage.Completed)
                SetStage(FlowStage.Ended);
        }
        public void Advance()
        {
            if (!session.CanInteractWithFlow)
                return;
            var step = definition.Get(Stage);
            if (step == null)
                return;
            if (IsCaptionStage)
                return;
            switch (step.kind)
            {
                case FlowStepKind.Conversation:
                    conversationController.Advance();
                    break;
                case FlowStepKind.Quiz:
                    quizOne.Advance();
                    break;
                case FlowStepKind.Card:
                    EnterStage(step.next);
                    break;
                case FlowStepKind.Reflection:
                    ending.Advance();
                    break;
            }
        }
        public void RestartExperience()
        {
            session.ReturnToIntroduction();
            ClearResults();
            SetStage(FlowStage.Ready);
        }
        public void RestartCurrentScene()
        {
            if (Stage == FlowStage.Classroom)
                session.StartClassroomImmediately();
            else if (definition.Get(Stage) != null)
                EnterStage(Stage);
            else
                RestartExperience();
        }
        public bool DeveloperGoTo(FlowStage stage)
        {
            if (!DeveloperFlowPanel.IsAvailable || !session.IsViewReady)
                return false;
            if (stage == FlowStage.Ready)
                RestartExperience();
            else if (stage == FlowStage.Classroom)
                session.StartClassroomImmediately();
            else if (stage == FlowStage.Completed || definition.Get(stage) != null)
                EnterStage(stage);
            else
                return false;
            return true;
        }
        private void EnterStage(FlowStage stage)
        {
            stage = definition.ResolveStage(stage);
            captionReady = false;
            if (stage == FlowStage.Classroom)
            {
                session.StartClassroomImmediately();
                return;
            }
            if (stage == FlowStage.Completed)
            {
                if (definition.returnToSelectionOnComplete)
                {
                    session.ReturnToScenarioSelection();
                    return;
                }
                SetStage(stage);
                session.EndSession();
                if (ending != null)
                    ending.ShowCompletion();
                return;
            }
            var step = definition.Get(stage);
            if (step == null)
            {
                Debug.LogError("No chapter configuration for " + stage, this);
                return;
            }
            bool caption = step.kind == FlowStepKind.Card && step.autoAdvanceSeconds > 0;
            // FlowStepExited resets the conversation, so remember the outcome before showing the quiz.
            var backgroundAaron = perspective != null && perspective.Aaron != null
                ? perspective.Aaron.GetComponent<AaronConversationPose>() : null;
            var backgroundPose = backgroundAaron != null ? backgroundAaron.TargetPose : ConversationPose.Neutral;
            bool memoryStep = step.studentContext && step.startLectureUnderCover && memory != null;
            if (memoryStep)
                memory.PrepareHandoff();
            if (caption)
            {
                captionText.text = step.body;
                captionGroup.alpha = 0;
                captionElapsed = 0;
            }
            var boundPanel = Array.Find(panelBindings, binding => binding != null && binding.stage == stage)?.panel;
            session.ShowFlowStep(step.heading, step.body, step.action, Advance,
                step.kind == FlowStepKind.Conversation, caption ? captionPanel : step.kind == FlowStepKind.Quiz ? quizOne.Panel : step.kind == FlowStepKind.Reflection ? ending.Panel : boundPanel, memoryStep);
            SetStage(stage);
            Action start = null;
            if (caption)
                start = () => captionReady = true;
            if (step.kind == FlowStepKind.Conversation)
            {
                if (!conversationController.Prepare(step.conversation, () => EnterStage(step.next)))
                    return;
                start = conversationController.StartConversation;
            }
            else if (step.kind == FlowStepKind.Quiz)
            {
                if (!quizOne.Prepare(step.quiz, () => EnterStage(step.next)))
                    return;
                start = () =>
                {
                    if (backgroundAaron != null)
                        backgroundAaron.SetBackgroundPose(backgroundPose);
                    quizOne.Panel.SetActive(true);
                    quizOne.StartQuiz();
                };
            }
            else if (step.kind == FlowStepKind.Reflection)
            {
                if (!ending.Prepare(step.reflection, () => EnterStage(step.next)))
                    return;
                start = () => { ending.Panel.SetActive(true); ending.StartReflection(); };
            }
            if (perspective == null)
                start?.Invoke();
            else if (memoryStep)
                memory.EnterStudent(start);
            else if (step.studentContext)
                perspective.EnterStudentView(start, step.startLectureUnderCover ? session.BeginClassroomPreview : null, !step.fadeOnlyTransition);
            else if (step.meetingContext)
                perspective.EnterMeetingView(start, step.replayTransition, !step.fadeOnlyTransition);
            else if (step.kind != FlowStepKind.Card)
                perspective.EnterTeacherView(start);
            else
                start?.Invoke();
        }
        private void SetStage(FlowStage stage)
        {
            if (Stage == stage)
                return;
            Stage = stage;
            StageChanged?.Invoke(stage);
        }
        public string LabelFor(FlowStage stage) => definition.LabelFor(stage);
        private void ClearResults()
        {
            conversationController.ClearResults();
            quizOne.ClearResults();
            if (ending != null)
                ending.ClearResults();
        }
    }
}
