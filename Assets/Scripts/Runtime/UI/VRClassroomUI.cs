using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace ClassroomPrototype
{
    // Reuse the existing buttons, dialogue and thought presenters in both modes.
    // Layout changes are runtime-only, so Desktop keeps its original Canvas layout.
    [DefaultExecutionOrder(100)]
    public sealed class VRClassroomUI : MonoBehaviour
    {
        [SerializeField] private ExperienceModeController mode;
        [SerializeField] private PrototypeSession session;
        [SerializeField] private DeveloperFlowPanel developerPanel;
        [SerializeField] private GameObject conversationPanel;
        [SerializeField] private GameObject quizPanel;
        [SerializeField] private ExperienceEndingController ending;
        [SerializeField] private ExperienceMenuController menus;
        [SerializeField] private ClassroomConversationController conversation;
        [SerializeField, Min(1)] private float conversationDistance = 1.5f;
        [SerializeField] private Canvas mainCanvas;
        [SerializeField] private RectTransform hud;
        [SerializeField] private RectTransform sessionPanel;
        [SerializeField] private RectTransform menuCard;
        [SerializeField] private GameObject curtain;
        [SerializeField] private BaseInputModule desktopInput;
        [SerializeField] private XRUIInputModule xrInput;
        [SerializeField] private GameObject[] controllers;
        [SerializeField] private Shader textShader;
        [SerializeField] private Material panelMaterial;
        [SerializeField] private VRInterfaceLayout layout;
        [SerializeField] private ExperienceUIContent presentation;
        [SerializeField] private RectTransform thoughtPanel;
        [SerializeField] private RectTransform additionalThoughtPanel;
        [SerializeField] private Transform[] thoughtProtectedTargets = System.Array.Empty<Transform>();
        [SerializeField] private AttentionCueController thoughtGuidance;
        [SerializeField] private GameObject[] desktopOnlyElements;
        [SerializeField] private VRRectLayout[] rectLayouts;
        [SerializeField] private VRTextLayout[] textLayouts;
        [SerializeField] private TMP_Text recenterLabel;
        [SerializeField, Min(1)] private float menuDistance = 2;
        [SerializeField] private Transform menuSeatAnchor;
        [SerializeField, Min(1)] private float subtitleDistance = 1.6f;
        [SerializeField, Range(.1f, 40)] private float subtitleFollowAngle = 2;
        private readonly List<RectState> rects = new List<RectState>();
        private readonly List<GraphicState> graphics = new List<GraphicState>();
        private readonly List<TextState> texts = new List<TextState>();
        private readonly Dictionary<Material, Material> fontMaterials = new Dictionary<Material, Material>();
        private readonly Dictionary<GameObject, bool> hidden = new Dictionary<GameObject, bool>();
        [SerializeField] private InputAction pauseAction = new InputAction("VR pause", InputActionType.Button);
        private GameObject subtitleObject;
        [SerializeField] private RectTransform[] additionalSubtitlePanels = System.Array.Empty<RectTransform>();
        private Canvas subtitleCanvas;
        private bool converted, following;
        private RenderMode originalRenderMode;
        private Camera originalCamera;
        private int originalSort;
        private bool originalScalerEnabled;
        private Quaternion subtitleRotation;
        private Vector2 thoughtReadingPosition;
        private Vector2 additionalThoughtReadingPosition;

        public bool IsVRLayout => converted;
        public bool IsMenuVisible => session.IsScenarioSelectionOpen || session.CustomFlowWantsPointer || (sessionPanel != null && sessionPanel.gameObject.activeInHierarchy) ||
            (menus != null && menus.IsOpen) ||
            (developerPanel != null && developerPanel.IsOpen) ||
            (conversationPanel != null && conversationPanel.activeInHierarchy && (conversation == null || conversation.WantsPointer)) ||
            (quizPanel != null && quizPanel.activeInHierarchy) ||
            (ending != null && (ending.Panel.activeInHierarchy || ending.CompletionPanel.activeInHierarchy));
        public Canvas SubtitleCanvas => subtitleCanvas;

        private void OnEnable()
        {
            mode.Ready += ApplyMode;
            mode.Recentered += Reposition;
            pauseAction.Enable();
        }

        private void Start()
        {
            if (mode.IsReady)
                ApplyMode();
        }

        private void OnDisable()
        {
            mode.Ready -= ApplyMode;
            mode.Recentered -= Reposition;
            pauseAction.Disable();
            RestoreDesktop();
        }

        private void OnDestroy() => pauseAction.Dispose();

        private void ApplyMode()
        {
            if (!mode.IsHeadTracked)
            {
                RestoreDesktop();
                return;
            }
            if (converted)
            {
                Reposition();
                return;
            }
            foreach (var rect in mainCanvas.GetComponentsInChildren<RectTransform>(true))
                rects.Add(new RectState(rect));
            foreach (var graphic in mainCanvas.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                graphics.Add(new GraphicState(graphic));
            foreach (var text in mainCanvas.GetComponentsInChildren<TMP_Text>(true))
                texts.Add(new TextState(text, text == recenterLabel));
            originalRenderMode = mainCanvas.renderMode;
            originalCamera = mainCanvas.worldCamera;
            originalSort = mainCanvas.sortingOrder;
            var scaler = mainCanvas.GetComponent<UnityEngine.UI.CanvasScaler>();
            originalScalerEnabled = scaler.enabled;
            scaler.enabled = false;
            converted = true;

            mainCanvas.renderMode = RenderMode.WorldSpace;
            mainCanvas.worldCamera = mode.ViewCamera;
            mainCanvas.sortingOrder = layout.menuSortingOrder;
            var root = (RectTransform)mainCanvas.transform;
            root.anchorMin = root.anchorMax = root.pivot = Vector2.one * .5f;
            root.sizeDelta = layout.canvasSize;
            root.localScale = Vector3.one * layout.menuScale;
            Stretch((RectTransform)sessionPanel.parent);
            Stretch(sessionPanel);
            menuCard.anchorMin = layout.menuAnchorMin;
            menuCard.anchorMax = layout.menuAnchorMax;
            menuCard.offsetMin = menuCard.offsetMax = Vector2.zero;
            var background = sessionPanel.GetComponent<UnityEngine.UI.Image>();
            background.color = Color.clear;
            background.raycastTarget = false;
            // The visible card should stop a UI ray even outside its buttons.
            menuCard.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            Hide(curtain);

            subtitleObject = new GameObject("VR Subtitles", typeof(RectTransform), typeof(Canvas),
                typeof(UnityEngine.UI.GraphicRaycaster), typeof(TrackedDeviceGraphicRaycaster));
            subtitleCanvas = subtitleObject.GetComponent<Canvas>();
            subtitleCanvas.renderMode = RenderMode.WorldSpace;
            subtitleCanvas.worldCamera = mode.ViewCamera;
            subtitleCanvas.sortingOrder = layout.subtitleSortingOrder;
            var subtitleRect = (RectTransform)subtitleObject.transform;
            subtitleRect.sizeDelta = layout.canvasSize;
            subtitleRect.localScale = Vector3.one * layout.subtitleScale;
            ConfigureRaycaster(subtitleObject.GetComponent<TrackedDeviceGraphicRaycaster>());
            hud.SetParent(subtitleRect, false);
            Stretch(hud);
            foreach (var panel in additionalSubtitlePanels)
                if (panel != null)
                {
                    panel.SetParent(subtitleRect, false);
                    Stretch(panel);
                }
            if (conversation != null && conversation.SubtitlePanel != null)
                conversation.SubtitlePanel.transform.SetParent(subtitleRect, false);

            foreach (var element in desktopOnlyElements)
                Hide(element);
            foreach (var item in rectLayouts)
                Layout(item.target, item.size, item.position);
            if (thoughtPanel != null)
                thoughtReadingPosition = thoughtPanel.anchoredPosition;
            if (additionalThoughtPanel != null)
                additionalThoughtReadingPosition = additionalThoughtPanel.anchoredPosition;
            foreach (var item in textLayouts)
                SetFont(item.target, item.fontSize);
            recenterLabel.text = presentation.recenterSeat;
            foreach (var state in graphics)
            {
                if (state.graphic is TMP_Text text)
                {
                    Material original = text.fontSharedMaterial;
                    if (!fontMaterials.TryGetValue(original, out Material font))
                    {
                        font = new Material(original) { name = original.name + " VR UI", shader = textShader };
                        font.SetFloat("_ZTestMode", (float)UnityEngine.Rendering.CompareFunction.Always);
                        fontMaterials.Add(original, font);
                    }
                    text.fontSharedMaterial = font;
                }
                else
                    state.graphic.material = panelMaterial;
            }
            desktopInput.enabled = false;
            xrInput.uiCamera = mode.ViewCamera;
            xrInput.enabled = true;
            mainCanvas.GetComponent<TrackedDeviceGraphicRaycaster>().enabled = true;
            foreach (var controller in controllers)
                controller.SetActive(true);
            Reposition();
            Canvas.ForceUpdateCanvases();
        }

        private void Update()
        {
            if (!converted || !pauseAction.WasPressedThisFrame())
                return;
            if (developerPanel != null && developerPanel.IsOpen)
            {
                developerPanel.Close();
                return;
            }
            if (menus != null && menus.Back())
                return;
            if (session.BackFromScenarioPreview())
                return;
            if (ending != null && ending.Phase == ExperienceEndingController.EndingPhase.Review)
                ending.BackToCompletion();
            else if (session.IsPaused)
                session.BeginOrResume();
            else if (session.CanPause)
                session.PauseSession();
        }

        private void LateUpdate()
        {
            if (!converted || mode.ViewCamera == null)
                return;
            Quaternion desired = ReadingRotation();
            float angle = Quaternion.Angle(subtitleRotation, desired);
            if (angle > subtitleFollowAngle)
                following = true;
            if (following)
            {
                subtitleRotation = Quaternion.Slerp(subtitleRotation, desired, 1 - Mathf.Exp(-layout.subtitleFollowSpeed * Time.unscaledDeltaTime));
                if (angle < layout.subtitleSettleAngle)
                    following = false;
            }
            subtitleObject.transform.SetPositionAndRotation(mode.ViewCamera.transform.position +
                subtitleRotation * Vector3.forward * subtitleDistance, subtitleRotation);
            PositionThoughts();
        }

        private void PositionThoughts()
        {
            var panel = additionalThoughtPanel != null && additionalThoughtPanel.gameObject.activeInHierarchy ? additionalThoughtPanel : thoughtPanel;
            if (panel == null || layout.thoughtAvoidanceOffsets == null || layout.thoughtAvoidanceOffsets.Length == 0)
                return;
            var readingPosition = panel == additionalThoughtPanel ? additionalThoughtReadingPosition : thoughtReadingPosition;
            var stack = panel.GetComponentInParent<SubtitleStackLayout>();
            bool stacked = stack != null && stack.isActiveAndEnabled;
            Vector2 best = readingPosition;
            if (stacked)
                best.y = panel.anchoredPosition.y;
            int bestOverlaps = int.MaxValue;
            float nearest = float.PositiveInfinity;
            foreach (var offset in layout.thoughtAvoidanceOffsets)
            {
                Vector2 candidate = readingPosition + offset;
                // The shared stack owns vertical clearance; target avoidance may
                // still choose a horizontal offset without sliding into the lecture.
                if (stacked)
                    candidate.y = panel.anchoredPosition.y;
                int overlaps = 0;
                foreach (var target in thoughtProtectedTargets)
                    if (ThoughtCovers(target, candidate, panel))
                        overlaps++;
                if (thoughtGuidance != null && ThoughtCovers(thoughtGuidance.Target, candidate, panel))
                    overlaps++;
                if (overlaps < bestOverlaps || (overlaps == bestOverlaps && offset.sqrMagnitude < nearest))
                {
                    best = candidate;
                    bestOverlaps = overlaps;
                    nearest = offset.sqrMagnitude;
                }
            }
            float blend = 1 - Mathf.Exp(-layout.subtitleFollowSpeed * Time.unscaledDeltaTime);
            panel.anchoredPosition = Vector2.Lerp(panel.anchoredPosition, best, blend);
        }

        private bool ThoughtCovers(Transform target, Vector2 candidate, RectTransform panel)
        {
            if (target == null || !target.gameObject.activeInHierarchy)
                return false;
            Vector3 relative = Quaternion.Inverse(subtitleRotation) * (target.position - mode.ViewCamera.transform.position);
            if (relative.z <= mode.ViewCamera.nearClipPlane)
                return false;
            float projection = subtitleDistance / (relative.z * layout.subtitleScale);
            Vector2 point = new Vector2(relative.x, relative.y) * projection;
            Rect area = panel.rect;
            area.position += candidate;
            float margin = layout.protectedTargetRadius * projection;
            area.min -= Vector2.one * margin;
            area.max += Vector2.one * margin;
            return area.Contains(point);
        }

        private Quaternion ReadingRotation()
        {
            var euler = mode.ViewCamera.transform.eulerAngles;
            return Quaternion.Euler(Mathf.Clamp(Mathf.DeltaAngle(0, euler.x), layout.subtitlePitchRange.x, layout.subtitlePitchRange.y), euler.y, 0);
        }

        private void PositionMenu()
        {
            // The seat anchor faces the blackboard and defines the calibrated eye
            // height. Never use the current head pitch, roll or gaze for menus.
            Transform anchor = mode.SeatAnchor != null ? mode.SeatAnchor : menuSeatAnchor != null ? menuSeatAnchor : mode.ViewCamera.transform;
            Vector3 forward = Vector3.ProjectOnPlane(anchor.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .01f)
                forward = Vector3.forward;
            mainCanvas.transform.SetPositionAndRotation(anchor.position + forward * menuDistance,
                Quaternion.LookRotation(forward, Vector3.up));
            if (conversationPanel != null)
            {
                var rect = (RectTransform)conversationPanel.transform;
                var position = rect.anchoredPosition3D;
                position.z = (conversationDistance - menuDistance) / layout.menuScale;
                rect.anchoredPosition3D = position;
                rect.localScale = Vector3.one * conversationDistance / menuDistance;
            }
        }

        private void Reposition()
        {
            if (!converted)
                return;
            PositionMenu();
            subtitleRotation = ReadingRotation();
            following = false;
            subtitleObject.transform.SetPositionAndRotation(mode.ViewCamera.transform.position + subtitleRotation * Vector3.forward * subtitleDistance, subtitleRotation);
        }

        private void RestoreDesktop()
        {
            if (!converted)
                return;
            converted = false;
            foreach (var controller in controllers)
                if (controller != null)
                    controller.SetActive(false);
            if (xrInput != null)
                xrInput.enabled = false;
            if (desktopInput != null)
                desktopInput.enabled = true;
            foreach (var state in rects)
                state.Restore();
            foreach (var state in graphics)
                state.Restore();
            foreach (var state in texts)
                state.Restore();
            foreach (var state in hidden)
                if (state.Key != null)
                    state.Key.SetActive(state.Value);
            if (mainCanvas != null)
            {
                mainCanvas.renderMode = originalRenderMode;
                mainCanvas.worldCamera = originalCamera;
                mainCanvas.sortingOrder = originalSort;
                mainCanvas.GetComponent<UnityEngine.UI.CanvasScaler>().enabled = originalScalerEnabled;
                mainCanvas.GetComponent<TrackedDeviceGraphicRaycaster>().enabled = false;
            }
            if (subtitleObject != null)
                Destroy(subtitleObject);
            foreach (var font in fontMaterials.Values)
                Destroy(font);
            rects.Clear();
            graphics.Clear();
            texts.Clear();
            hidden.Clear();
            fontMaterials.Clear();
        }

        private void Hide(GameObject target)
        {
            hidden[target] = target.activeSelf;
            target.SetActive(false);
        }
        private static void SetFont(TMP_Text text, float size)
        {
            text.enableAutoSizing = false;
            text.fontSize = size;
        }
        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        private static void Layout(Transform target, Vector2 size, Vector2 position)
        {
            var rect = (RectTransform)target;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }
        private static void ConfigureRaycaster(TrackedDeviceGraphicRaycaster raycaster)
        {
            // The reading panels deliberately render above scene geometry.
            raycaster.checkFor2DOcclusion = raycaster.checkFor3DOcclusion = false;
            raycaster.ignoreReversedGraphics = true;
        }

        private sealed class RectState
        {
            private readonly RectTransform rect;
            private readonly Transform parent;
            private readonly Vector2 min, max, pivot, size;
            private readonly Vector3 position, scale;
            private readonly Quaternion rotation;
            private readonly int sibling;
            public RectState(RectTransform value)
            {
                rect = value;
                parent = value.parent;
                min = value.anchorMin;
                max = value.anchorMax;
                pivot = value.pivot;
                size = value.sizeDelta;
                position = value.anchoredPosition3D;
                scale = value.localScale;
                rotation = value.localRotation;
                sibling = value.GetSiblingIndex();
            }
            public void Restore()
            {
                if (rect == null)
                    return;
                if (rect.parent != parent)
                    rect.SetParent(parent, false);
                // A shared scene root can be deactivating during shutdown. Unity rejects
                // sibling changes in that callback; normal live VR/desktop switches still restore order.
                if (rect.GetSiblingIndex() != sibling && (parent == null || parent.gameObject.activeInHierarchy))
                    rect.SetSiblingIndex(sibling);
                rect.anchorMin = min;
                rect.anchorMax = max;
                rect.pivot = pivot;
                rect.sizeDelta = size;
                rect.anchoredPosition3D = position;
                rect.localScale = scale;
                rect.localRotation = rotation;
            }
        }
        private sealed class GraphicState
        {
            public readonly UnityEngine.UI.Graphic graphic;
            private readonly Material material;
            private readonly Color color;
            private readonly bool raycast;
            public GraphicState(UnityEngine.UI.Graphic value)
            {
                graphic = value;
                material = value.material;
                color = value.color;
                raycast = value.raycastTarget;
            }
            public void Restore()
            {
                if (graphic != null)
                {
                    graphic.material = material;
                    graphic.color = color;
                    graphic.raycastTarget = raycast;
                }
            }
        }
        private sealed class TextState
        {
            private readonly TMP_Text text;
            private readonly Material font;
            private readonly float size;
            private readonly bool auto;
            private readonly string label;
            public TextState(TMP_Text value, bool restoreLabel)
            {
                text = value;
                font = value.fontSharedMaterial;
                size = value.fontSize;
                auto = value.enableAutoSizing;
                label = restoreLabel ? value.text : null;
            }
            public void Restore()
            {
                if (text != null)
                {
                    text.fontSharedMaterial = font;
                    text.fontSize = size;
                    text.enableAutoSizing = auto;
                    if (label != null)
                        text.text = label;
                }
            }
        }
    }
}
