using UnityEngine;

namespace ClassroomPrototype
{
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public sealed class AttentionPullController : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;
        [SerializeField] private Transform attentionOffset;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private ClassroomViewController look;
        [SerializeField, Range(.1f, 1f)] private float speedMultiplier = 1f;

        // Retained only so historical scene builders can still bind their serialized references.
        // All attention-driven camera movement has been removed, including the legacy fallback.
        public bool IsPulling => false;
        public float Elapsed => 0;
        public float AppliedAngle => 0;
        public float DurationFor(float seconds) => Mathf.Max(.1f, seconds) / Mathf.Clamp(speedMultiplier, .1f, 1f);

        public void Begin(Transform stimulus, float seconds, float degreesPerSecond, float angleLimit, bool vertical = false)
        {
            // Intentionally inert, even if an old tool enables this component or calls Begin.
        }

        public void Cancel()
        {
        }

        private void OnDisable() => Cancel();
    }
}
