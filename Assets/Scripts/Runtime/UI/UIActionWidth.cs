using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ClassroomPrototype
{
    // Action buttons fit their current label, including localized/changed actions.
    [RequireComponent(typeof(LayoutElement))]
    public sealed class UIActionWidth : MonoBehaviour
    {
        [SerializeField] private float minimumWidth = 120;
        [SerializeField] private float horizontalPadding = 48;
        private TMP_Text label;
        private LayoutElement element;
        private float previousWidth = -1;
        private void Awake()
        {
            label = GetComponentInChildren<TMP_Text>(true);
            element = GetComponent<LayoutElement>();
        }
        private void LateUpdate()
        {
            if (label == null || element == null)
                return;
            float width = Mathf.Max(minimumWidth, label.GetPreferredValues(label.text, Mathf.Infinity, Mathf.Infinity).x + horizontalPadding);
            bool standalone = transform.parent.GetComponent<HorizontalLayoutGroup>() == null;
            if (standalone)
                width = Mathf.Min(((RectTransform)transform.parent).rect.width, Mathf.Max(width, ((RectTransform)transform.parent).rect.width * .6f));
            if (Mathf.Abs(width - previousWidth) < .5f)
                return;
            previousWidth = width;
            element.minWidth = element.preferredWidth = standalone ? width : minimumWidth;
            element.flexibleWidth = 1;
            if (standalone)
            {
                var rect = (RectTransform)transform;
                rect.anchorMin = new Vector2(.5f, rect.anchorMin.y);
                rect.anchorMax = new Vector2(.5f, rect.anchorMax.y);
                rect.pivot = new Vector2(.5f, rect.pivot.y);
                rect.anchoredPosition = new Vector2(0, rect.anchoredPosition.y);
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            }
        }
    }
}
