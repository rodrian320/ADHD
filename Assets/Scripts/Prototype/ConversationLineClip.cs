using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace ClassroomPrototype
{
    // Text stays in the conversation resource; clip position and length belong to Timeline.
    public sealed class ConversationLineClip : PlayableAsset, ITimelineClipAsset
    {
        public ClassroomConversation conversation;
        [Min(0)] public int lineIndex;
        public ConversationLine Line => conversation != null && conversation.introduction != null &&
            lineIndex >= 0 && lineIndex < conversation.introduction.Length ? conversation.introduction[lineIndex] : null;
        public ClipCaps clipCaps => ClipCaps.None;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<ConversationLineBehaviour>.Create(graph);
            playable.GetBehaviour().clip = this;
            return playable;
        }
    }

    public sealed class ConversationLineBehaviour : PlayableBehaviour
    {
        public ConversationLineClip clip;
    }
}
