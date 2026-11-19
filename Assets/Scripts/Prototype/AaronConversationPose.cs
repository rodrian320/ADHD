using UnityEngine;

namespace ClassroomPrototype
{
    // TEMPORARY placeholder poses for primitive-mesh pivots only; replace with rigged animations.
    [DisallowMultipleComponent]
    public sealed class AaronConversationPose : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;
        [SerializeField] private Transform body, head, leftArm, rightArm;
        [SerializeField, Min(.05f)] private float blendSeconds = .55f;
        [SerializeField] private Transform exitTarget;
        [SerializeField] private Transform exitWaypoint;
        [SerializeField] private GameObject writingMark;
        [SerializeField, Min(0)] private float standingRise = .25f;
        private Quaternion bodyRest, headRest, leftRest, rightRest;
        private Vector3 actorRestPosition;
        private Quaternion actorRestRotation;
        private Renderer[] renderers;
        private bool[] rendererVisibility;
        private bool frozen;
        private ConversationAction action;
        private float actionElapsed, actionDuration;
        private bool captured;
        private bool sequenceDriven;
        public ConversationPose TargetPose { get; private set; }
        public void SetSequenceDriven(bool value) => sequenceDriven = value;

        private void Capture()
        {
            if (captured || body == null || head == null || leftArm == null || rightArm == null) return;
            bodyRest = body.localRotation; headRest = head.localRotation;
            leftRest = leftArm.localRotation; rightRest = rightArm.localRotation;
            actorRestPosition = transform.position; actorRestRotation = transform.rotation;
            renderers = GetComponentsInChildren<Renderer>(true);
            rendererVisibility = new bool[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) rendererVisibility[i] = renderers[i].enabled;
            captured = true;
        }
        private void OnEnable() { Capture(); ResetPose(); }
        public void SetPose(ConversationPose pose) { Capture(); TargetPose = pose; }
        public void ResetPose()
        {
            frozen = false; action = ConversationAction.None; actionElapsed = 0;
            if (writingMark != null) writingMark.SetActive(false);
            TargetPose = ConversationPose.Neutral;
            if (!captured) return;
            transform.SetPositionAndRotation(actorRestPosition, actorRestRotation);
            for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].enabled = rendererVisibility[i];
            body.localRotation = bodyRest; head.localRotation = headRest;
            leftArm.localRotation = leftRest; rightArm.localRotation = rightRest;
        }
        public void SetFrozen(bool value) => frozen = value;
        public void PlayAction(ConversationAction next, float seconds)
        {
            action = next; actionElapsed = 0; actionDuration = Mathf.Max(.01f, seconds);
            if (next == ConversationAction.ReturnToPage)
            {
                SetPose(ConversationPose.Writing);
                if (writingMark != null) writingMark.SetActive(true);
            }
        }
        public void FinishAction()
        {
            if (action == ConversationAction.Leave && exitTarget != null)
            {
                transform.position = exitTarget.position;
                foreach (var item in renderers) if (item != null) item.enabled = false;
            }
            action = ConversationAction.None;
        }
        private void LateUpdate()
        {
            if (sequenceDriven || !captured || frozen || session == null || session.IsPaused || session.IsDeveloperMenuOpen || session.IsTransitioning || session.IsSettingsOpen) return;
            if (action == ConversationAction.Leave && exitTarget != null)
            {
                actionElapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(actionElapsed / actionDuration);
                Vector3 destination = exitWaypoint == null ? Vector3.Lerp(actorRestPosition, exitTarget.position, progress) :
                    progress < .35f ? Vector3.Lerp(actorRestPosition, exitWaypoint.position, progress / .35f) : Vector3.Lerp(exitWaypoint.position, exitTarget.position, (progress - .35f) / .65f);
                transform.position = destination + Vector3.up * standingRise * Mathf.Sin(progress * Mathf.PI);
                Vector3 direction = Vector3.ProjectOnPlane(exitTarget.position - actorRestPosition, Vector3.up);
                if (direction.sqrMagnitude > .01f) transform.rotation = Quaternion.Slerp(actorRestRotation, Quaternion.LookRotation(direction), Mathf.Clamp01(progress * 3));
                if (progress >= 1) FinishAction();
            }
            Vector3 b = Vector3.zero, h = Vector3.zero, l = Vector3.zero, r = Vector3.zero;
            switch (TargetPose)
            {
                case ConversationPose.Hesitant: h = new Vector3(-5, 10, 0); b.y = -3; break;
                case ConversationPose.Withdrawn: h = new Vector3(-20, 17, -3); b = new Vector3(-6, -4, 0); break;
                case ConversationPose.Relieved: h = new Vector3(2, -3, 0); break;
                case ConversationPose.Writing:
                    h.x = -21; b.x = -6; l = new Vector3(48, 0, -5); r = new Vector3(60, 0, 7); break;
            }
            float blend = 1 - Mathf.Exp(-5 * Mathf.Min(Time.unscaledDeltaTime, .05f) / Mathf.Max(.05f, blendSeconds));
            body.localRotation = Quaternion.Slerp(body.localRotation, bodyRest * Quaternion.Euler(b), blend);
            head.localRotation = Quaternion.Slerp(head.localRotation, headRest * Quaternion.Euler(h), blend);
            leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, leftRest * Quaternion.Euler(l), blend);
            rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, rightRest * Quaternion.Euler(r), blend);
        }
        private void OnDisable() => ResetPose();
    }
}
