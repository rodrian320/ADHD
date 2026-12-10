using UnityEngine;

namespace ClassroomPrototype
{
    // Rotate only the visual chair parts around their seat, never the tracked rig.
    [DefaultExecutionOrder(300), DisallowMultipleComponent]
    public sealed class SeatedChairFollow : MonoBehaviour
    {
        [SerializeField] private Transform seat;
        [SerializeField] private Transform[] parts = System.Array.Empty<Transform>();
        [SerializeField, Range(0, 1)] private float turnFraction = .45f;
        [SerializeField, Range(0, 90)] private float maximumTurn = 35;
        [SerializeField, Range(0, 30)] private float deadZone = 10;
        [SerializeField, Min(.1f)] private float followSpeed = 4;
        private ExperienceModeController view;
        private Vector3[] positions;
        private Quaternion[] rotations;
        private float yaw;

        private void Awake()
        {
            view = FindAnyObjectByType<ExperienceModeController>(FindObjectsInactive.Include);
            positions = new Vector3[parts.Length];
            rotations = new Quaternion[parts.Length];
            for (int i = 0; i < parts.Length; i++)
                if (parts[i] != null)
                {
                    positions[i] = transform.InverseTransformPoint(parts[i].position);
                    rotations[i] = Quaternion.Inverse(transform.rotation) * parts[i].rotation;
                }
        }

        private void LateUpdate()
        {
            float target = 0;
            if (view != null && view.IsReady && view.SeatAnchor == seat && view.ViewCamera != null)
            {
                Vector3 forward = Vector3.ProjectOnPlane(view.ViewCamera.transform.forward, Vector3.up);
                if (forward.sqrMagnitude > .01f)
                {
                    float angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(seat.forward, Vector3.up), forward, Vector3.up);
                    target = Mathf.Clamp(Mathf.Sign(angle) * Mathf.Max(0, Mathf.Abs(angle) - deadZone) * turnFraction,
                        -maximumTurn, maximumTurn);
                }
                else target = yaw; // Looking straight up/down has no reliable yaw.
            }
            yaw = Mathf.Lerp(yaw, target, 1 - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime));
            ApplyPose(yaw);
        }

        private void ApplyPose(float angle)
        {
            if (positions == null) return;
            var turn = Quaternion.AngleAxis(angle, Vector3.up);
            for (int i = 0; i < parts.Length; i++)
                if (parts[i] != null)
                    parts[i].SetPositionAndRotation(transform.TransformPoint(turn * positions[i]),
                        transform.rotation * turn * rotations[i]);
        }

        private void OnDisable()
        {
            yaw = 0;
            ApplyPose(0);
        }
    }
}
