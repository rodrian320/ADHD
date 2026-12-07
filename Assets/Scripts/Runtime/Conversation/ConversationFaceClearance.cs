using UnityEngine;

namespace ClassroomPrototype
{
    // Keep subtitles below Aaron and response/summary panels above his head.
    [DefaultExecutionOrder(800), DisallowMultipleComponent]
    public sealed class ConversationFaceClearance : MonoBehaviour
    {
        [SerializeField] private ClassroomConversationController conversation;
        [SerializeField] private ExperienceModeController view;
        [SerializeField] private ConversationPresentationProfile layout;
        [SerializeField] private Transform head;
        [SerializeField, Min(0)] private float chinOffset = .14f;
        [SerializeField, Min(0)] private float faceGap = 24;
        private readonly Vector3[] corners = new Vector3[4];
        private void LateUpdate()
        {
            if (conversation == null || !conversation.IsActive || layout == null || head == null ||
                !head.gameObject.activeInHierarchy || view == null || view.ViewCamera == null)
                return;
            Place(conversation.SubtitlePanel, layout.dialogueMin, layout.dialogueMax);
            bool choosing = conversation.Phase == ClassroomConversationController.ConversationPhase.Choosing;
            Place(conversation.InformationPanel, choosing ? layout.choiceMin : layout.informationMin,
                choosing ? layout.choiceMax : layout.informationMax, true);
        }
        private void Place(GameObject panel, Vector2 min, Vector2 max, bool aboveHead = false)
        {
            if (panel == null || !panel.activeInHierarchy)
                return;
            var rect = (RectTransform)panel.transform;
            var parent = rect.parent as RectTransform;
            if (parent == null)
                return;
            rect.localScale = Vector3.one;
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var caption = panel.GetComponent<CaptionLayout>();
            if (caption != null)
                caption.Refresh();
            var camera = view.ViewCamera;
            Vector3 face = camera.WorldToViewportPoint(head.position);
            if (face.z <= camera.nearClipPlane || face.x < 0 || face.x > 1 || face.y < 0 || face.y > 1)
                return;
            Vector3 chin = camera.WorldToScreenPoint(head.position + Vector3.up * (aboveHead ? .25f : -chinOffset));
            var canvas = panel.GetComponentInParent<Canvas>();
            var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : camera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, chin, uiCamera, out var localChin))
                return;
            float safeBottom = aboveHead ? localChin.y + faceGap : parent.rect.yMin + 16;
            float safeTop = aboveHead ? parent.rect.yMax - 16 : Mathf.Min(parent.rect.yMax - 16, localChin.y - faceGap);
            float available = safeTop - safeBottom;
            // In VR the user can look down to read a full-sized panel. The authored
            // canvas edge is not the headset's visible edge; fitting to it makes
            // text unnecessarily tiny when Aaron is low in the natural view.
            if (available <= 0 && !view.IsHeadTracked)
                return;
            float scale = view.IsHeadTracked ? 1 : Mathf.Min(1, available / Mathf.Max(1, rect.rect.height));
            rect.localScale = Vector3.one * scale;
            rect.GetWorldCorners(corners);
            float top = float.NegativeInfinity, bottom = float.PositiveInfinity;
            foreach (var corner in corners)
            {
                float y = parent.InverseTransformPoint(corner).y;
                top = Mathf.Max(top, y);
                bottom = Mathf.Min(bottom, y);
            }
            float shift = aboveHead ? safeBottom - bottom : top > safeTop ? safeTop - top : !view.IsHeadTracked && bottom < safeBottom ? safeBottom - bottom : 0;
            rect.position += parent.TransformVector(Vector3.up * shift);
        }
    }
}
