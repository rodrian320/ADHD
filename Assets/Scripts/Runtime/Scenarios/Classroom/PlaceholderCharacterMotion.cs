using UnityEngine;

namespace ClassroomPrototype
{
    // TEMPORARY placeholder motion for separate primitive meshes; replace with rigged animations.
    [DisallowMultipleComponent]
    public sealed class PlaceholderCharacterMotion : MonoBehaviour
    {
        public enum CharacterRole
        {
            Teacher, TalkingStudent, TalkingFriend, FocusedStudent, SneezingStudent, QuietStudent
        }

        [SerializeField] private CharacterRole role;
        [SerializeField] private PrototypeSession session;
        [SerializeField] private ClassroomOpeningSequence opening;
        [SerializeField] private AudioSource speech;
        [SerializeField] private AudioSource greeting;
        [SerializeField] private AudioSource dialogue;
        [SerializeField] private Transform upperBody;
        [SerializeField] private Transform head;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField, Range(0, 2)] private float motionAmount = 1;
        [SerializeField] private float phaseOffset;
        [SerializeField] private Transform seatedFacingRoot;
        [SerializeField] private float conversationYaw;
        [SerializeField, Min(1)] private float turnDegreesPerSecond = 120;

        private Quaternion bodyRest, headRest, leftRest, rightRest;
        private Vector3 bodyPosition;
        private float elapsed, activity;
        private bool captured;
        private Quaternion seatedRest;
        private float conversationTime, conversationSilence, conversationBlend, conversationArmBlend;
        private bool IsConversation => role == CharacterRole.TalkingStudent || role == CharacterRole.TalkingFriend;
        private float ConversationAngle => role == CharacterRole.TalkingStudent ? 72f : 52f;
        public bool IsSpeaking => (speech != null && speech.isPlaying) || (greeting != null && greeting.isPlaying)
            || (dialogue != null && dialogue.isPlaying);
        public float ConversationArmProgress => Mathf.SmoothStep(0, 1, conversationArmBlend);
        public float ConversationTurnProgress => Mathf.Clamp01(ConversationTurnDegrees / (IsConversation ? ConversationAngle : 60f));

        public float ConversationTurnDegrees => seatedFacingRoot != null
            ? Quaternion.Angle(seatedRest, seatedFacingRoot.localRotation) : 0;

        private void OnEnable()
        {
            if (!captured && upperBody != null && head != null && leftArm != null && rightArm != null)
            {
                bodyRest = upperBody.localRotation;
                headRest = head.localRotation;
                leftRest = leftArm.localRotation;
                rightRest = rightArm.localRotation;
                bodyPosition = upperBody.localPosition;
                captured = true;
                if (seatedFacingRoot != null)
                    seatedRest = seatedFacingRoot.localRotation;
            }
            if (session != null)
            {
                session.SessionEnded += ResetPose;
                session.ClassroomExited += ResetPose;
                session.SessionStarted += ResetPose;
            }
        }

        private void LateUpdate()
        {
            if (!captured || session == null)
                return;
            bool inOpening = session.IsOpening && opening != null && !opening.IsPaused;
            if (!session.IsRunning && !(inOpening && role == CharacterRole.Teacher))
                return;

            float delta = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            elapsed += delta;
            bool performing = role == CharacterRole.FocusedStudent ||
                (speech != null && speech.isPlaying) || (greeting != null && greeting.isPlaying) || (dialogue != null && dialogue.isPlaying);
            if (IsConversation)
            {
                performing = AdvanceConversationFacing(performing, delta);
            }
            if (seatedFacingRoot != null && !IsConversation)
            {
                var target = Quaternion.Euler(0, conversationYaw, 0);
                seatedFacingRoot.localRotation = Quaternion.RotateTowards(seatedFacingRoot.localRotation,
                    performing ? target : seatedRest, turnDegreesPerSecond * delta);
            }
            activity = Mathf.MoveTowards(activity, performing ? 1 : 0, delta * 2);
            float time = elapsed + phaseOffset;
            float amount = motionAmount;
            float active = activity * amount;
            float settle = Mathf.Clamp01(elapsed * 2);
            float breath = Mathf.Sin(time * 1.65f) * amount * settle;
            Vector3 bodyAngles = new Vector3(0, 0, breath * 0.55f);
            Vector3 headAngles = new Vector3(breath * 0.8f, 0, 0);
            Vector3 leftAngles = Vector3.zero;
            Vector3 rightAngles = Vector3.zero;

            switch (role)
            {
                case CharacterRole.Teacher:
                    bodyAngles.y = Mathf.Sin(time * 0.7f) * 3 * active;
                    headAngles += new Vector3(Mathf.Sin(time * 2.1f) * 2, Mathf.Sin(time * 0.9f) * 5, 0) * active;
                    leftAngles = new Vector3(15 + 12 * Mathf.Sin(time * 1.4f), 0, -10) * active;
                    rightAngles = new Vector3(35 + 18 * Mathf.Sin(time * 1.4f + 1.2f), 0, 16) * active;
                    break;
                case CharacterRole.TalkingStudent:
                case CharacterRole.TalkingFriend:
                    float side = role == CharacterRole.TalkingStudent ? 1 : -1;
                    bodyAngles.y = side * (5 + 2 * Mathf.Sin(time)) * active;
                    headAngles += new Vector3(4 * Mathf.Sin(time * 2.8f), side * 10, 2 * Mathf.Sin(time * 1.2f)) * active;
                    leftAngles = new Vector3(22 + 12 * Mathf.Sin(time * 2), 0, -8) * active;
                    rightAngles = new Vector3(12 + 8 * Mathf.Sin(time * 1.7f), 0, 7) * active;
                    break;
                case CharacterRole.FocusedStudent:
                    if (dialogue != null && dialogue.isPlaying)
                    {
                        headAngles.x = Mathf.Sin(time * 5) * 6;
                        rightAngles.x = 65;
                        break;
                    }
                    headAngles += new Vector3(-12 + 1.5f * Mathf.Sin(time * 1.1f), 0, 0) * active;
                    leftAngles = new Vector3(48, 0, -5) * active;
                    rightAngles = new Vector3(60 + 2.5f * Mathf.Sin(time * 4.5f), 2 * Mathf.Sin(time * 3), 7) * active;
                    break;
                case CharacterRole.SneezingStudent:
                    float sneeze = speech != null && speech.isPlaying ? Mathf.Sin(Mathf.Clamp01((speech.time - 0.2f) / 0.8f) * Mathf.PI) : 0;
                    bodyAngles.x = -12 * sneeze;
                    headAngles.x = -22 * sneeze;
                    rightAngles = new Vector3(105, -15, 30) * sneeze;
                    break;
            }

            upperBody.localPosition = bodyPosition + Vector3.up * (breath * 0.003f);
            upperBody.localRotation = bodyRest * Quaternion.Euler(bodyAngles);
            head.localRotation = headRest * Quaternion.Euler(headAngles);
            leftArm.localRotation = leftRest * Quaternion.Euler(leftAngles);
            rightArm.localRotation = rightRest * Quaternion.Euler(rightAngles);
        }

        // Shared audio starts the event, but each participant has a separate reaction and return.
        private bool AdvanceConversationFacing(bool speaking, float delta)
        {
            bool responding = role == CharacterRole.TalkingFriend;
            conversationTime = speaking ? conversationTime + delta : 0;
            conversationSilence = speaking ? 0 : conversationSilence + delta;
            bool facingPartner = speaking
                ? conversationTime >= (responding ? .82f : .12f)
                : conversationBlend > 0 && conversationSilence < (responding ? .65f : .15f);
            float duration = facingPartner ? (responding ? 1.35f : 1.15f)
                : (responding ? 1.4f : 1.25f);
            conversationBlend = Mathf.MoveTowards(conversationBlend, facingPartner ? 1 : 0, delta / duration);
            // Hands clear the desk promptly; on return, wait until the torso faces the desk.
            bool armsDown = facingPartner || conversationBlend > .45f;
            conversationArmBlend = Mathf.MoveTowards(conversationArmBlend, armsDown ? 1 : 0,
                delta / (armsDown ? .55f : .50f));
            if (seatedFacingRoot != null)
            {
                float direction = Mathf.Sign(Mathf.DeltaAngle(seatedRest.eulerAngles.y, conversationYaw));
                float eased = Mathf.SmoothStep(0, 1, conversationBlend);
                seatedFacingRoot.localRotation = seatedRest * Quaternion.Euler(0, direction * ConversationAngle * eased, 0);
            }
            return facingPartner;
        }

        private void ResetPose()
        {
            elapsed = activity = conversationTime = conversationSilence = conversationBlend = conversationArmBlend = 0;
            if (!captured)
                return;
            if (seatedFacingRoot != null)
                seatedFacingRoot.localRotation = seatedRest;
            if (upperBody != null)
            {
                upperBody.localPosition = bodyPosition;
                upperBody.localRotation = bodyRest;
            }
            if (head != null)
                head.localRotation = headRest;
            if (leftArm != null)
                leftArm.localRotation = leftRest;
            if (rightArm != null)
                rightArm.localRotation = rightRest;
        }

        private void OnDisable()
        {
            if (session != null)
            {
                session.SessionEnded -= ResetPose;
                session.ClassroomExited -= ResetPose;
                session.SessionStarted -= ResetPose;
            }
            ResetPose();
        }
    }
}
