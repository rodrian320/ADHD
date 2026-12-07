using UnityEngine;

namespace ClassroomPrototype
{
    // A head-relative directional glow. Never rotates the camera or the XR origin.
    [DefaultExecutionOrder(250), DisallowMultipleComponent]
    public sealed class AttentionDirectionHint : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;
        [SerializeField] private ClassroomViewController view;
        [SerializeField] private ClassroomExperienceDirector director;
        [SerializeField] private Material panelMaterial;
        [SerializeField, Range(20, 45)] private float peripheralAngle = 32;
        [SerializeField, Range(5, 30)] private float acquiredAngle = 18;
        [SerializeField, Min(.1f)] private float acquiredSeconds = .3f;
        [SerializeField, Min(1)] private float maximumSeconds = 8;
        [SerializeField, Min(.05f)] private float fadeSeconds = .35f;
        private Canvas canvas;
        private CanvasGroup group;
        private DirectionGlowGraphic glow;
        private Transform target;
        private int eventIndex = -1;
        private int playbackRevision = -1;
        private float elapsed, dwell;
        private bool acquired;
        private Vector2 direction = Vector2.right;
        public float VisibleAlpha => group != null ? group.alpha : 0;
        public bool TargetAcquired => acquired;

        private void CreateHint()
        {
            var root = new GameObject("Attention Direction Hint", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            root.layer = 5;
            canvas = root.GetComponent<Canvas>();
            canvas.sortingOrder = 15;
            group = root.GetComponent<CanvasGroup>();
            group.alpha = 0;
            group.blocksRaycasts = group.interactable = false;
            var shape = new GameObject("Soft Direction Glow", typeof(RectTransform), typeof(DirectionGlowGraphic));
            shape.layer = 5;
            shape.transform.SetParent(root.transform, false);
            glow = shape.GetComponent<DirectionGlowGraphic>();
            glow.material = panelMaterial;
            glow.color = new Color(1, .76f, .30f, .85f);
            glow.raycastTarget = false;
        }

        private void LateUpdate()
        {
            if (session == null || view == null || director == null || view.ViewCamera == null)
                return;
            if (!session.IsRunning || director.UsesDesktopAttention)
            {
                if (group != null)
                    group.alpha = 0;
                if (!session.IsPaused)
                {
                    target = null;
                    eventIndex = -1;
                }
                return;
            }
            Transform next = director.GuidanceTarget;
            if (next != null && (next != target || eventIndex != director.DistractionIndex || playbackRevision != director.PlaybackRevision))
            {
                target = next;
                eventIndex = director.DistractionIndex;
                playbackRevision = director.PlaybackRevision;
                elapsed = dwell = 0;
                acquired = false;
                if (group != null)
                    group.alpha = 0;
                direction = Vector2.right;
            }
            if (canvas == null)
            {
                if (next == null)
                    return;
                CreateHint();
            }
            var camera = view.ViewCamera;
            if (next != null)
            {
                elapsed += Time.unscaledDeltaTime;
                Vector3 local = camera.transform.InverseTransformDirection(next.position - camera.transform.position);
                float angle = Vector3.Angle(Vector3.forward, local);
                dwell = angle <= acquiredAngle ? dwell + Time.unscaledDeltaTime : 0;
                acquired |= dwell >= acquiredSeconds;
                // atan2 preserves left/right for targets behind the head. Avoid flipping at exactly 180 degrees.
                float yaw = Mathf.Atan2(local.x, local.z);
                if (local.z < 0 && Mathf.Abs(local.x) < .05f)
                    yaw = Mathf.PI * (direction.x < 0 ? -1 : 1);
                float pitch = Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude);
                Vector2 desired = new Vector2(yaw, pitch);
                if (desired.sqrMagnitude > .001f)
                    direction = desired.normalized;
            }
            bool show = next != null && !acquired && elapsed < maximumSeconds;
            group.alpha = Mathf.MoveTowards(group.alpha, show ? 1 : 0, Time.unscaledDeltaTime / fadeSeconds);
            if (next == null && group.alpha <= 0)
                target = null;
            var rect = (RectTransform)canvas.transform;
            var marker = glow.rectTransform;
            marker.anchorMin = marker.anchorMax = marker.pivot = Vector2.one * .5f;
            if (view.IsHeadTracked)
            {
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.worldCamera = camera;
                rect.SetParent(camera.transform, false);
                rect.localPosition = Vector3.forward * 1.5f;
                rect.localRotation = Quaternion.identity;
                rect.localScale = Vector3.one * .001f;
                rect.sizeDelta = new Vector2(2400, 1800);
                float radius = Mathf.Tan(peripheralAngle * Mathf.Deg2Rad) * 1500;
                marker.anchoredPosition = direction * radius;
                marker.sizeDelta = new Vector2(170, 260);
            }
            else
            {
                rect.SetParent(null, false);
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                float size = Mathf.Min(Screen.width, Screen.height);
                marker.anchoredPosition = new Vector2(direction.x * (Screen.width * .5f - size * .10f),
                    direction.y * (Screen.height * .5f - size * .16f));
                marker.sizeDelta = new Vector2(size * .12f, size * .19f);
            }
            marker.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            glow.Pulse = .85f + .15f * Mathf.Sin(elapsed * Mathf.PI * 2 / 1.6f);
        }

        private void OnDisable()
        {
            if (canvas != null)
                Destroy(canvas.gameObject);
            target = null;
            eventIndex = -1;
        }
    }
}
