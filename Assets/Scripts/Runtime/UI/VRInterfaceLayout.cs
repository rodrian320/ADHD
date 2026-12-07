using System;
using TMPro;
using UnityEngine;

namespace ClassroomPrototype
{
    [Serializable]
    public sealed class VRRectLayout
    {
        public RectTransform target;
        public Vector2 size, position;
    }
    [Serializable]
    public sealed class VRTextLayout
    {
        public TMP_Text target;
        public float fontSize;
    }
    [CreateAssetMenu(menuName = "Open Tabs/VR interface layout")]
    public sealed class VRInterfaceLayout : ScriptableObject
    {
        public Vector2 canvasSize;
        [Min(.0001f)] public float menuScale, subtitleScale;
        public Vector2 menuAnchorMin, menuAnchorMax;
        public int menuSortingOrder, subtitleSortingOrder;
        [Min(.01f)] public float subtitleFollowSpeed, subtitleSettleAngle;
        public Vector2 subtitlePitchRange;
        [Header("Thought placement around faces and the current attention target")]
        public Vector2[] thoughtAvoidanceOffsets = {
            Vector2.zero, new Vector2(-480, 0), new Vector2(480, 0),
            new Vector2(0, -45), new Vector2(-480, -45), new Vector2(480, -45)
        };
        [Min(0)] public float protectedTargetRadius = .1f;
    }
}
