using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Timeline;

namespace ClassroomPrototype
{
    [CreateAssetMenu(menuName = "Open Tabs/Conversation sequence")]
    public sealed class ConversationSequence : ScriptableObject
    {
        public TimelineAsset timeline;
        public ConversationLineTrack subtitles;
        public AnimationTrack actorAnimation;
        public ActivationTrack actorVisibility;
        public AudioTrack teacherAudio, aaronAudio;

        public TimelineClip[] Lines => subtitles == null ? Array.Empty<TimelineClip>() : subtitles.GetClips().OrderBy(c => c.start).ToArray();

        public bool Validate(ClassroomConversation content, out string reason)
        {
            reason = "A conversation sequence requires a linear conversation, Timeline and subtitle/actor/audio tracks.";
            if (content == null || content.mode != ConversationMode.Linear || content.introduction == null || timeline == null ||
                subtitles == null || actorAnimation == null || actorVisibility == null || teacherAudio == null || aaronAudio == null ||
                double.IsNaN(timeline.duration) || double.IsInfinity(timeline.duration) || timeline.duration <= 0)
                return false;
            var tracks = timeline.GetOutputTracks().ToArray();
            var required = new TrackAsset[] { subtitles, actorAnimation, actorVisibility, teacherAudio, aaronAudio };
            if (required.Distinct().Count() != required.Length)
                return false;
            foreach (var track in required)
                if (!tracks.Contains(track) || track.mutedInHierarchy)
                    return false;
            var lines = Lines;
            reason = "The subtitle track must contain every introduction line once, in order, without overlap.";
            if (lines.Length != content.introduction.Length)
                return false;
            double end = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                var clip = lines[i];
                var line = clip.asset as ConversationLineClip;
                if (line == null || line.conversation != content || line.lineIndex != i || clip.duration <= 0 || clip.start < end - .0001)
                    return false;
                end = clip.end;
            }
            reason = "The Timeline end marker must cover all subtitle, animation and audio clips.";
            if (tracks.SelectMany(t => t.GetClips()).Any(c => c.end > timeline.duration + .0001))
                return false;
            reason = string.Empty;
            return true;
        }
    }
}
