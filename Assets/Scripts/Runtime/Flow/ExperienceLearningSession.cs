using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using UnityEngine;

namespace ClassroomPrototype
{
    public sealed class ExperienceLearningRecord
    {
        public string ScenarioId
        {
            get; internal set;
        }
        public string ContentVersion
        {
            get; internal set;
        }
        public string AnonymousSessionId
        {
            get; internal set;
        }
        public bool Completed
        {
            get; internal set;
        }
        public bool Stopped
        {
            get; internal set;
        }
        public IReadOnlyDictionary<string, ClassroomConversationController.ConversationResult> Conversations
        {
            get; internal set;
        }
        public IReadOnlyDictionary<string, LearningQuizController.QuizResult> Quizzes
        {
            get; internal set;
        }
        public IReadOnlyList<ExperienceEndingController.ReflectionResult> Reflections
        {
            get; internal set;
        }
    }

    // An in-memory session boundary and detached capture. Storage/export policy is configured later.
    [DisallowMultipleComponent]
    public sealed class ExperienceLearningSession : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;
        [SerializeField] private ExperienceFlowController flow;
        [SerializeField] private ClassroomConversationController conversation;
        [SerializeField] private LearningQuizController quiz;
        [SerializeField] private ExperienceEndingController ending;
        public string AnonymousSessionId
        {
            get; private set;
        }
        public bool Completed
        {
            get; private set;
        }
        public bool Stopped
        {
            get; private set;
        }
        private void OnEnable()
        {
            session.ExperienceStartRequested += StartIfNeeded;
            session.SessionStarted += StartIfNeeded;
            session.SessionEnded += OnStopped;
            flow.StageChanged += OnStageChanged;
        }
        private void OnDisable()
        {
            if (session != null)
            {
                session.ExperienceStartRequested -= StartIfNeeded;
                session.SessionStarted -= StartIfNeeded;
                session.SessionEnded -= OnStopped;
            }
            if (flow != null)
                flow.StageChanged -= OnStageChanged;
        }
        private void StartIfNeeded()
        {
            if (AnonymousSessionId != null && !Stopped)
                return;
            AnonymousSessionId = Guid.NewGuid().ToString("N");
            Completed = Stopped = false;
        }
        private void OnStageChanged(ExperienceFlowController.FlowStage stage)
        {
            if (stage == ExperienceFlowController.FlowStage.Ready)
            {
                AnonymousSessionId = null;
                Completed = Stopped = false;
                return;
            }
            if (stage == ExperienceFlowController.FlowStage.Ended)
                return;
            StartIfNeeded();
            if (stage == ExperienceFlowController.FlowStage.Completed)
                Completed = true;
        }
        private void OnStopped() => Stopped = true;

        public ExperienceLearningRecord Capture()
        {
            var conversations = new Dictionary<string, ClassroomConversationController.ConversationResult>();
            foreach (var item in conversation.Results)
            {
                var value = item.Value;
                conversations.Add(item.Key, new ClassroomConversationController.ConversationResult
                {
                    ConversationId = value.ConversationId,
                    FirstChoiceId = value.FirstChoiceId,
                    LastChoiceId = value.LastChoiceId,
                    AttemptNumber = value.AttemptNumber,
                    Completed = value.Completed,
                    Attempts = Array.AsReadOnly(value.Attempts.Select(a => new ClassroomConversationController.ChoiceAttempt
                    {
                        responseId = a.responseId,
                        attempt = a.attempt,
                        decisionSeconds = a.decisionSeconds
                    }).ToArray())
                });
            }
            var quizzes = new Dictionary<string, LearningQuizController.QuizResult>();
            foreach (var item in quiz.ResultsByQuiz)
            {
                var questions = new List<LearningQuizController.QuestionResult>();
                foreach (var question in item.Value.Questions)
                {
                    var copy = new LearningQuizController.QuestionResult { QuestionId = question.QuestionId, IsCorrect = question.IsCorrect, DeveloperSkipped = question.DeveloperSkipped };
                    foreach (var answer in question.Attempts)
                        copy.Add(new LearningQuizController.AnswerAttempt { AnswerId = answer.AnswerId, Correct = answer.Correct, DecisionSeconds = answer.DecisionSeconds });
                    questions.Add(copy);
                }
                quizzes.Add(item.Key, new LearningQuizController.QuizResult { QuizId = item.Value.QuizId, Completed = item.Value.Completed, Questions = questions.AsReadOnly() });
            }
            var reflections = ending.Results.Select(r => new ExperienceEndingController.ReflectionResult
            {
                QuestionId = r.QuestionId,
                Skipped = r.Skipped,
                DecisionSeconds = r.DecisionSeconds,
                SelectedAnswerIds = Array.AsReadOnly(r.SelectedAnswerIds.ToArray())
            }).ToArray();
            return new ExperienceLearningRecord
            {
                ScenarioId = flow.Definition.scenarioId,
                ContentVersion = flow.Definition.contentVersion,
                AnonymousSessionId = AnonymousSessionId,
                Completed = Completed,
                Stopped = Stopped,
                Conversations = new ReadOnlyDictionary<string, ClassroomConversationController.ConversationResult>(conversations),
                Quizzes = new ReadOnlyDictionary<string, LearningQuizController.QuizResult>(quizzes),
                Reflections = Array.AsReadOnly(reflections)
            };
        }
    }
}
