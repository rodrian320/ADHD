using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public static class InspectClassroomUI
{
    public static string Board()
    {
        return string.Join("\n", Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(t => t.name.Contains("Board") || t.name == "VRSeatAnchor")
            .Select(t => Path(t) + " position=" + t.position + " rotation=" + t.eulerAngles + " scale=" + t.lossyScale +
                " bounds=" + (t.GetComponent<Renderer>() != null ? t.GetComponent<Renderer>().bounds.ToString() : "none")));
    }
    static string Path(Transform t) => t.parent != null ? Path(t.parent) + "/" + t.name : t.name;
    public static string Run()
    {
        var report = new StringBuilder();
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            report.AppendLine($"CANVAS {Path(canvas.transform)} mode={canvas.renderMode} sort={canvas.sortingOrder} camera={canvas.worldCamera?.name}");
            foreach (var r in canvas.GetComponentsInChildren<RectTransform>(true))
            {
                var text = r.GetComponent<TMP_Text>();
                var image = r.GetComponent<UnityEngine.UI.Image>();
                report.AppendLine($" {Path(r)} active={r.gameObject.activeSelf} size={r.rect.size} anchors={r.anchorMin}/{r.anchorMax} pivot={r.pivot} pos={r.anchoredPosition} scale={r.localScale}" +
                    (text != null ? $" text={text.text.Replace("\n", "|")} font={text.fontSize} shader={text.fontSharedMaterial?.shader.name}" : "") +
                    (image != null ? $" image={image.color} raycast={image.raycastTarget}" : ""));
            }
        }
        foreach (var text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name == "BoardText"))
        {
            report.AppendLine($"BOARD {Path(text.transform)} type={text.GetType().Name} world={text.transform.position} rotation={text.transform.eulerAngles} size={text.rectTransform.rect.size} scale={text.transform.lossyScale} font={text.fontSize} text={text.text.Replace("\n", "|")} material={text.fontSharedMaterial?.name} shader={text.fontSharedMaterial?.shader.name} matpath={UnityEditor.AssetDatabase.GetAssetPath(text.fontSharedMaterial)}");
        }
        foreach (var es in Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            report.AppendLine("EVENTSYSTEM " + Path(es.transform) + ": " + string.Join(",", es.GetComponents<Component>().Select(c => c.GetType().Name)));
        Directory.CreateDirectory("Builds/Verification/VRMigrationStep3");
        File.WriteAllText("Builds/Verification/VRMigrationStep3/UI-Before.txt", report.ToString());
        return report.ToString();
    }
}
