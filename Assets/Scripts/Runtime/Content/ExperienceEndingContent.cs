using System;
using UnityEngine;

namespace ClassroomPrototype
{
    [Serializable]
    public sealed class ReviewIdea
    {
        public string title;
        [TextArea(3, 6)] public string explanation;
    }
    [CreateAssetMenu(menuName = "Open Tabs/Ending and key ideas")]
    public sealed class ExperienceEndingContent : ScriptableObject
    {
        public string title, endLabel, reviewLabel, restartLabel, backLabel, nextLabel, finishReviewLabel, reviewProgressFormat;
        public string completionProgressLabel;
        public bool returnToSelectionOnEnd;
        public string endedTitle;
        [TextArea(3, 6)] public string completedMessage, endedMessage, facilitatorPrompt;
        public ReviewIdea[] ideas;
        public bool Validate(out string reason)
        {
            reason = "Ending content needs labels, messages and at least one review idea.";
            if (ideas == null || ideas.Length == 0 || string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(completedMessage) ||
                string.IsNullOrWhiteSpace(endLabel) || string.IsNullOrWhiteSpace(reviewLabel) || string.IsNullOrWhiteSpace(restartLabel) ||
                string.IsNullOrWhiteSpace(backLabel) || string.IsNullOrWhiteSpace(nextLabel) || string.IsNullOrWhiteSpace(finishReviewLabel) ||
                string.IsNullOrWhiteSpace(reviewProgressFormat) || string.IsNullOrWhiteSpace(endedTitle) || string.IsNullOrWhiteSpace(endedMessage))
                return false;
            foreach (var idea in ideas)
                if (idea == null || string.IsNullOrWhiteSpace(idea.title) || string.IsNullOrWhiteSpace(idea.explanation))
                    return false;
            reason = null;
            return true;
        }
    }
}
