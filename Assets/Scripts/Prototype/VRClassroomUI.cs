using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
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
        [SerializeField, Min(1)] private float menuDistance = 2;
        [SerializeField] private Transform menuSeatAnchor;
        [SerializeField, Min(1)] private float subtitleDistance = 1.6f;
        [SerializeField, Range(5, 40)] private float subtitleFollowAngle = 20;
        private readonly List<RectState> rects = new List<RectState>();
        private readonly List<GraphicState> graphics = new List<GraphicState>();
        private readonly List<TextState> texts = new List<TextState>();
        private readonly Dictionary<Material, Material> fontMaterials = new Dictionary<Material, Material>();
        private readonly Dictionary<GameObject, bool> hidden = new Dictionary<GameObject, bool>();
        private readonly InputAction pauseAction = new InputAction("VR pause", InputActionType.Button);
        private GameObject subtitleObject;
        private Canvas subtitleCanvas;
        private bool converted, following;
        private RenderMode originalRenderMode;
        private Camera originalCamera;
        private int originalSort;
        private bool originalScalerEnabled;
        private Quaternion subtitleRotation;

        public bool IsVRLayout => converted;
        public bool IsMenuVisible => sessionPanel != null && sessionPanel.gameObject.activeInHierarchy;
        public Canvas SubtitleCanvas => subtitleCanvas;

        private void Awake()
        {
            pauseAction.AddBinding("<XRController>{LeftHand}/secondaryButton");
            pauseAction.AddBinding("<XRController>{RightHand}/secondaryButton");
        }

        private void OnEnable()
        {
            mode.Ready += ApplyMode;
            mode.Recentered += Reposition;
            pauseAction.Enable();
        }

        private void Start() { if (mode.IsReady) ApplyMode(); }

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
            if (!mode.IsHeadTracked) { RestoreDesktop(); return; }
            if (converted) { Reposition(); return; }
            foreach (var rect in mainCanvas.GetComponentsInChildren<RectTransform>(true)) rects.Add(new RectState(rect));
            foreach (var graphic in mainCanvas.GetComponentsInChildren<UnityEngine.UI.Graphic>(true)) graphics.Add(new GraphicState(graphic));
            foreach (var text in mainCanvas.GetComponentsInChildren<TMP_Text>(true)) texts.Add(new TextState(text));
            originalRenderMode = mainCanvas.renderMode;
            originalCamera = mainCanvas.worldCamera;
            originalSort = mainCanvas.sortingOrder;
            var scaler = mainCanvas.GetComponent<UnityEngine.UI.CanvasScaler>();
            originalScalerEnabled = scaler.enabled;
            scaler.enabled = false;
            converted = true;

            mainCanvas.renderMode = RenderMode.WorldSpace;
            mainCanvas.worldCamera = mode.ViewCamera;
            mainCanvas.sortingOrder = 30;
            var root = (RectTransform)mainCanvas.transform;
            root.anchorMin = root.anchorMax = root.pivot = Vector2.one * .5f;
            root.sizeDelta = new Vector2(1280, 800);
            root.localScale = Vector3.one * .002f;
            Stretch((RectTransform)sessionPanel.parent);
            Stretch(sessionPanel);
            menuCard.anchorMin = new Vector2(.08f, .05f);
            menuCard.anchorMax = new Vector2(.92f, .95f);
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
            subtitleCanvas.sortingOrder = 20;
            var subtitleRect = (RectTransform)subtitleObject.transform;
            subtitleRect.sizeDelta = new Vector2(1280, 800);
            subtitleRect.localScale = Vector3.one * .0016f;
            ConfigureRaycaster(subtitleObject.GetComponent<TrackedDeviceGraphicRaycaster>());
            hud.SetParent(subtitleRect, false);
            Stretch(hud);

            Hide(hud.Find("Task").gameObject);
            Hide(hud.Find("InputHint").gameObject);
            Layout(hud.Find("SpokenDialogue"), new Vector2(1000, 150), new Vector2(0, 195));
            Layout(hud.Find("InnerThoughtPanel"), new Vector2(1000, 166), new Vector2(0, -195));
            Layout(hud.Find("ArrivalHint"), new Vector2(850, 92), Vector2.zero);
            Layout(hud.Find("FaceTeacher"), new Vector2(340, 74), new Vector2(-190, -345));
            Layout(hud.Find("Pause"), new Vector2(300, 74), new Vector2(150, -345));
            hud.Find("FaceTeacher").GetComponentInChildren<TMP_Text>(true).text = "Recenter seat";

            SetFont(menuCard.Find("Content/Title"), 38);
            SetFont(menuCard.Find("Content/Message"), 30);
            SetFont(hud.Find("InnerThoughtPanel/Thought"), 32);
            SetFont(hud.Find("InnerThoughtPanel/SourceLabel"), 20);
            SetFont(hud.Find("SpokenDialogue/Dialogue"), 32);
            SetFont(hud.Find("SpokenDialogue/Speaker"), 20);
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
                else state.graphic.material = panelMaterial;
            }
            desktopInput.enabled = false;
            xrInput.uiCamera = mode.ViewCamera;
            xrInput.enabled = true;
            mainCanvas.GetComponent<TrackedDeviceGraphicRaycaster>().enabled = true;
            foreach (var controller in controllers) controller.SetActive(true);
            Reposition();
            Canvas.ForceUpdateCanvases();
        }

        private void Update()
        {
            if (!converted || !pauseAction.WasPressedThisFrame()) return;
            if (session.IsRunning || session.IsOpening) session.PauseSession();
            else if (session.IsPaused) session.BeginOrResume();
            else PositionMenu();
        }

        private void LateUpdate()
        {
            if (!converted || mode.ViewCamera == null) return;
            Quaternion desired = ReadingRotation();
            float angle = Quaternion.Angle(subtitleRotation, desired);
            if (angle > subtitleFollowAngle) following = true;
            if (following)
            {
                subtitleRotation = Quaternion.Slerp(subtitleRotation, desired, 1 - Mathf.Exp(-5 * Time.unscaledDeltaTime));
                if (angle < 2) following = false;
            }
            subtitleObject.transform.SetPositionAndRotation(mode.ViewCamera.transform.position +
                subtitleRotation * Vector3.forward * subtitleDistance, subtitleRotation);
        }

        private Quaternion ReadingRotation()
        {
            var euler = mode.ViewCamera.transform.eulerAngles;
            return Quaternion.Euler(Mathf.Clamp(Mathf.DeltaAngle(0, euler.x), -20, 25), euler.y, 0);
        }

        private void PositionMenu()
        {
            // The seat anchor faces the blackboard and defines the calibrated eye
            // height. Never use the current head pitch, roll or gaze for menus.
            Transform anchor = menuSeatAnchor != null ? menuSeatAnchor : mode.ViewCamera.transform;
            Vector3 forward = Vector3.ProjectOnPlane(anchor.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .01f) forward = Vector3.forward;
            mainCanvas.transform.SetPositionAndRotation(anchor.position + forward * menuDistance,
                Quaternion.LookRotation(forward, Vector3.up));
        }

        private void Reposition()
        {
            if (!converted) return;
            PositionMenu();
            subtitleRotation = ReadingRotation();
            following = false;
            subtitleObject.transform.SetPositionAndRotation(mode.ViewCamera.transform.position + subtitleRotation * Vector3.forward * subtitleDistance, subtitleRotation);
        }

        private void RestoreDesktop()
        {
            if (!converted) return;
            converted = false;
            foreach (var controller in controllers) if (controller != null) controller.SetActive(false);
            if (xrInput != null) xrInput.enabled = false;
            if (desktopInput != null) desktopInput.enabled = true;
            foreach (var state in rects) state.Restore();
            foreach (var state in graphics) state.Restore();
            foreach (var state in texts) state.Restore();
            foreach (var state in hidden) if (state.Key != null) state.Key.SetActive(state.Value);
            if (mainCanvas != null)
            {
                mainCanvas.renderMode = originalRenderMode;
                mainCanvas.worldCamera = originalCamera;
                mainCanvas.sortingOrder = originalSort;
                mainCanvas.GetComponent<UnityEngine.UI.CanvasScaler>().enabled = originalScalerEnabled;
                mainCanvas.GetComponent<TrackedDeviceGraphicRaycaster>().enabled = false;
            }
            if (subtitleObject != null) Destroy(subtitleObject);
            foreach (var font in fontMaterials.Values) Destroy(font);
            rects.Clear(); graphics.Clear(); texts.Clear(); hidden.Clear(); fontMaterials.Clear();
        }

        private void Hide(GameObject target) { hidden[target] = target.activeSelf; target.SetActive(false); }
        private static void SetFont(Transform target, float size) { var text = target.GetComponent<TMP_Text>(); text.enableAutoSizing = false; text.fontSize = size; }
        private static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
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
            { rect = value; parent = value.parent; min = value.anchorMin; max = value.anchorMax; pivot = value.pivot; size = value.sizeDelta; position = value.anchoredPosition3D; scale = value.localScale; rotation = value.localRotation; sibling = value.GetSiblingIndex(); }
            public void Restore()
            {
                if (rect == null) return;
                rect.SetParent(parent, false); rect.SetSiblingIndex(sibling);
                rect.anchorMin = min; rect.anchorMax = max; rect.pivot = pivot; rect.sizeDelta = size;
                rect.anchoredPosition3D = position; rect.localScale = scale; rect.localRotation = rotation;
            }
        }
        private sealed class GraphicState
        {
            public readonly UnityEngine.UI.Graphic graphic;
            private readonly Material material;
            private readonly Color color;
            private readonly bool raycast;
            public GraphicState(UnityEngine.UI.Graphic value) { graphic = value; material = value.material; color = value.color; raycast = value.raycastTarget; }
            public void Restore() { if (graphic != null) { graphic.material = material; graphic.color = color; graphic.raycastTarget = raycast; } }
        }
        private sealed class TextState
        {
            private readonly TMP_Text text;
            private readonly Material font;
            private readonly float size;
            private readonly bool auto;
            private readonly string label;
            public TextState(TMP_Text value) { text = value; font = value.fontSharedMaterial; size = value.fontSize; auto = value.enableAutoSizing; label = value.name == "Label" ? value.text : null; }
            public void Restore() { if (text != null) { text.fontSharedMaterial = font; text.fontSize = size; text.enableAutoSizing = auto; if (label != null) text.text = label; } }
        }
    }
}
