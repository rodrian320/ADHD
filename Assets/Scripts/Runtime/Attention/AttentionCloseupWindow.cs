using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ClassroomPrototype
{
    // Experimental live insert: the secondary camera moves, never the player's camera/rig.
    [DefaultExecutionOrder(200), DisallowMultipleComponent]
    public sealed class AttentionCloseupWindow : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;
        [SerializeField] private ClassroomViewController view;
        [SerializeField] private ClassroomExperienceDirector director;
        [SerializeField] private Material panelMaterial;
        [SerializeField, Min(1)] private float windowDistance = 2;
        [SerializeField, Range(.6f, 2)] private float windowWidth = 1.7f;
        [SerializeField, Min(.05f)] private float fadeSeconds = .25f;
        private GameObject root;
        private Canvas canvas;
        private CanvasGroup group;
        private Camera insertCamera;
        private RenderTexture texture;
        private Transform target;
        private RectTransform frameRect, liveRect;
        private Vector3 observerPosition;
        private int eventIndex = -1;
        private int playbackRevision = -1;
        public bool IsVisible => group != null && group.alpha > 0;

        private void CreateWindow()
        {
            texture = new RenderTexture(1024, 576, 24, RenderTextureFormat.ARGB32) { name = "Attention closeup", antiAliasing = 1 };
            texture.Create();
            var cameraObject = new GameObject("Attention Insert Camera", typeof(Camera));
            cameraObject.transform.SetParent(transform, false);
            insertCamera = cameraObject.GetComponent<Camera>();
            insertCamera.stereoTargetEye = StereoTargetEyeMask.None;
            insertCamera.targetTexture = texture;
            insertCamera.nearClipPlane = .03f;
            insertCamera.farClipPlane = 60;
            insertCamera.depth = -10;
            insertCamera.clearFlags = CameraClearFlags.SolidColor;
            insertCamera.backgroundColor = new Color(.12f, .15f, .16f);
            insertCamera.cullingMask = view.ViewCamera.cullingMask & ~(1 << 5); // No UI feedback loop.
            insertCamera.GetUniversalAdditionalCameraData().allowXRRendering = false;
            insertCamera.enabled = false;

            root = new GameObject("Attention Closeup Window", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            root.layer = 5;
            canvas = root.GetComponent<Canvas>();
            canvas.sortingOrder = 10; // Existing dialogue/thoughts and menus stay above it.
            group = root.GetComponent<CanvasGroup>();
            group.blocksRaycasts = group.interactable = false;
            group.alpha = 0;
            var frame = new GameObject("Frame", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            frame.layer = 5;
            frame.transform.SetParent(root.transform, false);
            frameRect = (RectTransform)frame.transform;
            var border = frame.GetComponent<UnityEngine.UI.Image>();
            border.color = new Color(.035f, .05f, .055f, 1);
            border.material = panelMaterial;
            border.raycastTarget = false;
            Stretch((RectTransform)frame.transform, 0);
            var image = new GameObject("Live View", typeof(RectTransform), typeof(UnityEngine.UI.RawImage));
            image.layer = 5;
            image.transform.SetParent(root.transform, false);
            liveRect = (RectTransform)image.transform;
            var raw = image.GetComponent<UnityEngine.UI.RawImage>();
            raw.texture = texture;
            raw.material = panelMaterial;
            raw.raycastTarget = false;
            Stretch((RectTransform)image.transform, 8);
        }

        private static void Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = Vector2.one * -inset;
        }

        private void PlaceWindow()
        {
            var rect = (RectTransform)root.transform;
            if (view.IsHeadTracked)
            {
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.sortingOrder = 10;
                canvas.worldCamera = view.ViewCamera;
                rect.sizeDelta = new Vector2(1024, 576);
                rect.localScale = Vector3.one * (windowWidth / 1024);
                Stretch(frameRect, 0);
                Stretch(liveRect, 8);
                // Fix the insert in space for this event; do not chase the user's head.
                var rotation = Quaternion.LookRotation(view.ViewCamera.transform.forward, Vector3.up);
                rect.SetPositionAndRotation(observerPosition + rotation * Vector3.forward * windowDistance, rotation);
            }
            else
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = -1;
                var scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>();
                if (scaler == null)
                    scaler = root.AddComponent<UnityEngine.UI.CanvasScaler>();
                scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1280, 800);
                scaler.matchWidthOrHeight = .5f;
                // Resize children instead of the root of an overlay canvas.
                foreach (RectTransform child in rect)
                {
                    child.anchorMin = child.anchorMax = new Vector2(.5f, .53f);
                    child.sizeDelta = child == frameRect ? new Vector2(720, 405) : new Vector2(704, 389);
                    child.anchoredPosition = Vector2.zero;
                }
            }
        }

        private void LateUpdate()
        {
            if (session == null || view == null || director == null || view.ViewCamera == null)
                return;
            Transform next = director.GuidanceTarget;
            bool showing = session.IsRunning && next != null;
            if (root == null)
            {
                if (!showing)
                    return;
                CreateWindow();
            }
            if (showing && (eventIndex != director.DistractionIndex || target == null || playbackRevision != director.PlaybackRevision))
            {
                eventIndex = director.DistractionIndex;
                playbackRevision = director.PlaybackRevision;
                observerPosition = view.ViewCamera.transform.position;
                PlaceWindow();
            }
            if (showing)
            {
                target = next;
                Vector3 direction = target.position - observerPosition;
                float distance = direction.magnitude;
                if (distance > .01f)
                {
                    string label = target.name.ToLowerInvariant();
                    float framingDistance = label.Contains("pencil") || label.Contains("pen") || label.Contains("phone") ? .55f
                        : label.Contains("clock") ? 1.3f : label.Contains("backpack") ? 1.4f : 3f;
                    insertCamera.transform.SetPositionAndRotation(target.position - direction.normalized * Mathf.Min(distance, framingDistance),
                        Quaternion.LookRotation(direction, Vector3.up));
                    insertCamera.fieldOfView = label.Contains("talking") ? 52 : 42;
                }
            }
            // Pause/end must reveal the controls immediately. Normal event exit fades out.
            group.alpha = session.IsRunning
                ? Mathf.MoveTowards(group.alpha, showing ? 1 : 0, Time.unscaledDeltaTime / Mathf.Max(.05f, fadeSeconds)) : 0;
            insertCamera.enabled = group.alpha > 0;
            if (!showing && group.alpha <= 0 && !session.IsPaused)
                target = null;
        }

        private void OnDisable()
        {
            if (insertCamera != null)
            {
                insertCamera.targetTexture = null;
                Destroy(insertCamera.gameObject);
            }
            if (root != null)
                Destroy(root);
            if (texture != null)
            {
                texture.Release();
                Destroy(texture);
            }
            target = null;
            eventIndex = -1;
        }
    }
}
