using UnityEngine;
namespace ClassroomPrototype
{
    // TEMPORARY geometric phone/clock motion until authored prop animations are available.
    public sealed class ClassroomPropMotion : MonoBehaviour
    {
        public enum PropKind
        {
            Phone, ClockHand
        }
        [SerializeField] private PropKind kind;
        [SerializeField] private PrototypeSession session;
        [SerializeField] private AudioSource sound;
        [SerializeField, Min(0)] private float clockDegreesPerSecond = 6;
        [SerializeField] private bool tickingHand = true;
        [SerializeField] private Renderer notificationScreen;
        [SerializeField] private ExperienceComfortController comfort;
        [SerializeField] private AttentionCueController guidance;
        [SerializeField] private Color screenLitColor = Color.white;
        private float screenStrength;
        private MaterialPropertyBlock screenProperties;
        private static readonly int ColorProperty = Shader.PropertyToID("_Color");
        private Vector3 restPosition;
        private Quaternion restRotation;
        private float elapsed;
        private ClassroomPickupProp pickup;
        private void Awake()
        {
            pickup = GetComponent<ClassroomPickupProp>();
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;
        }
        private void OnEnable()
        {
            if (session != null)
            {
                session.SessionEnded += ResetPose;
                session.ClassroomExited += ResetPose;
            }
        }
        private void LateUpdate()
        {
            if (session == null || session.IsPaused)
                return;
            bool notificationActive = session.IsRunning && guidance != null && guidance.isActiveAndEnabled && guidance.Target == transform;
            if (notificationScreen != null)
            {
                bool screenWindow = notificationActive && guidance.Elapsed < guidance.Profile.visualDelay + guidance.Profile.phoneScreenSeconds;
                screenStrength = screenWindow ? guidance.LocalVisualStrength : 0;
                notificationScreen.gameObject.SetActive(screenStrength > 0);
                if (notificationScreen.gameObject.activeSelf)
                {
                    if (screenProperties == null)
                        screenProperties = new MaterialPropertyBlock();
                    screenProperties.SetColor(ColorProperty, screenLitColor * screenStrength * (comfort != null ? comfort.VisualScale : 1));
                    notificationScreen.SetPropertyBlock(screenProperties);
                }
            }
            if (pickup != null && pickup.Manipulated)
                return;
            if (!session.IsRunning)
            {
                ResetPose();
                return;
            }
            if (kind == PropKind.Phone)
            {
                if (!notificationActive || sound == null || !sound.isPlaying)
                {
                    ResetPose();
                    return;
                }
                elapsed = guidance.Elapsed;
            }
            else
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
        private void ResetPose()
        {
            if (pickup != null && pickup.Manipulated)
                return;
            elapsed = 0;
            transform.localPosition = restPosition;
            transform.localRotation = restRotation;
        }
        private void OnDisable()
        {
            if (session != null)
            {
                session.SessionEnded -= ResetPose;
                session.ClassroomExited -= ResetPose;
            }
            ResetPose();
            screenStrength = 0;
            if (notificationScreen != null)
                notificationScreen.gameObject.SetActive(false);
        }
    }
}
