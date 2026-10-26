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

        private Transform target;
        private float duration;
        private float maximumSpeed;
        private float maximumAngle;
        private float elapsed;

        public bool IsPulling { get; private set; }
        public float Elapsed => elapsed;
        public float AppliedAngle { get; private set; }

        public void Begin(Transform stimulus, float seconds, float degreesPerSecond, float angleLimit)
        {
            target = stimulus;
            duration = Mathf.Max(0.1f, seconds);
            maximumSpeed = Mathf.Clamp(degreesPerSecond, 1f, 45f);
            maximumAngle = Mathf.Clamp(angleLimit, 0f, 90f);
            elapsed = AppliedAngle = 0f;
            IsPulling = target != null && attentionOffset != null && viewCamera != null;
        }

        public void Cancel()
        {
            IsPulling = false;
            target = null;
        }

        private void LateUpdate()
        {
            if (!IsPulling || session == null || !session.IsRunning)
                return;
            if (target == null)
            {
                Cancel();
                return;
            }

            float progress = Mathf.Clamp01(elapsed / duration);
            float envelope = Mathf.SmoothStep(0, 1, Mathf.Min(progress, 1 - progress) / 0.2f);
            Vector3 direction = Vector3.ProjectOnPlane(target.position - viewCamera.transform.position, Vector3.up);
            Vector3 forward = Vector3.ProjectOnPlane(viewCamera.transform.forward, Vector3.up);
            if (direction.sqrMagnitude > 0.001f && forward.sqrMagnitude > 0.001f)
            {
                float error = Vector3.SignedAngle(forward, direction, Vector3.up);
                // A frame hitch must not create one large camera movement.
                float stepLimit = maximumSpeed * envelope * Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                stepLimit = Mathf.Min(stepLimit, Mathf.Max(0, maximumAngle - AppliedAngle));
                float step = Mathf.Clamp(error, -stepLimit, stepLimit);
                attentionOffset.localRotation = Quaternion.AngleAxis(step, Vector3.up) * attentionOffset.localRotation;
                AppliedAngle += Mathf.Abs(step);
            }

            elapsed += Time.unscaledDeltaTime;
            if (elapsed >= duration)
                Cancel();
        }

        private void OnDisable() => Cancel();
    }
}
