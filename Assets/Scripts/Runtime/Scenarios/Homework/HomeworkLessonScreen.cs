using TMPro;
using UnityEngine;

namespace ClassroomPrototype
{
    // A passive, in-world recording display. Its only clock is the lesson clock:
    // pausing, chapter restarts and developer seeks therefore stay synchronized.
    public sealed class HomeworkLessonScreen
    {
        private readonly RectTransform root, surface, progress;
        private readonly TMP_Text heading, working, annotation, timer, playback;
        private static readonly Color Ink = new Color32(32, 48, 65, 255);
        private static readonly Color Muted = new Color32(83, 101, 116, 255);
        private static readonly Color Teal = new Color32(13, 112, 111, 255);
        private readonly TMP_FontAsset font;
        private readonly Material textMaterial, panelMaterial;
        private string lastWorking;

        public HomeworkLessonScreen(TMP_Text original)
        {
            font = original.font;
            textMaterial = original.fontSharedMaterial;
            surface = (RectTransform)original.transform.parent;
            panelMaterial = surface.GetComponent<UnityEngine.UI.Image>().material;
            root = Rect("RecordedLesson", surface, 0, 0, 860, 500);
            root.anchorMin = root.anchorMax = new Vector2(.5f, .5f);
            root.pivot = new Vector2(.5f, .5f);
            root.anchoredPosition = Vector2.zero;
            original.enabled = false; // Preserve the scene registry's reference.
            Panel("Paper", 0, 0, 860, 500, new Color32(247, 248, 244, 255));
            heading = Label("StepHeading", "GETTING STARTED", 28, 18, 804, 84, 34, Teal);
            heading.fontStyle = FontStyles.Bold;
            working = Label("WorkedExample", "", 28, 108, 804, 242, 58, Ink);
            working.fontStyle = FontStyles.Bold;
            working.lineSpacing = 0;
            annotation = Label("TeachingNote", "", 28, 356, 804, 84, 32, Muted);
            Panel("PlayerFooter", 0, 448, 860, 52, Ink);
            Panel("Track", 24, 448, 812, 4, new Color32(74, 91, 104, 255));
            progress = Panel("Progress", 24, 448, 0, 4, new Color32(79, 203, 176, 255));
            playback = Label("Playback", "STARTING", 24, 462, 220, 34, 26, Color.white);
            timer = Label("Time", "0:00 / 0:00", 496, 462, 340, 34, 26, Color.white);
            timer.alignment = TextAlignmentOptions.TopRight;
        }

        public void Present(HomeworkCourseCue cue, float age, float elapsed, float duration, bool paused)
        {
            root.localScale = new Vector3(surface.rect.width / 860f, surface.rect.height / 500f, 1);
            HomeworkScreenStep step = null;
            if (cue != null && cue.screenSteps != null)
                foreach (var candidate in cue.screenSteps)
                {
                    if (candidate.at > age) break;
                    step = candidate;
                }
            heading.text = step != null ? step.heading : cue == null ? "BEFORE WE BEGIN" : "FOLLOW ALONG";
            string text = step != null ? step.working : cue == null ? "Two moves.\nOne unknown." : cue.board;
            annotation.text = (step != null ? step.annotation : "Keep both sides equal.\nOur goal: get x alone.").Replace("\n\n", "\n");
            if (text != lastWorking)
            {
                lastWorking = text;
                int lastLine = text.LastIndexOf('\n') + 1;
                working.text = text.Substring(0, lastLine) + "<color=#0D706F>" + text.Substring(lastLine) + "</color>";
                working.ForceMeshUpdate();
            }
            // Write only the new line; previously demonstrated steps remain visible.
            int prefix = text.LastIndexOf('\n') + 1;
            float write = step == null ? 1 : Mathf.Clamp01((age - step.at) / .55f);
            working.maxVisibleCharacters = write >= 1 ? int.MaxValue : prefix + Mathf.CeilToInt((text.Length - prefix) * write);
            float current = Mathf.Clamp(elapsed, 0, duration);
            progress.sizeDelta = new Vector2(812 * (duration > 0 ? current / duration : 0), 4);
            timer.text = FormatTime(current) + " / " + FormatTime(duration);
            playback.text = paused ? "PAUSED" : elapsed < 0 ? "STARTING" : elapsed >= duration ? "FINISHED" : "PLAYING";
        }

        private static string FormatTime(float value)
        {
            int seconds = Mathf.Max(0, Mathf.FloorToInt(value));
            return (seconds / 60) + ":" + (seconds % 60).ToString("00");
        }

        private static RectTransform Rect(string name, Transform parent, float x, float y, float width, float height)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private RectTransform Panel(string name, float x, float y, float width, float height, Color color)
        {
            var rect = Rect(name, root, x, y, width, height);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.material = panelMaterial;
            image.raycastTarget = false;
            return rect;
        }

        private TMP_Text Label(string name, string text, float x, float y, float width, float height, float size, Color color)
        {
            var rect = Rect(name, root, x, y, width, height);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSharedMaterial = textMaterial;
            label.fontSize = size;
            label.color = color;
            label.text = text;
            label.alignment = TextAlignmentOptions.TopLeft;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Truncate;
            label.raycastTarget = false;
            return label;
        }
    }
}
