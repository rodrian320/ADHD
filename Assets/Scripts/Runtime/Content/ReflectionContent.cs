using System;
using System.Collections.Generic;
using UnityEngine;

namespace ClassroomPrototype
{
    [Serializable]
    public sealed class ReflectionOption
    {
        public string id;
        [TextArea] public string text;
    }
    [Serializable]
    public sealed class ReflectionQuestion
    {
        public string id;
        [TextArea] public string prompt;
        public bool allowMultiple, optional = true;
        public ReflectionOption[] options;
    }
    [CreateAssetMenu(menuName = "Open Tabs/Reflection")]
    public sealed class ReflectionContent : ScriptableObject
    {
        public string title, progressFormat, selectedOptionFormat, nextLabel, finishLabel, skipLabel;
        [TextArea] public string singleChoiceHint, multipleChoiceHint;
        public ReflectionQuestion[] questions;
        public bool Validate(out string reason)
        {
            reason = "Reflection needs questions, unique IDs, option text and interface labels.";
            if (questions == null || questions.Length == 0 || string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(progressFormat) ||
                string.IsNullOrWhiteSpace(selectedOptionFormat) || string.IsNullOrWhiteSpace(nextLabel) || string.IsNullOrWhiteSpace(finishLabel) || string.IsNullOrWhiteSpace(skipLabel))
                return false;
            var ids = new HashSet<string>();
            foreach (var q in questions)
            {
                if (q == null || string.IsNullOrWhiteSpace(q.id) || !ids.Add(q.id) || string.IsNullOrWhiteSpace(q.prompt) || q.options == null || q.options.Length == 0)
                    return false;
                var answers = new HashSet<string>();
                foreach (var a in q.options)
                    if (a == null || string.IsNullOrWhiteSpace(a.id) || !answers.Add(a.id) || string.IsNullOrWhiteSpace(a.text))
                        return false;
            }
            reason = null;
            return true;
        }
    }
}
