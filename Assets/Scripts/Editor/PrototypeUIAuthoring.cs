using TMPro;
using UnityEditor;
using UnityEngine;

// TEMPORARY placeholder style used only by the prototype setup menus.
// Runtime layouts, content and scene references are authored data.
internal static class PrototypeUIAuthoring
{
    public static UnityEngine.UI.Button CreateButton(string name, Transform parent, string label, TMP_FontAsset font, float size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(UnityEngine.UI.LayoutElement));
        Undo.RegisterCreatedObjectUndo(go, "Create prototype button");
        go.layer = 5; go.transform.SetParent(parent, false);
        var image = go.GetComponent<UnityEngine.UI.Image>(); image.color = Color.white;
        var button = go.GetComponent<UnityEngine.UI.Button>(); button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = new Color(.12f, .27f, .33f); colors.highlightedColor = new Color(.24f, .46f, .54f);
        colors.pressedColor = new Color(.16f, .38f, .46f); colors.selectedColor = colors.highlightedColor; button.colors = colors;
        var nav = button.navigation; nav.mode = UnityEngine.UI.Navigation.Mode.None; button.navigation = nav;
        go.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1;
        var textObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.layer = 5; textObject.transform.SetParent(go.transform, false);
        var text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = font; text.fontSize = size; text.text = label; text.color = Color.white;
        text.textWrappingMode = TextWrappingModes.Normal; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
        text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = new Vector2(14, 7); text.rectTransform.offsetMax = new Vector2(-14, -7);
        return button;
    }
}
