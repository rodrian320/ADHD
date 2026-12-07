using System;
using UnityEngine;

namespace ClassroomPrototype
{
    [Serializable]
    public sealed class HomeworkScreenStep
    {
        [Min(0)] public float at;
        public string heading;
        [TextArea] public string working, annotation;
    }

    [Serializable]
    public sealed class HomeworkCourseCue
    {
        public string id;
        public float at, duration;
        [TextArea] public string text, board, notes;
        public AudioClip voice;
        public HomeworkScreenStep[] screenSteps = Array.Empty<HomeworkScreenStep>();
    }
    public enum HomeworkCueTarget
    {
        None, Phone, Window, Door, Clock, Binder, Notes
    }
    public enum HomeworkCueAction
    {
        None, PhoneMessage, PhoneIdle, ClockJump
    }
    [Serializable]
    public sealed class HomeworkStoryCue
    {
        public string id, speaker;
        [TextArea] public string text;
        public float at, duration;
        public float voiceDelay;
        public bool thought = true;
        public HomeworkCueTarget target;
        public HomeworkCueAction action;
        public AudioClip voice, effect;
    }
    [CreateAssetMenu(menuName = "Open Tabs/Homework lesson")]
    public sealed class HomeworkLessonDefinition : ScriptableObject
    {
        public float duration;
        public HomeworkCourseCue[] course = Array.Empty<HomeworkCourseCue>();
        public HomeworkStoryCue[] events = Array.Empty<HomeworkStoryCue>();
        public bool Validate(out string reason)
        {
            reason = "Homework needs ordered course cues, non-overlapping foreground lines and a final practice page.";
            if (duration <= 0 || course.Length == 0 || events.Length == 0)
                return false;
            float previous = -1;
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (var cue in course)
            {
                if (cue == null || !ids.Add(cue.id) || cue.at + .01f < previous || cue.duration <= 0 || cue.at + cue.duration > duration + .01f || string.IsNullOrWhiteSpace(cue.text))
                    return false;
                if (cue.voice != null && cue.voice.length > cue.duration)
                    return false;
                float lastStep = -1;
                foreach (var step in cue.screenSteps ?? Array.Empty<HomeworkScreenStep>())
                {
                    if (step == null || step.at < 0 || step.at < lastStep || step.at >= cue.duration || string.IsNullOrWhiteSpace(step.working))
                        return false;
                    lastStep = step.at;
                }
                previous = cue.at + cue.duration;
            }
            previous = 0;
            foreach (var cue in events)
            {
                if (cue == null || !ids.Add(cue.id) || cue.at + .01f < previous || cue.duration <= 0 || cue.at + cue.duration > duration + .01f || string.IsNullOrWhiteSpace(cue.text))
                    return false;
                if (cue.voiceDelay < 0 || (cue.voice != null && cue.voice.length + cue.voiceDelay > cue.duration))
                    return false;
                previous = cue.at + cue.duration;
            }
            if (course[course.Length - 1].id != "practice")
                return false;
            reason = null;
            return true;
        }
    }
}
