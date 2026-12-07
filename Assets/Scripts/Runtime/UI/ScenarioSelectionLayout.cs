using UnityEngine;

namespace ClassroomPrototype
{
    // Keep the authored card proportions on both the screen and the world-space VR canvas.
    [DisallowMultipleComponent]
    public sealed class ScenarioSelectionLayout : MonoBehaviour
    {
        private void OnEnable() => Canvas.preWillRenderCanvases += Fit;
        private void OnDisable() => Canvas.preWillRenderCanvases -= Fit;
        private void Fit()
        {
            var card = (RectTransform)transform;
            var parent = transform.parent as RectTransform;
            if (parent == null || card.rect.width <= 0 || card.rect.height <= 0)
                return;
            float scale = Mathf.Min(1, parent.rect.width * .94f / card.rect.width, parent.rect.height * .92f / card.rect.height);
            card.localScale = Vector3.one * Mathf.Max(.01f, scale);
        }
    }
}
