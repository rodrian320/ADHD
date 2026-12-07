using System;
using System.Collections.Generic;
using UnityEngine;

namespace ClassroomPrototype
{
    [Serializable]
    public sealed class QuizAnswer
    {
        public string id;
        [TextArea(2, 4)] public string text;
        public bool correct;
        [TextArea(2, 5)] public string feedback;
    }

    [Serializable]
    public sealed class QuizQuestion
    {
        public string id;
        [TextArea(2, 4)] public string prompt;
        public QuizAnswer[] answers;
    }

    [CreateAssetMenu(menuName = "Open Tabs/Learning quiz")]
    public sealed class ClassroomQuiz : ScriptableObject
    {
        public const int MinimumAnswerCount = 2;
        public const int MaximumAnswerCount = 4;
        public string quizId = "classroom_understanding";
        public string title = "Learning check 1";
        public QuizQuestion[] questions;

        public bool Validate(out string reason)
        {
            reason = "Quiz needs an ID, title and at least one question.";
            if (string.IsNullOrWhiteSpace(quizId) || string.IsNullOrWhiteSpace(title) || questions == null || questions.Length == 0)
                return false;
            var questionIds = new HashSet<string>();
            foreach (var question in questions)
            {
                reason = "Every question needs a unique ID, prompt and two to four answers.";
                if (question == null || string.IsNullOrWhiteSpace(question.id) || !questionIds.Add(question.id) ||
                    string.IsNullOrWhiteSpace(question.prompt) || question.answers == null || question.answers.Length < MinimumAnswerCount || question.answers.Length > MaximumAnswerCount)
                    return false;
                var answerIds = new HashSet<string>();
                int correctCount = 0;
                foreach (var answer in question.answers)
                {
                    reason = "Every answer needs a unique ID within its question, text and feedback.";
                    if (answer == null || string.IsNullOrWhiteSpace(answer.id) || !answerIds.Add(answer.id) ||
                        string.IsNullOrWhiteSpace(answer.text) || string.IsNullOrWhiteSpace(answer.feedback))
                        return false;
                    if (answer.correct)
                        correctCount++;
                }
                reason = "Each question needs exactly one correct answer.";
                if (correctCount != 1)
                    return false;
            }
            reason = null;
            return true;
        }
    }
}
