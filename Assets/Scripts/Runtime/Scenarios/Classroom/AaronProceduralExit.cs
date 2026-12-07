using System;
using System.Linq;
using UnityEngine;

namespace ClassroomPrototype
{
    // Procedural fallback until authored get-up and locomotion clips are delivered.
    [DisallowMultipleComponent]
    public sealed class AaronProceduralExit : MonoBehaviour
    {
        [SerializeField] private Transform rigRoot;
        [SerializeField] private float groundY = 0;
        [SerializeField] private float ankleHeight = .085f;
        private Transform[] bones;
        private Vector3[] positions;
        private Quaternion[] rotations;
        private Transform hips, spine, leftThigh, leftKnee, leftFoot, rightThigh, rightKnee, rightFoot;
        private Transform leftArm, leftElbow, leftHand, rightArm, rightElbow, rightHand;
        private Vector3 origin, hipStart, leftStart, rightStart;
        private Quaternion originRotation, leftFootRotation, rightFootRotation;
        private Vector3[] path;
        private float[] lengths;
        private float totalLength, duration, standingHipY;
        private bool active;
        public bool IsActive => active;
        private Transform Bone(string name) => bones.First(t => t.name == "mixamorig:" + name);

        public void Begin(Transform waypoint, Transform target, float seconds)
        {
            Restore();
            bones = rigRoot.GetComponentsInChildren<Transform>(true);
            positions = bones.Select(t => t.localPosition).ToArray();
            rotations = bones.Select(t => t.localRotation).ToArray();
            hips = Bone("Hips");
            spine = Bone("Spine1");
            leftThigh = Bone("LeftUpLeg");
            leftKnee = Bone("LeftLeg");
            leftFoot = Bone("LeftFoot");
            rightThigh = Bone("RightUpLeg");
            rightKnee = Bone("RightLeg");
            rightFoot = Bone("RightFoot");
            leftArm = Bone("LeftArm");
            leftElbow = Bone("LeftForeArm");
            leftHand = Bone("LeftHand");
            rightArm = Bone("RightArm");
            rightElbow = Bone("RightForeArm");
            rightHand = Bone("RightHand");
            origin = transform.position;
            originRotation = transform.rotation;
            hipStart = hips.position;
            leftStart = leftFoot.position;
            rightStart = rightFoot.position;
            leftFootRotation = leftFoot.rotation;
            rightFootRotation = rightFoot.rotation;
            float leg = (Vector3.Distance(leftThigh.position, leftKnee.position) + Vector3.Distance(leftKnee.position, leftFoot.position)
                + Vector3.Distance(rightThigh.position, rightKnee.position) + Vector3.Distance(rightKnee.position, rightFoot.position)) * .5f;
            standingHipY = groundY + ankleHeight + leg * .97f + hips.position.y - (leftThigh.position.y + rightThigh.position.y) * .5f;
            Vector3 end = target.position;
            end.y = origin.y;
            Vector3 aisle = waypoint != null ? waypoint.position : Vector3.Lerp(origin, end, .25f);
            aisle.y = origin.y;
            // Step sideways clear of the chair before following the aisle toward the exit.
            Vector3 standingStart = new Vector3(hipStart.x + Mathf.Sign(aisle.x - hipStart.x) * .46f, origin.y, hipStart.z);
            Vector3 clearance = new Vector3(aisle.x, origin.y, standingStart.z);
            path = new[] { standingStart, clearance, aisle, end };
            lengths = new float[3];
            totalLength = 0;
            for (int i = 0; i < 3; i++)
            {
                lengths[i] = Vector3.Distance(path[i], path[i + 1]);
                totalLength += lengths[i];
            }
            duration = Mathf.Max(2.5f, seconds);
            active = true;
        }

        private Vector3 PathPoint(float distance)
        {
            distance = Mathf.Clamp(distance, 0, totalLength);
            for (int i = 0; i < lengths.Length; i++)
            {
                if (distance <= lengths[i] && lengths[i] > .0001f)
                    return Vector3.Lerp(path[i], path[i + 1], distance / lengths[i]);
                distance -= lengths[i];
            }
            return path[path.Length - 1];
        }

        public void Sample(float time)
        {
            if (!active)
                return;
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i].localPosition = positions[i];
                bones[i].localRotation = rotations[i];
            }
            const float riseSeconds = 1.1f, turnSeconds = .55f;
            float rise = Mathf.SmoothStep(0, 1, time / riseSeconds);
            float walkTime = Mathf.Max(0, time - riseSeconds - turnSeconds);
            float walk = Mathf.Clamp01(walkTime / (duration - riseSeconds - turnSeconds));
            float distance = walk * totalLength;
            Vector3 point = PathPoint(distance);
            Vector3 forward = (PathPoint(Mathf.Min(totalLength, distance + .18f)) - PathPoint(Mathf.Max(0, distance - .08f))).normalized;
            if (forward.sqrMagnitude < .1f)
                forward = (path[3] - path[2]).normalized;
            // The imported character faces local -Z relative to AaronPlaceholder.
            Quaternion facing = Quaternion.LookRotation(-forward, Vector3.up);
            float turning = Mathf.SmoothStep(0, 1, (time - riseSeconds) / turnSeconds);
            transform.SetPositionAndRotation(Vector3.Lerp(origin, point, rise), Quaternion.Slerp(originRotation, facing, turning));
            Vector3 visibleForward = -transform.forward;
            Vector3 right = Vector3.Cross(Vector3.up, visibleForward);
            Quaternion yawDelta = transform.rotation * Quaternion.Inverse(originRotation);
            float gait = Mathf.Clamp01(walkTime / .28f) * Mathf.Clamp01((duration - time) / .3f);
            hips.position = Vector3.Lerp(hipStart, new Vector3(point.x, standingHipY, point.z), rise)
                + Vector3.up * (.006f * Mathf.Sin(distance / .52f * Mathf.PI * 4) * gait);
            spine.localRotation *= Quaternion.Euler(10 * Mathf.Sin(rise * Mathf.PI), 0, 0);
            float phase = distance / .52f;
            PlaceFoot(leftThigh, leftKnee, leftFoot, leftStart, -1, phase + .3f, point, right, visibleForward, rise, gait, yawDelta * leftFootRotation);
            PlaceFoot(rightThigh, rightKnee, rightFoot, rightStart, 1, phase + .8f, point, right, visibleForward, rise, gait, yawDelta * rightFootRotation);
            float arms = Mathf.SmoothStep(0, 1, time / .55f);
            float swing = Mathf.Sin(phase * Mathf.PI * 2) * .07f * gait;
            PlaceArm(leftArm, leftElbow, leftHand, visibleForward, right, -1, swing, arms);
            PlaceArm(rightArm, rightElbow, rightHand, visibleForward, right, 1, -swing, arms);
        }

        private void PlaceFoot(Transform thigh, Transform knee, Transform foot, Vector3 seated, float side, float phase,
            Vector3 center, Vector3 right, Vector3 forward, float rise, float gait, Quaternion rotation)
        {
            float p = Mathf.Repeat(phase, 1);
            float stride = p < .6f ? Mathf.Lerp(.16f, -.16f, p / .6f) : Mathf.Lerp(-.16f, .16f, Mathf.SmoothStep(0, 1, (p - .6f) / .4f));
            float lift = p < .6f ? 0 : Mathf.Sin((p - .6f) / .4f * Mathf.PI) * .045f;
            Vector3 standing = center + right * (side * .105f) + forward * (.045f + stride * gait);
            standing.y = groundY + ankleHeight + lift * gait;
            Vector3 target = Vector3.Lerp(seated, standing, rise);
            StudentVisualPose.SolveArm(thigh, knee, foot, target, thigh.position + forward * .5f + Vector3.down * .3f);
            foot.rotation = rotation;
        }

        private static void PlaceArm(Transform upper, Transform elbow, Transform hand, Vector3 forward, Vector3 right, float side, float swing, float blend)
        {
            float length = Vector3.Distance(upper.position, elbow.position) + Vector3.Distance(elbow.position, hand.position);
            Vector3 target = upper.position + Vector3.down * (length * .93f) + right * (side * .035f) + forward * (.025f + swing);
            Quaternion initial = hand.rotation;
            StudentVisualPose.SolveArm(upper, elbow, hand, Vector3.Lerp(hand.position, target, blend), upper.position + forward * .25f + Vector3.down * .3f);
            var finger = hand.Find(side < 0 ? "mixamorig:LeftHandMiddle1" : "mixamorig:RightHandMiddle1");
            if (finger != null)
                hand.rotation = Quaternion.Slerp(initial, Quaternion.FromToRotation(finger.position - hand.position, Vector3.down + forward * .1f) * hand.rotation, blend);
        }

        public void Restore()
        {
            if (!active)
                return;
            transform.SetPositionAndRotation(origin, originRotation);
            for (int i = 0; i < bones.Length; i++)
                if (bones[i] != null)
                {
                    bones[i].localPosition = positions[i];
                    bones[i].localRotation = rotations[i];
                }
            active = false;
        }
        private void OnDisable() => Restore();
    }
}
