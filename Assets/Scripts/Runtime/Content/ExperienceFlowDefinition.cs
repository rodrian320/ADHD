using System;
using System.Collections.Generic;
using UnityEngine;

namespace ClassroomPrototype
{
    public enum FlowStepKind
    {
        Conversation, Quiz, Card, Reflection
    }
    [Serializable]
    public sealed class ExperienceFlowStep
    {
        public ExperienceFlowController.FlowStage stage, next;
        public FlowStepKind kind;
        public string heading;
        [TextArea(3, 8)] public string body;
        public string action;
        public bool meetingContext, replayTransition, studentContext;
        [Min(0)] public float autoAdvanceSeconds, captionFadeSeconds;
        public bool startLectureUnderCover;
        public bool fadeOnlyTransition;
        public ClassroomConversation conversation;
        public ClassroomQuiz quiz;
        public ReflectionContent reflection;
    }
    [Serializable]
    public sealed class FlowStageLabel
    {
        public ExperienceFlowController.FlowStage stage;
        public string text;
    }
    [CreateAssetMenu(menuName = "Open Tabs/Experience flow")]
    public sealed class ExperienceFlowDefinition : ScriptableObject
    {
        public string scenarioId = "classroom";
        public string contentVersion = "1";
        public bool returnToSelectionOnComplete;
        public ExperienceEndingContent endingContent;
        public ExperienceFlowController.FlowStage firstAfterClassroom;
        public ExperienceFlowController.FlowStage openingStage;
        [Tooltip("Temporary story-only version: show the ending before any quiz or reflection. Disable to restore the full flow; all chapter links and content are retained.")]
        public bool endBeforeQuiz;
        [HideInInspector] public int designRevision;
        public ExperienceFlowStep[] steps = Array.Empty<ExperienceFlowStep>();
        public FlowStageLabel[] labels = Array.Empty<FlowStageLabel>();
        public ExperienceFlowStep Get(ExperienceFlowController.FlowStage stage) => steps == null ? null : Array.Find(steps, step => step != null && step.stage == stage);
        public ExperienceFlowController.FlowStage ResolveStage(ExperienceFlowController.FlowStage stage)
        {
            var step = Get(stage);
            return endBeforeQuiz && step != null && (step.kind == FlowStepKind.Quiz || step.kind == FlowStepKind.Reflection)
                ? ExperienceFlowController.FlowStage.Completed : stage;
        }
        public string LabelFor(ExperienceFlowController.FlowStage stage)
        {
            var label = labels == null ? null : Array.Find(labels, item => item != null && item.stage == stage);
            return label != null ? label.text : stage.ToString();
        }
        public bool Validate(out string reason)
        {
            reason = "Flow steps must have unique stages and valid content.";
            if (steps == null || steps.Length == 0)
                return false;
            var stages = new HashSet<ExperienceFlowController.FlowStage>();
            var conversationIds = new HashSet<string>();
            var quizIds = new HashSet<string>();
            foreach (var step in steps)
            {
                if (step == null || !stages.Add(step.stage) || string.IsNullOrWhiteSpace(step.heading))
                    return false;
                if (step.meetingContext && step.studentContext)
                    return false;
                if (step.kind == FlowStepKind.Conversation && (step.conversation == null || !step.conversation.Validate(out _) ||
                    !conversationIds.Add(step.conversation.conversationId)))
                    return false;
                if (step.kind == FlowStepKind.Quiz && (step.quiz == null || !step.quiz.Validate(out _) || !quizIds.Add(step.quiz.quizId)))
                    return false;
                if (step.kind == FlowStepKind.Reflection && (step.reflection == null || !step.reflection.Validate(out _)))
                    return false;
            }
            if (!stages.Contains(firstAfterClassroom))
                return false;
            if (openingStage != ExperienceFlowController.FlowStage.Ready && !stages.Contains(openingStage))
                return false;
            foreach (var step in steps)
            {
                var visited = new HashSet<ExperienceFlowController.FlowStage>();
                var current = step;
                while (current != null && visited.Add(current.stage))
                {
                    if (current.next == ExperienceFlowController.FlowStage.Completed)
                        break;
                    current = Get(current.next == ExperienceFlowController.FlowStage.Classroom ? firstAfterClassroom : current.next);
                }
                if (current == null || current.next != ExperienceFlowController.FlowStage.Completed)
                {
                    reason = "Every chapter must reach Completed without a missing destination or cycle.";
                    return false;
                }
            }
            reason = null;
            return true;
        }
    }
}
