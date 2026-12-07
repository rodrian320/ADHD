using TMPro;
using UnityEngine;

namespace ClassroomPrototype
{
    [DefaultExecutionOrder(610)]
    public sealed class QuestionCardLayout : MonoBehaviour
    {
        [SerializeField] private TMP_Text progress, question, instruction;
        [SerializeField] private RectTransform answers, actions, feedback;
        [SerializeField] private TMP_Text feedbackHeading, feedbackText;
        [SerializeField] private AnswerOptionView[] options;
        private void OnEnable() => Canvas.preWillRenderCanvases += Refresh;
        private void OnDisable() => Canvas.preWillRenderCanvases -= Refresh;
        private void LateUpdate() => Refresh();
        private void Refresh()
        {
            var card = (RectTransform)transform;
            var available = ((RectTransform)card.parent).rect.size;
            float cardWidth = Mathf.Min(1120, available.x * .92f);
            float width = cardWidth - 48;
            if (width <= 64)
                return;
            float y = 24;
            y = Text(progress, width, y) + 12;
            y = Text(question, width, y) + 20;
            if (instruction != null)
                y = Text(instruction, width, y) + 20;
            if (answers.gameObject.activeSelf)
            {
                float rowY = 0;
                foreach (var option in options)
                {
                    if (!option.gameObject.activeSelf)
                        continue;
                    float height = option.Height(width);
                    Place((RectTransform)option.transform, 0, rowY, width, height);
                    option.Layout();
                    rowY += height + 24;
                }
                float listHeight = Mathf.Max(0, rowY - 24);
                Place(answers, 24, y, width, listHeight);
                y += listHeight;
            }
            else if (feedback != null && feedback.gameObject.activeSelf)
            {
                float headingHeight = feedbackHeading.GetPreferredValues(feedbackHeading.text, width, Mathf.Infinity).y;
                float bodyHeight = feedbackText.GetPreferredValues(feedbackText.text, width, Mathf.Infinity).y;
                Place(feedbackHeading.rectTransform, 0, 0, width, headingHeight);
                Place(feedbackText.rectTransform, 0, headingHeight + 16, width, bodyHeight);
                Place(feedback, 24, y, width, headingHeight + 16 + bodyHeight);
                y += headingHeight + 16 + bodyHeight;
            }
            bool hasActions = false;
            foreach (Transform child in actions)
                if (child.gameObject.activeSelf && child.GetComponent<UnityEngine.UI.Button>() != null)
                    hasActions = true;
            if (hasActions)
            {
                Place(actions, 24, y + 28, width, 64);
                y += 92;
            }
            float heightTotal = y + 24;
            card.anchorMin = card.anchorMax = card.pivot = Vector2.one * .5f;
            card.sizeDelta = new Vector2(cardWidth, heightTotal);
            card.anchoredPosition = Vector2.zero;
            card.localScale = Vector3.one * Mathf.Min(1, available.y * .92f / heightTotal);
        }
        private static float Text(TMP_Text text, float width, float y)
        {
            float height = text.GetPreferredValues(text.text, width, Mathf.Infinity).y;
            Place(text.rectTransform, 24, y, width, height);
            return y + height;
        }
        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
