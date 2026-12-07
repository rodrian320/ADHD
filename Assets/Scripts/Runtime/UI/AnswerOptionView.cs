using TMPro;
using UnityEngine;

namespace ClassroomPrototype
{
    [DisallowMultipleComponent]
    public sealed class AnswerOptionView : MonoBehaviour
    {
        [SerializeField] private TMP_Text label, selectionLabel;
        [SerializeField] private UnityEngine.UI.Image surface, background;
        private bool selected;
        public TMP_Text Label => label;
        public bool Selected => selected;
        public void SetSelected(bool value)
        {
            selected = value;
            selectionLabel.gameObject.SetActive(value);
            surface.gameObject.SetActive(value);
            background.color = value ? new Color32(143, 229, 210, 255) : new Color32(250, 246, 235, 255);
            Layout();
        }
        public float Height(float width)
        {
            return Mathf.Max(88, label.GetPreferredValues(label.text, width - 64, Mathf.Infinity).y + 40) + (selected ? 32 : 0);
        }
        public void Layout()
        {
            var rect = label.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(32, 16);
            rect.offsetMax = new Vector2(-32, selected ? -48 : -16);
        }
    }
}
