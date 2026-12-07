using UnityEngine;

namespace ClassroomPrototype
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class ClassroomComicLook : MonoBehaviour
    {
        public enum LookStyle
        {
            Original = 0, Comic = 1
        }
        [Tooltip("Comic combines warm interior grading with comic outlines and shading. Original disables the effect.")]
        public LookStyle style = LookStyle.Comic;
        [Header("Comic settings")]
        [Range(0, 1)] public float strength = .8f;
        [Range(0, 1)] public float inkStrength = .44f;
        [Range(.5f, 2)] public float lineWidth = 1;
        [Range(0, 1)] public float shadingBands = .35f;
        [Range(1, 1.3f)] public float saturation = 1.08f;
        [Header("Warm grading")]
        [Range(0, 1)] public float warmth = .65f;
        public static ClassroomComicLook Active
        {
            get; private set;
        }
        private void OnEnable() => Active = this;
        private void OnDisable()
        {
            if (Active == this)
                Active = null;
        }
    }
}
