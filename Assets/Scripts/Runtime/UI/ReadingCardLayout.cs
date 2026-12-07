using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;

namespace ClassroomPrototype
{
    // Shared reading-card rhythm: section, title, body, then actions.
    [DefaultExecutionOrder(600)]
    public sealed class ReadingCardLayout : MonoBehaviour
    {
        [SerializeField] private RectTransform content, banner, actions, secondaryActions;
        [SerializeField] private TMP_Text section, title, body;
        [SerializeField] private bool gradient = true;
        [SerializeField] private bool singleRowActions;
        [SerializeField, Min(0)] private float minimumHeight;
        private bool welcome;
        private void OnEnable() => Canvas.preWillRenderCanvases += LateUpdate;
        private void OnDisable() => Canvas.preWillRenderCanvases -= LateUpdate;
        public void SetHeader(string label, bool useGradient)
        {
            section.text = label;
            gradient = useGradient;
            welcome = label == "01  /  WELCOME";
        }
        private void LateUpdate()
        {
            var card = (RectTransform)transform;
            const float pad = 24, gap = 24;
            if (welcome)
            {
                float availableWidth = ((RectTransform)card.parent).rect.width;
                card.anchorMin = card.anchorMax = new Vector2(.5f, .5f);
                float availableHeight = ((RectTransform)card.parent).rect.height;
                card.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Min(760, availableWidth * .86f, availableHeight * 1.12f));
            }
            float width = card.rect.width - pad * 2;
            if (width <= 0 || title == null || body == null)
                return;
            float inset = gradient ? 24 : 0;
            float labelHeight = section.GetPreferredValues(section.text, width - inset * 2, Mathf.Infinity).y;
            float titleHeight = title.GetPreferredValues(title.text, width - inset * 2, Mathf.Infinity).y;
            float headerHeight = labelHeight + 8 + titleHeight + (gradient ? 36 : 0);
            banner.gameObject.SetActive(gradient);
            Place(banner, 0, 0, width, headerHeight);
            Place(section.rectTransform, inset, gradient ? 16 : 0, width - inset * 2, labelHeight);
            Place(title.rectTransform, inset, (gradient ? 16 : 0) + labelHeight + 8, width - inset * 2, titleHeight);
            float y = headerHeight + gap;
            float bodyHeight = body.GetPreferredValues(body.text, width, Mathf.Infinity).y;
            Place(body.rectTransform, 0, y, width, bodyHeight);
            y += bodyHeight + 32;
            if (welcome)
                y = Mathf.Max(y, Mathf.Min(600, ((RectTransform)card.parent).rect.height * .88f) - pad * 2 - 112);
            else
                y = Mathf.Max(y, minimumHeight - pad * 2 - 112);
            y = Actions(actions, width, y, singleRowActions);
            if (secondaryActions != null && secondaryActions.gameObject.activeSelf)
                y = Actions(secondaryActions, width, y + 16);
            float height = y + pad * 2;
            card.anchorMin = new Vector2(card.anchorMin.x, .5f);
            card.anchorMax = new Vector2(card.anchorMax.x, .5f);
            card.pivot = new Vector2(.5f, .5f);
            card.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            var available = ((RectTransform)card.parent).rect.size;
            float scale = Mathf.Min(welcome ? 1.2f : 1, available.x * .94f / card.rect.width, available.y * .94f / height);
            card.localScale = Vector3.one * scale;
            card.anchoredPosition = new Vector2(card.anchoredPosition.x, 0);
            content.anchorMin = Vector2.zero;
            content.anchorMax = Vector2.one;
            content.offsetMin = new Vector2(pad, pad);
            content.offsetMax = new Vector2(-pad, -pad);
        }
        private static float Actions(RectTransform row, float width, float top, bool singleRow = false)
        {
            const float height = 112, gap = 16;
            var buttons = row.Cast<Transform>().Where(t => t.gameObject.activeSelf && t.GetComponent<UnityEngine.UI.Button>() != null).ToArray();
            if (buttons.Length == 0)
            {
                Place(row, 0, top, width, 0);
                return top;
            }
            float minimum = buttons.Max(t => t.GetComponentInChildren<TMP_Text>(true).GetPreferredValues(t.GetComponentInChildren<TMP_Text>(true).text, Mathf.Infinity, Mathf.Infinity).x + 48);
            int columns = Mathf.Clamp(Mathf.FloorToInt((width + gap) / (Mathf.Max(220, minimum) + gap)), 1, buttons.Length);
            if (singleRow)
                columns = buttons.Length;
            float w = columns == 1 && buttons.Length == 1 ? Mathf.Max(minimum, width * .65f) : (width - gap * (columns - 1)) / columns;
            for (int i = 0; i < buttons.Length; i++)
            {
                int line = i / columns, count = Mathf.Min(columns, buttons.Length - line * columns);
                float left = (width - count * w - (count - 1) * gap) * .5f;
                Place((RectTransform)buttons[i], left + (i % columns) * (w + gap), line * (height + gap), w, height);
            }
            float h = Mathf.CeilToInt((float)buttons.Length / columns) * (height + gap) - gap;
            Place(row, 0, top, width, h);
            return top + h;
        }
        private static void Place(RectTransform r, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = new Vector2(0, 1);
            r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
        }
    }
}
