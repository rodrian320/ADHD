using UnityEngine;

namespace ClassroomPrototype
{
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public sealed class AttentionPullController : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;
        [SerializeField] private HomeworkLessonPlayer homework;
        [SerializeField] private Transform attentionOffset;
        [SerializeField] private Camera viewCamera;

        private Transform target;
        private float duration;
        private float maximumSpeed;
        private float maximumAngle;
        private float elapsed;
        private bool guideVertically;
        [SerializeField] private ClassroomViewController look;
        // Separate from the retired VR-era speed multiplier; Desktop starts at the phone timing.
        [SerializeField, Range(.1f, 1f)] private float desktopSpeedMultiplier = 1f;
        private DesktopLookController desktop;
        public float DurationFor(float seconds) => Mathf.Max(.1f, seconds) / Mathf.Clamp(desktopSpeedMultiplier, .1f, 1f);
        private bool CanPull => look != null && !look.IsHeadTracked && look.AllowsScriptedRotation
            && look.ViewCamera != null && look.ViewCamera.GetComponent<DesktopLookController>() != null;
        private float appliedPitch;

        public bool IsPulling
        {
            get; private set;
        }
        public float Elapsed => elapsed;
        public float AppliedAngle
        {
            get; private set;
        }

        public void Begin(Transform stimulus, float seconds, float degreesPerSecond, float angleLimit, bool vertical = false)
        {
            Cancel();
            if (!CanPull)
                return;
            viewCamera = look.ViewCamera;
            desktop = viewCamera.GetComponent<DesktopLookController>();
            attentionOffset = desktop.AttentionOffset;
            enabled = true;
            target = stimulus;
            duration = DurationFor(seconds);
            maximumSpeed = Mathf.Clamp(degreesPerSecond, 1f, 180f) * Mathf.Clamp(desktopSpeedMultiplier, .1f, 1f);
            maximumAngle = Mathf.Clamp(angleLimit, 0f, 180f);
            elapsed = AppliedAngle = 0f;
            appliedPitch = 0;
            guideVertically = vertical;
            IsPulling = target != null && attentionOffset != null && viewCamera != null;
        }

        public void Cancel()
        {
            IsPulling = false;
            target = null;
        }

        private void LateUpdate()
        {
            if (!CanPull)
            {
                Cancel();
                return;
            }
            if (!IsPulling || session == null || (!session.IsRunning && (homework == null || !homework.IsPresenting)))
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
                stepLimit *= Mathf.Clamp(Mathf.Abs(error) / 20f, 0.2f, 1f);
                stepLimit = Mathf.Min(stepLimit, Mathf.Max(0, maximumAngle - AppliedAngle));
                float step = Mathf.Clamp(error, -stepLimit, stepLimit);
                attentionOffset.localRotation = Quaternion.AngleAxis(step, Vector3.up) * attentionOffset.localRotation;
                AppliedAngle += Mathf.Abs(step);
            }

            if (guideVertically && desktop != null)
            {
                Vector3 toTarget = (target.position - viewCamera.transform.position).normalized;
                float desiredPitch = -Mathf.Asin(Mathf.Clamp(toTarget.y, -1, 1)) * Mathf.Rad2Deg;
                float currentPitch = -Mathf.Asin(Mathf.Clamp(viewCamera.transform.forward.y, -1, 1)) * Mathf.Rad2Deg;
                float limit = Mathf.Min(maximumSpeed * envelope * Mathf.Min(Time.unscaledDeltaTime, 0.05f), Mathf.Max(0, 65 - appliedPitch));
                limit *= Mathf.Clamp(Mathf.Abs(desiredPitch - currentPitch) / 20f, 0.2f, 1f);
                float step = Mathf.Clamp(desiredPitch - currentPitch, -limit, limit);
                desktop.AddAttentionPitch(step);
                appliedPitch += Mathf.Abs(step);
            }

            elapsed += Time.unscaledDeltaTime;
            Vector3 remaining = target.position - viewCamera.transform.position;
            float errorRemaining = guideVertically
                ? Vector3.Angle(viewCamera.transform.forward, remaining)
                : Vector3.Angle(Vector3.ProjectOnPlane(viewCamera.transform.forward, Vector3.up), Vector3.ProjectOnPlane(remaining, Vector3.up));
            if (elapsed >= duration || (elapsed >= 0.1f && errorRemaining <= 0.75f))
                Cancel();
        }

        private void OnDisable() => Cancel();
    }
}
