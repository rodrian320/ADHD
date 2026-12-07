using UnityEngine;

namespace ClassroomPrototype
{
    // Measure after text/comfort updates, then place all simultaneous HUD captions
    // in the same coordinate space in both overlay and world-space canvases.
    [DefaultExecutionOrder(700), DisallowMultipleComponent]
    public sealed class SubtitleStackLayout : MonoBehaviour
    {
        [SerializeField] private CaptionLayout[] bottomToTop;
        [SerializeField, Min(0)] private float spacing = 20;
        [SerializeField, Min(0)] private float edgePadding = 20;
        private readonly Vector3[] corners = new Vector3[4];
        private bool refreshing;
        private void OnEnable() => Canvas.preWillRenderCanvases += Refresh;
        private void OnDisable() => Canvas.preWillRenderCanvases -= Refresh;
        private void LateUpdate() => Refresh();

        public void Refresh()
        {
            if (refreshing || bottomToTop == null)
                return;
            refreshing = true;
            try
            {
                var area = (RectTransform)transform;
                float availableHeight = area.rect.height - edgePadding * 2;
                float availableWidth = area.rect.width - edgePadding * 2;
                if (availableHeight <= 0 || availableWidth <= 0)
                    return;
                int count = 0;
                float totalHeight = 0, widest = 0;
                foreach (var caption in bottomToTop)
                {
                    if (caption == null || !caption.gameObject.activeInHierarchy)
                        continue;
                    caption.transform.localScale = Vector3.one;
                    caption.Refresh();
                    Rect bounds = Bounds((RectTransform)caption.transform, area);
                    totalHeight += bounds.height;
                    widest = Mathf.Max(widest, bounds.width);
                    count++;
                }
                if (count == 0)
                    return;
                // Only fit the whole group when an unusually small viewport or large
                // accessibility text leaves insufficient space; never clip a caption.
                float gap = Mathf.Min(spacing, availableHeight / (count * 4));
                float scale = Mathf.Min(1, (availableHeight - gap * (count - 1)) / totalHeight,
                    availableWidth / Mathf.Max(1, widest));
                float bottom = area.rect.yMin + edgePadding;
                foreach (var caption in bottomToTop)
                {
                    if (caption == null || !caption.gameObject.activeInHierarchy)
                        continue;
                    var panel = (RectTransform)caption.transform;
                    panel.localScale = Vector3.one * scale;
                    Rect bounds = Bounds(panel, area);
                    float x = Mathf.Clamp(bounds.xMin, area.rect.xMin + edgePadding,
                        area.rect.xMax - edgePadding - bounds.width);
                    panel.position += area.TransformVector(new Vector3(x - bounds.xMin, bottom - bounds.yMin, 0));
                    bottom += bounds.height + gap;
                }
            }
            finally { refreshing = false; }
        }
        private Rect Bounds(RectTransform panel, RectTransform area)
        {
            panel.GetWorldCorners(corners);
            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            foreach (var point in corners)
            {
                Vector2 local = area.InverseTransformPoint(point);
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
