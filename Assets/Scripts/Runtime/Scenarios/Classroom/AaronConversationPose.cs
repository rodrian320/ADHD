using UnityEngine;

namespace ClassroomPrototype
{
    // TEMPORARY placeholder poses for primitive-mesh pivots only; replace with rigged animations.
    [DisallowMultipleComponent]
    public sealed class AaronConversationPose : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;
        [SerializeField] private Transform body, head, leftArm, rightArm;
        [SerializeField] private Animator rigAnimator;
        [SerializeField] private Transform rigBody, rigHead, rigLeftArm, rigRightArm;
        private Quaternion rigBodyRest, rigHeadRest, rigLeftRest, rigRightRest;
        private bool rigOwned, rigWasEnabled, lineSpeaking;
        private float lineElapsed, lineSpeechSeconds;
        [SerializeField, Min(.05f)] private float blendSeconds = .55f;
        [SerializeField] private Transform exitTarget;
        [SerializeField] private Transform distractionGazeTarget;
        [SerializeField] private Transform exitWaypoint;
        [SerializeField] private GameObject writingMark;
        [SerializeField] private AaronProceduralExit proceduralExit;
        [SerializeField] private AaronSeatedFade seatedFade;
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
        private bool backgroundPose;
        private float breathingTime;
        private GameObject nameLabel;
        public ConversationPose TargetPose
        {
            get; private set;
        }
        public void SetSequenceDriven(bool value)
        {
            sequenceDriven = value;
            if (value)
                ReleaseRig();
        }
        private void OwnRig()
        {
            if (sequenceDriven || rigOwned || rigAnimator == null || rigBody == null || rigHead == null || rigLeftArm == null || rigRightArm == null)
                return;
            rigBodyRest = rigBody.localRotation;
            rigHeadRest = rigHead.localRotation;
            rigLeftRest = rigLeftArm.localRotation;
            rigRightRest = rigRightArm.localRotation;
            rigWasEnabled = rigAnimator.enabled;
            rigAnimator.enabled = false;
            rigOwned = true;
        }
        private void ReleaseRig()
        {
            if (!rigOwned)
                return;
            rigBody.localRotation = rigBodyRest;
            rigHead.localRotation = rigHeadRest;
            rigLeftArm.localRotation = rigLeftRest;
            rigRightArm.localRotation = rigRightRest;
            rigAnimator.enabled = rigWasEnabled;
            rigOwned = false;
        }
        public void BeginLine(ConversationPose pose, bool speaking, float speechSeconds)
        {
            SetPose(pose);
            lineSpeaking = speaking;
            lineElapsed = 0;
            lineSpeechSeconds = Mathf.Max(.01f, speechSeconds);
        }
        public void EndLine()
        {
            lineSpeaking = false;
        }


        private void Capture()
        {
            if (captured || body == null || head == null || leftArm == null || rightArm == null)
                return;
            bodyRest = body.localRotation;
            headRest = head.localRotation;
            leftRest = leftArm.localRotation;
            rightRest = rightArm.localRotation;
            actorRestPosition = transform.position;
            actorRestRotation = transform.rotation;
            nameLabel = transform.Find("Name")?.gameObject;
            renderers = GetComponentsInChildren<Renderer>(true);
            rendererVisibility = new bool[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
                rendererVisibility[i] = renderers[i].enabled;
            captured = true;
        }
        private void OnEnable()
        {
            Capture();
            ResetPose();
        }
        public void SetPose(ConversationPose pose)
        {
            Capture();
            OwnRig();
            TargetPose = pose;
        }
        public void ResetPose()
        {
            backgroundPose = false;
            breathingTime = 0;
            if (nameLabel != null)
                nameLabel.SetActive(true);
            if (seatedFade != null)
                seatedFade.Restore();
            if (proceduralExit != null)
                proceduralExit.Restore();
            ReleaseRig();
            lineSpeaking = false;
            lineElapsed = 0;
            frozen = false;
            action = ConversationAction.None;
            actionElapsed = 0;
            if (writingMark != null)
                writingMark.SetActive(false);
            TargetPose = ConversationPose.Neutral;
            if (!captured)
                return;
            transform.SetPositionAndRotation(actorRestPosition, actorRestRotation);
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null)
                    renderers[i].enabled = rendererVisibility[i];
            body.localRotation = bodyRest;
            head.localRotation = headRest;
            leftArm.localRotation = leftRest;
            rightArm.localRotation = rightRest;
        }
        public void SetFrozen(bool value) => frozen = value;
        public void SetBackgroundPose(ConversationPose pose)
        {
            ResetPose();
            SetPose(pose);
            backgroundPose = true;
            if (nameLabel != null)
                nameLabel.SetActive(false);
        }
        public void PlayAction(ConversationAction next, float seconds)
        {
            Capture();
            OwnRig();
            action = next;
            actionElapsed = 0;
            actionDuration = Mathf.Max(.01f, seconds);
            if (next == ConversationAction.Leave)
            {
                if (seatedFade != null)
                    seatedFade.Begin();
                else if (proceduralExit != null && exitTarget != null)
                    proceduralExit.Begin(exitWaypoint, exitTarget, actionDuration);
            }
            if (next == ConversationAction.ReturnToPage)
            {
                SetPose(ConversationPose.Writing);
                if (writingMark != null)
                    writingMark.SetActive(true);
            }
        }
        public void FinishAction()
        {
            if (action == ConversationAction.Leave)
            {
                if (seatedFade != null)
                    seatedFade.Sample(actionDuration, actionDuration);
                else if (proceduralExit != null)
                    proceduralExit.Sample(actionDuration);
                foreach (var item in renderers)
                    if (item != null)
                        item.enabled = false;
            }
            action = ConversationAction.None;
        }
        private void LateUpdate()
        {
            if (sequenceDriven || !captured || frozen || session == null || session.IsPaused || session.IsDeveloperMenuOpen || session.IsTransitioning || session.IsSettingsOpen)
                return;
            if (action == ConversationAction.Leave)
            {
                actionElapsed += Time.unscaledDeltaTime;
                if (seatedFade != null)
                    seatedFade.Sample(actionElapsed, actionDuration);
                else if (proceduralExit != null)
                    proceduralExit.Sample(actionElapsed);
                if (actionElapsed >= actionDuration)
                    FinishAction();
                return;
            }
            Vector3 b = Vector3.zero, h = Vector3.zero, l = Vector3.zero, r = Vector3.zero;
            switch (TargetPose)
            {
                case ConversationPose.Hesitant:
                    h = new Vector3(-5, 10, 0);
                    b.y = -3;
                    break;
                case ConversationPose.Withdrawn:
                    h = new Vector3(-20, 17, -3);
                    b = new Vector3(-6, -4, 0);
                    break;
                case ConversationPose.Relieved:
                    h = new Vector3(2, -3, 0);
                    break;
                case ConversationPose.LookingAway:
                    Vector3 direction = distractionGazeTarget != null ? transform.InverseTransformDirection(distractionGazeTarget.position - head.position) : Vector3.right;
                    h = new Vector3(-3, Mathf.Clamp(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, -65, 65), 0);
                    b.y = h.y * .08f;
                    break;
                case ConversationPose.Writing:
                    h.x = -21;
                    b.x = -6;
                    l = new Vector3(48, 0, -5);
                    r = new Vector3(60, 0, 7);
                    break;
            }
            // A single restrained acknowledgement, then retain the authored final pose.
            if (action == ConversationAction.Nod)
            {
                actionElapsed += Time.unscaledDeltaTime;
                float nodDuration = Mathf.Min(.85f, actionDuration);
                if (actionElapsed < nodDuration)
                    h.x -= Mathf.Sin(Mathf.PI * actionElapsed / nodDuration) * 7f;
            }
            float blend = 1 - Mathf.Exp(-5 * Mathf.Min(Time.unscaledDeltaTime, .05f) / Mathf.Max(.05f, blendSeconds));
            body.localRotation = Quaternion.Slerp(body.localRotation, bodyRest * Quaternion.Euler(b), blend);
            head.localRotation = Quaternion.Slerp(head.localRotation, headRest * Quaternion.Euler(h), blend);
            leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, leftRest * Quaternion.Euler(l), blend);
            rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, rightRest * Quaternion.Euler(r), blend);
            if (rigOwned)
            {
                if (backgroundPose)
                    breathingTime += Mathf.Min(Time.unscaledDeltaTime, .05f);
                float breath = backgroundPose ? Mathf.Sin(breathingTime * Mathf.PI * 2 / 4.5f) * .55f : 0;
                lineElapsed += Time.unscaledDeltaTime;
                float speech = lineSpeaking && lineElapsed < lineSpeechSeconds
                    ? Mathf.SmoothStep(0, 1, lineElapsed / .25f) * Mathf.Clamp01((lineSpeechSeconds - lineElapsed) / .3f) : 0;
                var nod = new Vector3(Mathf.Sin(lineElapsed * 3.1f) * 2.2f, Mathf.Sin(lineElapsed * 1.2f) * 2.5f, 0) * speech;
                rigBody.localRotation = Quaternion.Slerp(rigBody.localRotation, rigBodyRest * Quaternion.Euler(b * .35f + Vector3.right * breath), blend);
                rigHead.localRotation = Quaternion.Slerp(rigHead.localRotation, rigHeadRest * Quaternion.Euler(h * .65f + nod), blend);
                rigLeftArm.localRotation = Quaternion.Slerp(rigLeftArm.localRotation, rigLeftRest * Quaternion.Euler(Mathf.Clamp(l.x * .12f, -8, 8), 0, 0), blend);
                rigRightArm.localRotation = Quaternion.Slerp(rigRightArm.localRotation, rigRightRest * Quaternion.Euler(Mathf.Clamp(r.x * .12f, -8, 8) + Mathf.Sin(lineElapsed * 2.2f) * 3 * speech, 0, 0), blend);
            }
        }
        private void OnDisable() => ResetPose();
    }
}
