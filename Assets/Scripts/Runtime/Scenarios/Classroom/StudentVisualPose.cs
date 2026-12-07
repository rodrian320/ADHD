using System;
using UnityEngine;

namespace ClassroomPrototype
{
    // Transfers the existing classroom performance onto the fallback character rig.
    [DefaultExecutionOrder(200)]
    public sealed class StudentVisualPose : MonoBehaviour
    {
        [Serializable]
        public struct Joint
        {
            public Transform source, target;
            public Quaternion sourceRest, targetRest;
            public float weight;
        }

        [SerializeField] private Transform facingSource, visual;
        [SerializeField] private Joint[] joints;
        [SerializeField] private PrototypeSession session;
        [SerializeField] private float phase;
        [SerializeField, Range(.8f, 1.8f)] private float breathingRate = 1.4f;
        public enum ListeningPose
        {
            BothHandsOnDesk, LeftHandOnDesk, RightHandOnDesk, HandsDown
        }
        [SerializeField] private ListeningPose listeningPose;
        [Header("Occasional desk writing")]
        [SerializeField] private bool idleWriting;
        [SerializeField] private Vector3 writingPaperLocal;
        [SerializeField] private Transform writingPencil;
        [SerializeField] private Joint[] writingGrip;
        private float elapsed;
        [Serializable]
        public struct SeatedArm
        {
            public Transform upper, lower, hand;
            public Quaternion upperRest, lowerRest, handRest, tableRotation;
            public Vector3 tablePoint;
            public float side;
        }
        [SerializeField] private SeatedArm[] seatedArms;
        [SerializeField] private Transform hips;
        [SerializeField] private Vector3 hipAnchor, lean, headTilt, visualRestPosition;
        [SerializeField] private Quaternion visualRestRotation;
        [SerializeField] private PlaceholderCharacterMotion motion;
        [SerializeField] private bool conversationArms;
        [SerializeField] private AudioSource rightHandGesture;

        public void ConfigureSeating(Transform pelvis, SeatedArm[] arms, Vector3 bodyLean,
            Vector3 lookTilt, PlaceholderCharacterMotion driver, bool talking, AudioSource gesture)
        {
            hips = pelvis;
            hipAnchor = transform.InverseTransformPoint(pelvis.position);
            visualRestPosition = visual.localPosition;
            visualRestRotation = visual.localRotation;
            seatedArms = arms;
            lean = bodyLean;
            headTilt = lookTilt;
            motion = driver;
            conversationArms = talking;
            rightHandGesture = gesture;
        }

        public void PreviewSeatedPose() => ApplyPose();

        public void Configure(Transform facing, Transform model, Joint[] bindings,
            PrototypeSession owner, float offset)
        {
            facingSource = facing;
            visual = model;
            joints = bindings;
            session = owner;
            phase = offset;
        }

        private void LateUpdate()
        {
            if (visual == null || facingSource == null || joints == null)
                return;
            if (session != null && session.IsRunning)
                elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
            ApplyPose();
        }

        private void ApplyPose()
        {
            if (visual == null || facingSource == null || joints == null)
                return;
            float turn = conversationArms && motion != null
                ? motion.ConversationTurnProgress : 0;
            float armTurn = conversationArms && motion != null ? motion.ConversationArmProgress : 0;
            float writingCycle = Mathf.Repeat(elapsed + phase * 2.31f, 15f + Mathf.Repeat(phase, 4f));
            float writing = idleWriting && !conversationArms && (motion == null || !motion.IsSpeaking)
                ? Mathf.SmoothStep(0, 1, writingCycle / .7f) * (1 - Mathf.SmoothStep(0, 1, (writingCycle - 5.5f) / .8f)) : 0;
            writing *= Mathf.Clamp01(elapsed * 2);
            visual.localRotation = facingSource.localRotation;
            if (hips != null)
            {
                // Scoot slightly forward on the seat while turning so the relaxed upper arm
                // clears the fixed chair back; return to the authored anchor when facing class.
                var seatOffset = -transform.forward * (.12f * Mathf.SmoothStep(0, 1, turn));
                visual.position += transform.TransformPoint(hipAnchor) + seatOffset - hips.position;
            }
            foreach (var joint in joints)
            {
                if (joint.source == null || joint.target == null)
                    continue;
                var basis = joint.source.parent.rotation;
                var delta = basis * (joint.source.localRotation * Quaternion.Inverse(joint.sourceRest))
                    * Quaternion.Inverse(basis);
                joint.target.rotation = Quaternion.Slerp(Quaternion.identity, delta, joint.weight)
                    * joint.target.parent.rotation * joint.targetRest;
            }
            // Occasional, staggered gestures separated by quiet holds. Each student has a
            // stable gesture family and timing, so they do not sway together continuously.
            float cycle = 10.5f + Mathf.Repeat(phase * .73f, 5.5f);
            float beat = Mathf.Repeat(elapsed + phase * 1.7f, cycle);
            float gesture = beat < 4f ? Mathf.Pow(Mathf.Sin(beat / 4f * Mathf.PI), 2) : 0;
            gesture *= Mathf.Clamp01(elapsed) * (1 - turn);
            if (motion != null && motion.IsSpeaking)
                gesture = 0;
            int style = Mathf.FloorToInt(phase * 1.3f) % 4;
            float side = Mathf.Sin(phase + 1) >= 0 ? 1 : -1;
            Vector3 idleBody = Vector3.zero, idleHead = Vector3.zero;
            switch (style)
            {
                case 0:
                    idleHead = new Vector3(5.5f, side * 2, 0);
                    idleBody.x = 1.1f;
                    break;
                case 1:
                    idleBody = new Vector3(.5f, side * 1.2f, side * 1.6f);
                    idleHead.z = -side * 1.8f;
                    break;
                case 2:
                    idleHead = new Vector3(-2, side * 6, side * .8f);
                    break;
                default:
                    idleBody.x = -1.4f;
                    idleHead = new Vector3(2.5f, -side * 2, 0);
                    break;
            }
            gesture *= 1 - writing;
            if (joints.Length > 0 && joints[0].target != null)
                joints[0].target.localRotation *= Quaternion.Euler(
                    lean + idleBody * gesture + new Vector3(2.0f * writing, 0, 0) + new Vector3(Mathf.Sin(elapsed * breathingRate + phase) * .6f * Mathf.Clamp01(elapsed), 0, 0));
            if (joints.Length > 1 && joints[1].target != null)
                joints[1].target.localRotation *= Quaternion.Euler(headTilt + idleHead * gesture + new Vector3(12 * writing, 0, -2 * writing));
            if (seatedArms == null)
                return;
            var bodyFacing = Quaternion.Euler(0, facingSource.eulerAngles.y + 180, 0);
            foreach (var arm in seatedArms)
            {
                if (arm.upper == null || arm.lower == null || arm.hand == null)
                    continue;
                if (arm.side > 0 && rightHandGesture != null && rightHandGesture.isPlaying)
                    continue;
                arm.upper.localRotation = arm.upperRest;
                arm.lower.localRotation = arm.lowerRest;
                arm.hand.localRotation = arm.handRest;
                var table = transform.TransformPoint(arm.tablePoint);
                var safe = transform.position + new Vector3(arm.side * .24f, .88f, -.13f);
                var lowered = safe + Vector3.down * .25f;
                // Hang from each shoulder, rather than reaching backwards to a hip target.
                // A nearly extended arm keeps the elbow soft without the hands-on-hips bend.
                float armLength = Vector3.Distance(arm.upper.position, arm.lower.position)
                    + Vector3.Distance(arm.lower.position, arm.hand.position);
                var lap = arm.upper.position + Vector3.down * (armLength * .96f)
                    + bodyFacing * new Vector3(arm.side * .025f, 0, .045f);
                bool restingDown = listeningPose == ListeningPose.HandsDown
                    || (listeningPose == ListeningPose.LeftHandOnDesk && arm.side > 0)
                    || (listeningPose == ListeningPose.RightHandOnDesk && arm.side < 0);
                var idleLap = arm.upper.position + Vector3.down * (armLength * .95f)
                    + bodyFacing * new Vector3(arm.side * .045f, 0, .08f);
                Vector3 target = armTurn < .4f ? Vector3.Lerp(table, safe, Mathf.SmoothStep(0, 1, armTurn / .4f))
                    : armTurn < .8f ? Vector3.Lerp(safe, lowered, Mathf.SmoothStep(0, 1, (armTurn - .4f) / .4f))
                    : Vector3.Lerp(lowered, lap, Mathf.SmoothStep(0, 1, (armTurn - .8f) / .2f));
                if (restingDown)
                    target = Vector3.Lerp(idleLap, lap, Mathf.SmoothStep(0, 1, armTurn));
                var tablePole = transform.position + new Vector3(arm.side * .36f, .94f, .10f);
                var lapPole = arm.upper.position + Vector3.down * (armLength * .5f)
                    + bodyFacing * new Vector3(arm.side * .03f, 0, -.06f);
                float armRelax = restingDown ? 1 : Mathf.SmoothStep(0, 1, armTurn);
                float elbowHeight = !restingDown && armTurn < .01f ? .82f : float.NaN;
                bool writingHand = idleWriting && arm.side > 0;
                Vector3 paper = transform.TransformPoint(writingPaperLocal);
                float strokeTime = elapsed * (1.0f + Mathf.Repeat(phase, .45f));
                float stroke = Mathf.Sin(strokeTime * 8.5f);
                Vector3 penTip = paper + transform.TransformVector(new Vector3(
                    .028f * stroke + .013f * Mathf.Sin(strokeTime * 2.3f),
                    .003f + .008f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(strokeTime * 2.4f)), 8),
                    .025f * Mathf.Sin(strokeTime * 3.1f)));
                if (writingHand)
                {
                    Vector3 writingWrist = penTip - bodyFacing * new Vector3(-.04f, -.045f, .13f);
                    target = Vector3.Lerp(target, writingWrist, writing);
                    armRelax *= 1 - writing;
                    if (writing > .01f)
                        elbowHeight = .83f;
                }
                for (int pass = 0; pass < 6; pass++)
                {
                    SolveArm(arm.upper, arm.lower, arm.hand, target,
                        Vector3.Lerp(tablePole, lapPole, armRelax), elbowHeight);
                    if (!float.IsNaN(elbowHeight))
                        elbowHeight += .82f - arm.lower.position.y;
                }
                var tableRotation = transform.rotation * arm.tableRotation;
                // Let the wrist follow the forearm instead of retaining a flat tabletop palm.
                var relaxedRotation = arm.hand.rotation;
                var fingers = arm.hand.Find(arm.side < 0 ? "mixamorig:LeftHandMiddle1" : "mixamorig:RightHandMiddle1");
                if (fingers != null)
                    relaxedRotation = Quaternion.FromToRotation(fingers.position - arm.hand.position,
                        Vector3.down + bodyFacing * Vector3.forward * .12f) * relaxedRotation;
                arm.hand.rotation = Quaternion.Slerp(tableRotation,
                    relaxedRotation,
                    armRelax);
                if (writingHand && writingPencil != null)
                {
                    if (writingGrip != null)
                        foreach (var finger in writingGrip)
                            if (finger.target != null)
                                finger.target.localRotation = finger.targetRest * Quaternion.Euler(finger.weight, 0, 0);
                    var index = arm.hand.Find("mixamorig:RightHandIndex1/mixamorig:RightHandIndex2/mixamorig:RightHandIndex3");
                    var thumb = arm.hand.Find("mixamorig:RightHandThumb1/mixamorig:RightHandThumb2/mixamorig:RightHandThumb3");
                    var grip = index != null && thumb != null ? (index.position + thumb.position) * .5f : arm.hand.position;
                    var restingTip = grip + bodyFacing * new Vector3(.015f, -.055f, .035f);
                    var tip = Vector3.Lerp(restingTip, penTip, writing);
                    var axis = (grip - tip).normalized;
                    writingPencil.position = tip + axis * .075f;
                    writingPencil.rotation = Quaternion.FromToRotation(Vector3.up, axis);
                }
            }
        }

        public static void SolveArm(Transform upper, Transform lower, Transform hand, Vector3 target, Vector3 pole,
            float elbowHeight = float.NaN)
        {
            var a = upper.position;
            float l1 = Vector3.Distance(a, lower.position), l2 = Vector3.Distance(lower.position, hand.position);
            var direction = (target - a).normalized;
            float distance = Mathf.Clamp(Vector3.Distance(a, target), Mathf.Abs(l1 - l2) + .001f, l1 + l2 - .001f);
            var bend = Vector3.ProjectOnPlane(pole - a, direction).normalized;
            if (bend.sqrMagnitude < .01f)
                bend = Vector3.ProjectOnPlane(Vector3.up, direction).normalized;
            float along = (l1 * l1 - l2 * l2 + distance * distance) / (2 * distance);
            float radius = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - along * along));
            var center = a + direction * along;
            var up = Vector3.ProjectOnPlane(Vector3.up, direction).normalized;
            if (!float.IsNaN(elbowHeight) && radius > .001f && up.y > .01f)
            {
                var side = Vector3.Cross(direction, up).normalized;
                if (Vector3.Dot(side, pole - center) < 0)
                    side = -side;
                float cosine = Mathf.Clamp((elbowHeight - center.y) / (radius * up.y), -1, 1);
                bend = up * cosine + side * Mathf.Sqrt(Mathf.Max(0, 1 - cosine * cosine));
            }
            var elbow = center + bend * radius;
            upper.rotation = Quaternion.FromToRotation(lower.position - a, elbow - a) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, target - lower.position) * lower.rotation;
        }

        private void OnDisable()
        {
            elapsed = 0;
            if (writingGrip != null)
                foreach (var finger in writingGrip)
                    if (finger.target != null)
                        finger.target.localRotation = finger.targetRest;
            if (joints == null)
                return;
            foreach (var joint in joints)
                if (joint.target != null)
                    joint.target.localRotation = joint.targetRest;
            if (seatedArms != null)
                foreach (var arm in seatedArms)
                {
                    if (arm.upper != null)
                        arm.upper.localRotation = arm.upperRest;
                    if (arm.lower != null)
                        arm.lower.localRotation = arm.lowerRest;
                    if (arm.hand != null)
                        arm.hand.localRotation = arm.handRest;
                }
            if (hips != null && visual != null)
            {
                visual.localPosition = visualRestPosition;
                visual.localRotation = visualRestRotation;
            }
        }
    }
}
