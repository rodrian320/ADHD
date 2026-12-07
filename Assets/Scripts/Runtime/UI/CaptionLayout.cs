using TMPro;
using UnityEngine;

namespace ClassroomPrototype
{
    [DefaultExecutionOrder(500)]
    public sealed class CaptionLayout : MonoBehaviour
    {
        [SerializeField] private TMP_Text speaker;
        [SerializeField] private TMP_Text body;
        [SerializeField] private float horizontalPadding = 28;
        [SerializeField] private float verticalPadding = 20;
        [SerializeField] private float gap = 8;
        [SerializeField] private float minimumHeight = 180;
        private void LateUpdate() => Refresh();
        public void Refresh()
        {
            if (body == null)
                return;
            var panel = (RectTransform)transform;
            float width = panel.rect.width - horizontalPadding * 2;
            if (width <= 0)
                return;
            bool named = speaker != null && !string.IsNullOrWhiteSpace(speaker.text);
            float nameHeight = named ? speaker.GetPreferredValues(speaker.text, width, Mathf.Infinity).y : 0;
            float bodyHeight = body.GetPreferredValues(body.text, width, Mathf.Infinity).y;
            float textHeight = nameHeight + (named ? gap : 0) + bodyHeight;
            float height = Mathf.Max(minimumHeight, verticalPadding * 2 + textHeight);
            float change = height - panel.rect.height;
            if (Mathf.Abs(change) > .1f)
            {
                panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
                panel.anchoredPosition += new Vector2(0, change * panel.pivot.y);
            }
            float top = verticalPadding;
            if (speaker != null)
                Place(speaker, top, nameHeight);
            Place(body, top + nameHeight + (named ? gap : 0), bodyHeight);
        }
        private void Place(TMP_Text text, float top, float height)
        {
            var rect = text.rectTransform;
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f, 1);
            rect.sizeDelta = new Vector2(-horizontalPadding * 2, height);
            rect.anchoredPosition = new Vector2(0, -top);
            text.alignment = TextAlignmentOptions.TopLeft;
        }
    }
}
