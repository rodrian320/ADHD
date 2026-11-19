using UnityEngine;

namespace ClassroomPrototype
{
    [CreateAssetMenu(menuName = "Open Tabs/Interface text")]
    public sealed class ExperienceUIContent : ScriptableObject
    {
        [HideInInspector] public int schemaVersion;
        public string begin, continueAction, retry, nextLine, nextQuestion, restart, pauseAction;
        public string pausedTitle, endedTitle;
        [TextArea] public string pausedMessage, canPauseMessage, openingHint;
        public string chooseResponse, teacherName, correctFeedback, incorrectFeedback, humming;
        public string replayHeading, replayAction;
        [TextArea] public string replayPrompt;
        [Tooltip("{0}: selected answer, {1}: explanation"), TextArea] public string answerFeedbackFormat;
        [Tooltip("{0}: quiz title, {1}: current question, {2}: total questions")] public string questionProgressFormat;
        public string recenterSeat;
        [TextArea] public string desktopIntroduction, vrIntroduction, desktopEnd, vrEnd;
        public string desktopHint, vrHint, connectingHint;
        public string phoneMotionHint, phoneStartingHint, phoneDesktopHint;
    }
}
