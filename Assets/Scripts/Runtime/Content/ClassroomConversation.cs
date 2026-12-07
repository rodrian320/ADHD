using System;
using UnityEngine;

namespace ClassroomPrototype
{
    public enum ConversationPose
    {
        Neutral, Hesitant, Withdrawn, Relieved, Writing, LookingAway
    }
    public enum ConversationSpeaker
    {
        Aaron, Teacher
    }
    public enum ConversationMode
    {
        Choice, Linear
    }
    public enum ConversationAction
    {
        None, ReturnToPage, Leave, Nod
    }

    [Serializable]
    public sealed class ConversationLine
    {
        public string speaker;
        public ConversationSpeaker role;
        [TextArea(2, 4)] public string text;
        public AudioClip voice;
        public ConversationPose pose;
        public bool thought;
        [Tooltip("Text-only placeholder duration; zero estimates from the text length."), Min(0)]
        public float seconds;
        [Min(0)] public float pauseBeforeSeconds, holdAfterSeconds;
    }

    [Serializable]
    public sealed class ConversationResponse
    {
        public string id;
        [TextArea(2, 4)] public string text;
        public AudioClip teacherVoice;
        [TextArea(2, 3), Tooltip("Optional short card text. The full response above is still spoken after selection.")]
        public string choiceText;
        public ConversationLine[] consequence = Array.Empty<ConversationLine>();
        public ConversationPose finalPose;
        public string explanationTitle;
        [TextArea(4, 8)] public string explanation;
        public bool allowsProgress;
        public string difficultyLabel;
        [Tooltip("Optional concise tag for the explanation screen. The full difficulty label is retained above.")]
        public string primaryDifficultyLabel;
        public ConversationAction endAction;
        [Min(0)] public float reactionSeconds;
    }

    [CreateAssetMenu(menuName = "Open Tabs/Conversation", fileName = "ClassroomConversation")]
    public sealed class ClassroomConversation : ScriptableObject
    {
        [HideInInspector] public int schemaVersion;
        public string conversationId;
        public string difficultyLabel;
        public ConversationMode mode;
        public bool randomizeResponses;
        [TextArea] public string retryPrompt;
        [Tooltip("Optional Timeline for a linear introduction. Timing, animation and audio are authored in the sequence.")]
        public ConversationSequence introductionSequence;
        public ConversationLine[] introduction = Array.Empty<ConversationLine>();
        public ConversationResponse[] responses = Array.Empty<ConversationResponse>();
        [Min(.5f)] public float minimumTextSeconds = 3;
        [Min(1)] public float charactersPerSecond = 14;
        [Min(0)] public float audioReadingHoldSeconds = .25f;
        [Min(0)] public float minimumAdvanceSeconds = .25f;

        public bool Validate(out string reason)
        {
            reason = "A conversation needs an ID, introduction and two to four responses.";
            if (string.IsNullOrWhiteSpace(conversationId) || introduction == null || introduction.Length == 0)
                return false;
            foreach (var line in introduction)
                if (!ValidLine(line))
                    return false;
            if (introductionSequence != null && !introductionSequence.Validate(this, out reason))
                return false;
            if (mode == ConversationMode.Linear)
            {
                reason = string.Empty;
                return true;
            }
            if (responses == null || responses.Length < 2 || responses.Length > 4)
                return false;
            bool canContinue = false, canReplay = false;
            for (int i = 0; i < responses.Length; i++)
            {
                var response = responses[i];
                reason = "Each response needs a unique ID, text, consequence and explanation.";
                if (response == null || string.IsNullOrWhiteSpace(response.id) || string.IsNullOrWhiteSpace(response.text) ||
                    response.consequence == null || response.consequence.Length == 0 || string.IsNullOrWhiteSpace(response.explanationTitle) ||
                    string.IsNullOrWhiteSpace(response.explanation))
                    return false;
                for (int previous = 0; previous < i; previous++)
                    if (responses[previous].id == response.id)
                        return false;
                foreach (var line in response.consequence)
                    if (!ValidLine(line))
                        return false;
                canContinue |= response.allowsProgress;
                canReplay |= !response.allowsProgress;
            }
            reason = "The conversation needs both a replay path and a path to continue.";
            if (!canContinue || !canReplay)
                return false;
            reason = "";
            return true;
        }
        private static bool ValidLine(ConversationLine line) => line != null && !string.IsNullOrWhiteSpace(line.speaker) && !string.IsNullOrWhiteSpace(line.text);
    }
}
