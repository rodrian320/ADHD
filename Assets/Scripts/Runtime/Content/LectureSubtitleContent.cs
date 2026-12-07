using System;
using UnityEngine;

namespace ClassroomPrototype
{
    [CreateAssetMenu(menuName = "Open Tabs/Lecture subtitles")]
    public sealed class LectureSubtitleContent : ScriptableObject
    {
        public AudioClip clip;
        [HideInInspector] public int schemaVersion;
        public StimulusSubtitle[] lines = Array.Empty<StimulusSubtitle>();
        public bool Validate(out string reason)
        {
            reason = "Lecture subtitles need a recording and ordered, non-overlapping sentences.";
            if (clip == null || lines == null || lines.Length == 0)
                return false;
            float end = 0;
            foreach (var line in lines)
            {
                if (line == null || string.IsNullOrWhiteSpace(line.speaker) || string.IsNullOrWhiteSpace(line.text) ||
                    line.startSeconds < end || line.endSeconds <= line.startSeconds || line.endSeconds > clip.length + .01f)
                    return false;
                end = line.endSeconds;
            }
            reason = string.Empty;
            return true;
        }
    }
}
