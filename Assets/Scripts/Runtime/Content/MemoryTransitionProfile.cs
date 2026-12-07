using UnityEngine;

namespace ClassroomPrototype
{
    [CreateAssetMenu(menuName = "Open Tabs/Memory transition")]
    public sealed class MemoryTransitionProfile : ScriptableObject
    {
        [Min(.1f)] public float fadeOutSeconds = 2.7f, revealSeconds = 1.7f;
        [Min(0)] public float soundLeadDelay = .45f, soundFadeSeconds = .65f;
        [Range(0, 1)] public float previewLectureGain = .18f, edgeStrength = .8f;
        [Min(0)] public float desktopPushDistance = .18f;
        [Range(0, 1)] public float desktopFocusBlend = .35f;
        public Color edgeColor = new Color(.015f, .025f, .035f, 1);
        public int coverSortingOrder = 32761;
        public Vector2 vrCanvasSize = new Vector2(4096, 4096);
        [Min(.00001f)] public float vrCanvasScale = .0002f;
        [Min(.05f)] public float vrCanvasDistance = .2f;
        [HideInInspector] public int authoringRevision;
    }
}
