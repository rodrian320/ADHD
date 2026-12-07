using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace ClassroomPrototype
{
    [TrackColor(.25f, .65f, .7f), TrackClipType(typeof(ConversationLineClip))]
    [TrackBindingType(typeof(ClassroomConversationController))]
    public sealed class ConversationLineTrack : TrackAsset
    {
        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject owner, int inputCount) =>
            ScriptPlayable<ConversationLineMixer>.Create(graph, inputCount);

        public override void GatherProperties(PlayableDirector director, IPropertyCollector collector)
        {
            var target = director.GetGenericBinding(this) as ClassroomConversationController;
            if (target != null)
            {
                if (target.SpeakerText != null)
                    collector.AddFromName<TMP_Text>(target.SpeakerText.gameObject, "m_text");
                if (target.SubtitleText != null)
                    collector.AddFromName<TMP_Text>(target.SubtitleText.gameObject, "m_text");
            }
            base.GatherProperties(director, collector);
        }
    }

    public sealed class ConversationLineMixer : PlayableBehaviour
    {
        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            var target = playerData as ClassroomConversationController;
            if (target == null)
                return;
            for (int i = 0; i < playable.GetInputCount(); i++)
            {
                if (playable.GetInputWeight(i) <= 0)
                    continue;
                var input = (ScriptPlayable<ConversationLineBehaviour>)playable.GetInput(i);
                var clip = input.GetBehaviour().clip;
                if (clip.Line == null)
                    continue;
                target.PresentSequencedLine(clip.lineIndex, clip.Line, (float)input.GetTime());
                return;
            }
            target.PresentSequencedLine(-1, null, 0);
        }
    }
}
