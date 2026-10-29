using UnityEngine;
namespace ClassroomPrototype
{
    public sealed class ClassroomPropMotion : MonoBehaviour
    {
        public enum PropKind { Phone, ClockHand }
        [SerializeField] private PropKind kind;
        [SerializeField] private PrototypeSession session;
        [SerializeField] private AudioSource sound;
        [SerializeField, Min(0)] private float clockDegreesPerSecond = 6;
        [SerializeField] private bool tickingHand = true;
        private Vector3 restPosition;
        private Quaternion restRotation;
        private float elapsed;
        private void Awake() { restPosition = transform.localPosition; restRotation = transform.localRotation; }
        private void OnEnable() { if (session != null) session.SessionEnded += ResetPose; }
        private void LateUpdate()
        {
            if (session == null || !session.IsRunning) return;
            if (kind == PropKind.Phone && (sound == null || !sound.isPlaying)) { ResetPose(); return; }
            elapsed += Time.unscaledDeltaTime;
            if (kind == PropKind.Phone)
            {
                transform.localPosition = restPosition + new Vector3(Mathf.Sin(elapsed * 95) * 0.003f, 0, Mathf.Sin(elapsed * 113) * 0.002f);
                transform.localRotation = restRotation * Quaternion.Euler(0, Mathf.Sin(elapsed * 80) * 1.8f, 0);
            }
            else
            {
                float clockTime = tickingHand ? Mathf.Floor(elapsed) : elapsed;
                transform.localRotation = restRotation * Quaternion.Euler(0, 0, -clockTime * clockDegreesPerSecond);
            }
        }
        private void ResetPose() { elapsed = 0; transform.localPosition = restPosition; transform.localRotation = restRotation; }
        private void OnDisable() { if (session != null) session.SessionEnded -= ResetPose; ResetPose(); }
    }
}
