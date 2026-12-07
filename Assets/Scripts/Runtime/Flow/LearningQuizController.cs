using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ClassroomPrototype
{
    [DisallowMultipleComponent]
    public sealed class LearningQuizController : MonoBehaviour
    {
        public enum QuizPhase
        {
            Inactive, WaitingForSeat, Question, Feedback, Completed
        }
        public sealed class AnswerAttempt
        {
            public string AnswerId
            {
                get; internal set;
            }
            public bool Correct
            {
                get; internal set;
            }
            public float DecisionSeconds
            {
                get; internal set;
            }
        }
        public sealed class QuestionResult
        {
            public string QuestionId
            {
                get; internal set;
            }
            public string FirstAnswerId => answers.Count == 0 ? null : answers[0].AnswerId;
            public string FinalAnswerId => answers.Count == 0 ? null : answers[answers.Count - 1].AnswerId;
            public bool IsCorrect
            {
                get; internal set;
            }
            public bool DeveloperSkipped
            {
                get; internal set;
            }
            private readonly List<AnswerAttempt> answers = new List<AnswerAttempt>();
            public IReadOnlyList<AnswerAttempt> Attempts => answers.AsReadOnly();
            internal void Add(AnswerAttempt answer) => answers.Add(answer);
        }

        [SerializeField] private PrototypeSession session;
        [SerializeField] private ExperienceUIContent presentation;
        private ClassroomQuiz content;
        public sealed class QuizResult
        {
            public string QuizId
            {
                get; internal set;
            }
            public bool Completed
            {
                get; internal set;
            }
            public IReadOnlyList<QuestionResult> Questions
            {
                get; internal set;
            }
        }
        private readonly Dictionary<string, QuizResult> quizResults = new Dictionary<string, QuizResult>();
        public IReadOnlyDictionary<string, QuizResult> ResultsByQuiz => new System.Collections.ObjectModel.ReadOnlyDictionary<string, QuizResult>(quizResults);
        [SerializeField] private GameObject panel, answers, feedback;
        [SerializeField] private TMP_Text progress, question, feedbackHeading, feedbackText, nextLabel;
        [SerializeField] private UnityEngine.UI.Button nextButton, pauseButton, recenterButton;
        [SerializeField] private ClassroomViewController view;
        [SerializeField] private UnityEngine.UI.Button[] answerButtons;
        private readonly List<QuestionResult> results = new List<QuestionResult>();
        private readonly List<UnityEngine.Events.UnityAction> bindings = new List<UnityEngine.Events.UnityAction>();
        private Action completed;
        private int selectedIndex;
        public QuizPhase Phase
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
        public bool IsActive => Phase == QuizPhase.WaitingForSeat || Phase == QuizPhase.Question || Phase == QuizPhase.Feedback;
        public bool IsCompleted
        {
            get; private set;
        }
        public ClassroomQuiz Content => content;
        public GameObject Panel => panel;
        public IReadOnlyList<QuestionResult> Results => results.AsReadOnly();
        private bool CanInteract => IsActive && session.CanInteractWithFlow;

        private void OnEnable()
        {
            session.SessionEnded += Stop;
            session.FlowStepExited += Stop;
            for (int i = 0; i < answerButtons.Length; i++)
            {
                int index = i;
                UnityEngine.Events.UnityAction action = () => Answer(index);
                bindings.Add(action);
                answerButtons[i].onClick.AddListener(action);
            }
            nextButton.onClick.AddListener(Advance);
            pauseButton.onClick.AddListener(session.PauseSession);
            recenterButton.onClick.AddListener(view.Recenter);
        }
        private void OnDisable()
        {
            if (session != null)
            {
                session.SessionEnded -= Stop;
                session.FlowStepExited -= Stop;
            }
            for (int i = 0; i < bindings.Count; i++)
                if (answerButtons[i] != null)
                    answerButtons[i].onClick.RemoveListener(bindings[i]);
            bindings.Clear();
            if (nextButton != null)
                nextButton.onClick.RemoveListener(Advance);
            if (pauseButton != null && session != null)
                pauseButton.onClick.RemoveListener(session.PauseSession);
            if (recenterButton != null && view != null)
                recenterButton.onClick.RemoveListener(view.Recenter);
            Stop();
        }
        public bool Prepare(ClassroomQuiz configuration, Action onComplete)
        {
            Stop();
            if (configuration == null || !configuration.Validate(out _) || answerButtons.Length < ClassroomQuiz.MaximumAnswerCount || onComplete == null)
            {
                Debug.LogError("Quiz content or interface is missing or invalid.", this);
                return false;
            }
            content = configuration;
            results.Clear();
            foreach (var item in content.questions)
                results.Add(new QuestionResult { QuestionId = item.id });
            IsCompleted = false;
            QuestionIndex = 0;
            DecisionSeconds = 0;
            completed = onComplete;
            Phase = QuizPhase.WaitingForSeat;
            SaveResult();
            return true;
        }
        public void StartQuiz()
        {
            if (Phase != QuizPhase.WaitingForSeat || !session.IsFlowStep)
                return;
            ShowQuestion();
        }
        private void Update()
        {
            if (CanInteract && Phase == QuizPhase.Question)
                DecisionSeconds += Time.unscaledDeltaTime;
        }
        public void Answer(int index)
        {
            if (!CanInteract || Phase != QuizPhase.Question)
                return;
            var current = content.questions[QuestionIndex];
            if (index < 0 || index >= current.answers.Length)
                return;
            selectedIndex = index;
            var answer = current.answers[index];
            results[QuestionIndex].Add(new AnswerAttempt { AnswerId = answer.id, Correct = answer.correct, DecisionSeconds = DecisionSeconds });
            results[QuestionIndex].IsCorrect = answer.correct;
            SaveResult();
            Phase = QuizPhase.Feedback;
            UIInteraction.ClearSelection();
            answers.SetActive(false);
            feedback.SetActive(true);
            nextButton.gameObject.SetActive(true);
            feedbackHeading.text = answer.correct ? presentation.correctFeedback : presentation.incorrectFeedback;
            feedbackText.text = string.Format(presentation.answerFeedbackFormat, answer.text, answer.feedback);
            nextLabel.text = !answer.correct ? presentation.retry : QuestionIndex + 1 == content.questions.Length ? presentation.continueAction : presentation.nextQuestion;
        }
        public void Advance()
        {
            if (!CanInteract || Phase != QuizPhase.Feedback)
                return;
            if (!content.questions[QuestionIndex].answers[selectedIndex].correct)
            {
                ShowQuestion();
                return;
            }
            NextQuestion();
        }
        private void NextQuestion()
        {
            if (QuestionIndex + 1 < content.questions.Length)
            {
                QuestionIndex++;
                ShowQuestion();
                return;
            }
            Phase = QuizPhase.Completed;
            IsCompleted = true;
            SaveResult();
            var callback = completed;
            completed = null;
            panel.SetActive(false);
            UIInteraction.ClearSelection();
            callback?.Invoke();
        }
        private void ShowQuestion()
        {
            Phase = QuizPhase.Question;
            DecisionSeconds = 0;
            var current = content.questions[QuestionIndex];
            progress.text = string.Format(presentation.questionProgressFormat, content.title, QuestionIndex + 1, content.questions.Length);
            question.text = current.prompt;
            answers.SetActive(true);
            feedback.SetActive(false);
            nextButton.gameObject.SetActive(false);
            for (int i = 0; i < answerButtons.Length; i++)
            {
                answerButtons[i].gameObject.SetActive(i < current.answers.Length);
                if (i < current.answers.Length)
                    answerButtons[i].GetComponentInChildren<TMP_Text>(true).text = current.answers[i].text;
            }
            UIInteraction.ClearSelection();
        }
        public void Stop()
        {
            completed = null;
            Phase = QuizPhase.Inactive;
            if (panel != null)
                panel.SetActive(false);
        }
        private void SaveResult()
        {
            if (content == null)
                return;
            quizResults[content.quizId] = new QuizResult { QuizId = content.quizId, Completed = IsCompleted, Questions = Array.AsReadOnly(results.ToArray()) };
        }
        public void ClearResults()
        {
            Stop();
            quizResults.Clear();
            results.Clear();
            content = null;
            IsCompleted = false;
            QuestionIndex = 0;
            DecisionSeconds = 0;
        }
        public bool DeveloperSkipQuestion()
        {
            if ((!Application.isEditor && !Debug.isDebugBuild) || !CanInteract || Phase == QuizPhase.WaitingForSeat)
                return false;
            results[QuestionIndex].DeveloperSkipped = true;
            SaveResult();
            NextQuestion();
            return true;
        }
    }
}
