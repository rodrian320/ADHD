using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ClassroomPrototype
{
    [DisallowMultipleComponent]
    public sealed class ExperienceEndingController : MonoBehaviour
    {
        public enum EndingPhase
        {
            Inactive, WaitingForSeat, Reflection, Completion, Review, Ended
        }
        public sealed class ReflectionResult
        {
            public string QuestionId
            {
                get; internal set;
            }
            public IReadOnlyList<string> SelectedAnswerIds
            {
                get; internal set;
            }
            public bool Skipped
            {
                get; internal set;
            }
            public float DecisionSeconds
            {
                get; internal set;
            }
        }
        [SerializeField] private PrototypeSession session;
        [SerializeField] private ExperienceFlowController flow;
        [SerializeField] private ClassroomViewController view;
        [SerializeField] private ExperienceEndingContent ending;
        private ExperienceEndingContent Content => flow != null && flow.Definition.endingContent != null ? flow.Definition.endingContent : ending;
        [SerializeField] private GameObject reflectionPanel, completionPanel;
        [SerializeField] private TMP_Text progress, question, instruction;
        [SerializeField] private UnityEngine.UI.Button[] answerButtons;
        [SerializeField] private UnityEngine.UI.Button nextButton, skipButton, pauseButton, recenterButton;
        [SerializeField] private TMP_Text nextLabel, skipLabel;
        [SerializeField] private TMP_Text completionTitle, completionMessage, completionProgress;
        [SerializeField] private UnityEngine.UI.Button endButton, reviewButton, restartButton, backButton, reviewNextButton;
        [SerializeField] private TMP_Text endLabel, reviewLabel, restartLabel, backLabel, reviewNextLabel;
        private readonly List<ReflectionResult> results = new List<ReflectionResult>();
        private readonly HashSet<int> selection = new HashSet<int>();
        private readonly List<UnityEngine.Events.UnityAction> answerActions = new List<UnityEngine.Events.UnityAction>();
        private ReflectionContent reflection;
        private Action completed;
        private int reviewIndex;
        private int lastSubmitFrame = -1;
        public EndingPhase Phase
        {
            get; private set;
        }
        public int QuestionIndex
        {
            get; private set;
        }
        public float DecisionSeconds
        {
            get; private set;
        }
        public bool ReflectionCompleted
        {
            get; private set;
        }
        public bool CompletionReached
        {
            get; private set;
        }
        public IReadOnlyList<ReflectionResult> Results => results.AsReadOnly();
        public GameObject Panel => reflectionPanel;
        public GameObject CompletionPanel => completionPanel;
        private bool CanReflect => Phase == EndingPhase.Reflection && session.CanInteractWithFlow;
        private bool CanUseCompletion => session.IsCompletionMenuOpen && !session.IsDeveloperMenuOpen;
        private bool StoryOnly => flow != null && flow.Definition != null && flow.Definition.endBeforeQuiz;
        private void OnEnable()
        {
            session.FlowStepExited += Stop;
            session.SessionEnded += Stop;
            session.SessionStarted += Stop;
            for (int i = 0; i < answerButtons.Length; i++)
            {
                int index = i;
                UnityEngine.Events.UnityAction action = () => Select(index);
                answerActions.Add(action);
                answerButtons[i].onClick.AddListener(action);
            }
            nextButton.onClick.AddListener(Advance);
            skipButton.onClick.AddListener(Skip);
            pauseButton.onClick.AddListener(session.PauseSession);
            recenterButton.onClick.AddListener(view.Recenter);
            endButton.onClick.AddListener(EndExperience);
            reviewButton.onClick.AddListener(OpenReview);
            restartButton.onClick.AddListener(Restart);
            backButton.onClick.AddListener(BackToCompletion);
            reviewNextButton.onClick.AddListener(NextReview);
        }
        private void OnDisable()
        {
            if (session != null)
            {
                session.FlowStepExited -= Stop;
                session.SessionEnded -= Stop;
                session.SessionStarted -= Stop;
            }
            for (int i = 0; i < answerActions.Count; i++)
                if (answerButtons[i] != null)
                    answerButtons[i].onClick.RemoveListener(answerActions[i]);
            answerActions.Clear();
            if (nextButton != null)
                nextButton.onClick.RemoveListener(Advance);
            if (skipButton != null)
                skipButton.onClick.RemoveListener(Skip);
            if (pauseButton != null && session != null)
                pauseButton.onClick.RemoveListener(session.PauseSession);
            if (recenterButton != null && view != null)
                recenterButton.onClick.RemoveListener(view.Recenter);
            if (endButton != null)
                endButton.onClick.RemoveListener(EndExperience);
            if (reviewButton != null)
                reviewButton.onClick.RemoveListener(OpenReview);
            if (restartButton != null)
                restartButton.onClick.RemoveListener(Restart);
            if (backButton != null)
                backButton.onClick.RemoveListener(BackToCompletion);
            if (reviewNextButton != null)
                reviewNextButton.onClick.RemoveListener(NextReview);
            Stop();
        }
        public bool Prepare(ReflectionContent content, Action onComplete)
        {
            Stop();
            if (content == null || !content.Validate(out _) || onComplete == null)
                return false;
            foreach (var q in content.questions)
                if (q.options.Length > answerButtons.Length)
                    return false;
            reflection = content;
            completed = onComplete;
            results.Clear();
            QuestionIndex = 0;
            DecisionSeconds = 0;
            ReflectionCompleted = false;
            lastSubmitFrame = -1;
            Phase = EndingPhase.WaitingForSeat;
            return true;
        }
        public void StartReflection()
        {
            if (Phase != EndingPhase.WaitingForSeat || !session.IsFlowStep)
                return;
            ShowQuestion();
        }
        private void Update()
        {
            if (CanReflect)
                DecisionSeconds += Time.unscaledDeltaTime;
        }
        public void Select(int index)
        {
            if (!CanReflect || index < 0 || index >= reflection.questions[QuestionIndex].options.Length)
                return;
            if (selection.Contains(index))
                selection.Remove(index);
            else
            {
                if (!reflection.questions[QuestionIndex].allowMultiple)
                    selection.Clear();
                selection.Add(index);
            }
            RenderSelection();
            UIInteraction.ClearSelection();
        }
        public void Advance()
        {
            if (!CanReflect || lastSubmitFrame == Time.frameCount || (selection.Count == 0 && !reflection.questions[QuestionIndex].optional))
                return;
            Commit();
        }
        public void Skip()
        {
            if (!CanReflect || lastSubmitFrame == Time.frameCount || !reflection.questions[QuestionIndex].optional)
                return;
            selection.Clear();
            Commit();
        }
        private void Commit()
        {
            lastSubmitFrame = Time.frameCount;
            var q = reflection.questions[QuestionIndex];
            var ids = new List<string>();
            for (int i = 0; i < q.options.Length; i++)
                if (selection.Contains(i))
                    ids.Add(q.options[i].id);
            results.Add(new ReflectionResult { QuestionId = q.id, SelectedAnswerIds = ids.AsReadOnly(), Skipped = ids.Count == 0, DecisionSeconds = DecisionSeconds });
            if (++QuestionIndex < reflection.questions.Length)
            {
                ShowQuestion();
                return;
            }
            ReflectionCompleted = true;
            Phase = EndingPhase.Inactive;
            var callback = completed;
            completed = null;
            reflectionPanel.SetActive(false);
            UIInteraction.ClearSelection();
            callback?.Invoke();
        }
        private void ShowQuestion()
        {
            Phase = EndingPhase.Reflection;
            selection.Clear();
            DecisionSeconds = 0;
            var q = reflection.questions[QuestionIndex];
            progress.text = string.Format(reflection.progressFormat, reflection.title, QuestionIndex + 1, reflection.questions.Length);
            question.text = q.prompt;
            instruction.text = q.allowMultiple ? reflection.multipleChoiceHint : reflection.singleChoiceHint;
            nextLabel.text = QuestionIndex + 1 == reflection.questions.Length ? reflection.finishLabel : reflection.nextLabel;
            skipLabel.text = reflection.skipLabel;
            skipButton.gameObject.SetActive(q.optional);
            for (int i = 0; i < answerButtons.Length; i++)
                answerButtons[i].gameObject.SetActive(i < q.options.Length);
            RenderSelection();
            UIInteraction.ClearSelection();
        }
        private void RenderSelection()
        {
            var q = reflection.questions[QuestionIndex];
            for (int i = 0; i < q.options.Length; i++)
            {
                var option = answerButtons[i].GetComponent<AnswerOptionView>();
                if (option != null)
                {
                    option.Label.text = q.options[i].text;
                    option.SetSelected(selection.Contains(i));
                }
                else
                    answerButtons[i].GetComponentInChildren<TMP_Text>(true).text =
                    selection.Contains(i) ? string.Format(reflection.selectedOptionFormat, q.options[i].text) : q.options[i].text;
            }
            for (int i = 0; i < answerButtons.Length; i++)
                answerButtons[i].GetComponent<UIButtonOutline>()?.SetSelected(selection.Contains(i) && answerButtons[i].GetComponent<AnswerOptionView>() == null);
            nextButton.interactable = selection.Count > 0 || q.optional;
        }
        public void ShowCompletion()
        {
            if (Content == null || !Content.Validate(out _))
            {
                Debug.LogError("Ending content is missing or invalid.", this);
                return;
            }
            CompletionReached = true;
            Phase = EndingPhase.Completion;
            RenderCompletion();
            session.ShowCompletionPanel(completionPanel);
        }
        public void OpenReview()
        {
            if (!CanUseCompletion || Phase != EndingPhase.Completion || StoryOnly)
                return;
            reviewIndex = 0;
            Phase = EndingPhase.Review;
            RenderCompletion();
        }
        public void NextReview()
        {
            if (!CanUseCompletion || Phase != EndingPhase.Review)
                return;
            if (++reviewIndex >= Content.ideas.Length)
                Phase = EndingPhase.Completion;
            RenderCompletion();
        }
        public void BackToCompletion()
        {
            if (!CanUseCompletion || Phase != EndingPhase.Review)
                return;
            Phase = EndingPhase.Completion;
            RenderCompletion();
        }
        public void EndExperience()
        {
            if (!CanUseCompletion || Phase != EndingPhase.Completion)
                return;
            if (Content.returnToSelectionOnEnd)
            {
                session.ReturnToScenarioSelection();
                return;
            }
            Phase = EndingPhase.Ended;
            RenderCompletion();
            if (!Application.isEditor)
                Application.Quit();
        }
        private void Restart()
        {
            if (CanUseCompletion)
                flow.RestartExperience();
        }
        private void RenderCompletion()
        {
            bool reviewing = Phase == EndingPhase.Review, ended = Phase == EndingPhase.Ended;
            completionTitle.text = reviewing ? Content.ideas[reviewIndex].title : ended ? Content.endedTitle : Content.title;
            completionMessage.text = reviewing ? Content.ideas[reviewIndex].explanation : ended ? Content.endedMessage : Content.completedMessage;
            completionProgress.text = !reviewing && !ended && !string.IsNullOrWhiteSpace(Content.completionProgressLabel) ? Content.completionProgressLabel : reviewing ? (flow.Definition.endingContent != null ? "" : "09  /  ") + string.Format(Content.reviewProgressFormat, reviewIndex + 1, Content.ideas.Length).ToUpperInvariant() : ended ? "OPEN TABS" : StoryOnly ? "CLASSROOM STORY COMPLETE" : "10  /  CLASSROOM STORY COMPLETE";
            var readingCard = completionPanel.GetComponentInChildren<ReadingCardLayout>(true);
            if (readingCard != null)
                readingCard.SetHeader(completionProgress.text, !reviewing && !ended);
            endButton.gameObject.SetActive(!reviewing && !ended);
            reviewButton.gameObject.SetActive(!reviewing && !ended && !StoryOnly);
            restartButton.gameObject.SetActive(!reviewing);
            backButton.gameObject.SetActive(reviewing);
            reviewNextButton.gameObject.SetActive(reviewing);
            endLabel.text = Content.endLabel;
            reviewLabel.text = Content.reviewLabel;
            restartLabel.text = Content.restartLabel;
            backLabel.text = Content.backLabel;
            reviewNextLabel.text = reviewIndex + 1 == Content.ideas.Length ? Content.finishReviewLabel : Content.nextLabel;
            UIInteraction.ClearSelection();
        }
        public void Stop()
        {
            completed = null;
            Phase = EndingPhase.Inactive;
            if (reflectionPanel != null)
                reflectionPanel.SetActive(false);
            if (completionPanel != null)
                completionPanel.SetActive(false);
        }
        public void ClearResults()
        {
            Stop();
            results.Clear();
            selection.Clear();
            ReflectionCompleted = CompletionReached = false;
            QuestionIndex = 0;
            DecisionSeconds = 0;
            lastSubmitFrame = -1;
        }
    }
}
