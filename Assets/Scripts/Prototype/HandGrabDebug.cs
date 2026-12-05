using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ClassroomPrototype
{
    // Read-only diagnostics: no colliders, input raycasters or forced selections.
    [DefaultExecutionOrder(1000)]
    public sealed class HandGrabDebug : MonoBehaviour
    {
        [SerializeField] private ExperienceModeController mode;
        [SerializeField] private VRClassroomUI ui;
        [SerializeField] private DeskWritingInteraction writing;
        [SerializeField] private TrackedHandInteraction[] hands;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Shader backgroundShader, textOverlayShader;
        [SerializeField] private bool showPanel = false, showReach = false, writeLog = true;
        private Canvas canvas;
        private RectTransform panel;
        private TMP_Text heading;
        private TMP_Text[] columns;
        private LineRenderer[] rings;
        private Material lineMaterial;
        private Material panelMaterial, textMaterial;
        private bool logAvailable;
        private string[] previous;
        private float nextRefresh;
        private float nextSpatialLog;
        private float nextWritingLog;
        public string LogPath { get; private set; }
        public bool PanelVisible => showPanel;

        private void OnEnable()
        {
            if (mode == null || ui == null || writing == null || hands == null || hands.Length != 2)
            { Debug.LogError("[HandDebug] Missing scene references", this); enabled = false; return; }
            previous = new string[hands.Length];
            if (showPanel && canvas == null) CreateVisuals();
            if (writeLog)
            {
                try
                {
                    string folder = Path.Combine(Application.persistentDataPath, "HandDebug");
                    Directory.CreateDirectory(folder);
                    LogPath = Path.Combine(folder, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + "-" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".log");
                    File.WriteAllText(LogPath, string.Empty);
                    logAvailable = true;
                    Record("START Unity=" + Application.unityVersion + " scene=" + gameObject.scene.path);
                    Debug.Log("[HandDebug] Log: " + LogPath, this);
                }
                catch (Exception e) { Debug.LogWarning("[HandDebug] File log unavailable: " + e.Message, this); }
            }
        }

        private void OnDisable()
        {
            logAvailable = false;
            if (canvas != null) canvas.gameObject.SetActive(false);
            if (rings != null) foreach (var ring in rings) if (ring != null) ring.enabled = false;
        }
        private void OnDestroy()
        {
            if (canvas != null) Destroy(canvas.gameObject);
            if (rings != null) foreach (var ring in rings) if (ring != null) Destroy(ring.gameObject);
            if (lineMaterial != null) Destroy(lineMaterial);
            if (panelMaterial != null) Destroy(panelMaterial);
            if (textMaterial != null) Destroy(textMaterial);
        }
        public void TogglePanel() => showPanel = !showPanel;
        [ContextMenu("Write diagnostic snapshot")]
        public void Snapshot()
        {
            if (!Application.isPlaying) return;
            for (int i = 0; i < hands.Length; i++) Record("SNAPSHOT " + Report(hands[i], out _) + SpatialReport(hands[i]) + "|" + writing.WritingDiagnostic);
        }

        private void LateUpdate()
        {
            var keyboard = Keyboard.current;

            if (keyboard != null && keyboard.f9Key.wasPressedThisFrame) Snapshot();
            Camera camera = mode.ViewCamera;
            if (canvas != null) canvas.gameObject.SetActive(showPanel && camera != null);
            if (camera != null && canvas != null)
            {
                panel.SetPositionAndRotation(camera.transform.TransformPoint(new Vector3(0, .32f, 1.1f)), camera.transform.rotation);
                canvas.worldCamera = camera;
            }
            if (rings != null) for (int i = 0; i < hands.Length; i++) DrawReach(i);
            // Five samples per second; numeric motion does not flood the transition log.
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .2f;
            if (writing.IsHeld && Time.unscaledTime >= nextWritingLog)
            {
                nextWritingLog = Time.unscaledTime + .5f;
                Record(writing.WritingDiagnostic);
            }
            if (heading != null) heading.text = "HAND / PEN DEBUG     F8 hide   F9 snapshot\n" + writing.AvailabilityStatus;
            bool spatialSample = Time.unscaledTime >= nextSpatialLog;
            if (spatialSample) nextSpatialLog = Time.unscaledTime + 2f;
            for (int i = 0; i < hands.Length; i++)
            {
                string report = Report(hands[i], out string state);
                if (columns != null) columns[i].text = report;
                if (previous[i] != state || spatialSample && hands[i] != null && hands[i].IsTracked)
                { Record(report + SpatialReport(hands[i])); previous[i] = state; }
            }
        }

        private string SpatialReport(TrackedHandInteraction hand)
        {
            if (hand == null || !hand.IsTracked || hand.GrabInteractor == null) return "";
            var skeleton = hand.GetComponentInChildren<UnityEngine.XR.Hands.XRHandSkeletonDriver>();
            Transform thumb = null, index = null;
            if (skeleton != null) foreach (var joint in skeleton.jointTransformReferences)
            {
                if (joint.xrHandJointID == UnityEngine.XR.Hands.XRHandJointID.ThumbTip) thumb = joint.jointTransform;
                if (joint.xrHandJointID == UnityEngine.XR.Hands.XRHandJointID.IndexTip) index = joint.jointTransform;
            }
            var grabPosition = hand.GrabInteractor.transform.position;
            string value = "|GrabWorld=" + grabPosition.ToString("F3") + " PenWorld=" + writing.Pencil.position.ToString("F3");
            if (thumb != null && index != null)
            {
                var visual = (thumb.position + index.position) * .5f;
                value += " VisualPinchWorld=" + visual.ToString("F3") + " VisualGrabGapCm=" + (Vector3.Distance(visual, grabPosition) * 100).ToString("F1");
            }
            return value + " (LateUpdate sample; render pose may update later)";
        }

        public string Report(TrackedHandInteraction hand, out string state)
        {
            if (hand == null) { state = "Missing hand component"; return state; }
            var direct = hand.GrabInteractor;
            var pen = writing.GrabInteractable;
            bool tracked = hand.isActiveAndEnabled && hand.IsTracked;
            bool hover = direct != null && pen != null && direct.IsHovering(pen);
            bool held = direct != null && pen != null && direct.IsSelecting(pen);
            bool layers = direct != null && pen != null && (direct.interactionLayers.value & pen.interactionLayers.value) != 0;
            bool input = direct != null && direct.selectInput.manualPerformed;
            var sphere = direct != null ? direct.GetComponent<SphereCollider>() : null;
            float radius = sphere == null ? 0 : sphere.radius * Mathf.Max(Mathf.Abs(sphere.transform.lossyScale.x), Mathf.Abs(sphere.transform.lossyScale.y), Mathf.Abs(sphere.transform.lossyScale.z));
            Vector3 center = sphere != null ? sphere.transform.TransformPoint(sphere.center) : direct != null ? direct.transform.position : Vector3.zero;
            float distance = float.PositiveInfinity;
            bool colliderReady = false;
            if (pen != null) foreach (var collider in pen.colliders)
            {
                if (collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy) continue;
                colliderReady = true;
                distance = Mathf.Min(distance, Vector3.Distance(center, collider.ClosestPoint(center)));
            }
            string reason = !hand.isActiveAndEnabled ? "Hand component disabled" : !tracked ? hand.TrackingStatus :
                hand.SystemGesture ? "System gesture blocks input" :
                ui.IsVRLayout && ui.IsMenuVisible ? "Menu owns pinch input" :
                !writing.Available ? writing.AvailabilityStatus :
                direct == null || !direct.isActiveAndEnabled ? "Grab interactor disabled/missing" :
                pen == null || !pen.isActiveAndEnabled ? "Pen grab disabled/missing" :
                direct.interactionManager == null || direct.interactionManager != pen.interactionManager ? "Interaction managers missing/different" :
                !layers ? "Interaction layer mismatch" :
                !colliderReady ? "Pen collider disabled/missing" :
                held ? "HELD - move pen, open to release" :
                pen.isSelected ? "Pen held by another interactor" :
                !hand.Armed ? "Open thumb/index to arm" :
                !hover ? (distance > radius ? "Move pinch closer to pen" : "In geometric reach; XRI has no hover") :
                !hand.Pinching ? "READY - pinch thumb/index" :
                !input ? "Pinch detected; select input is OFF" : "Select sent; XRI has not selected";
            state = reason + "|" + tracked + "|" + hand.Armed + "|" + hand.Pinching + "|" + hover + "|" + held + "|" + input;
            string props = "";
            if (direct != null && hand.PickupProps != null) foreach (var item in hand.PickupProps)
            {
                if (item == null) continue;
                float gapToProp = float.PositiveInfinity;
                foreach (var c in item.colliders) if (c != null && c.enabled && c.gameObject.activeInHierarchy)
                    gapToProp = Mathf.Min(gapToProp, Vector3.Distance(center, c.ClosestPoint(center)));
                string status = item.name + ": enabled=" + item.isActiveAndEnabled + " hover=" + direct.IsHovering(item) + " held=" + direct.IsSelecting(item);
                state += "|" + status;
                props += "|" + status + " gapCm=" + (gapToProp * 100).ToString("F1");
            }
            string source = hand.RuntimePinch.HasValue ? "Meta aim " + (hand.RuntimePinch.Value ? "CLOSED" : "OPEN") : "joint-distance fallback";
            if (hand.RuntimePinch == false && hand.Pinching) source = "tips assist (Meta OPEN)";
            string gap = tracked ? (hand.PinchDistance * 1000).ToString("F0") + " mm" : "n/a";
            string reach = tracked && colliderReady ? (distance * 100).ToString("F1") + " / " + (radius * 100).ToString("F1") + " cm" : "n/a";
            return (hand.IsLeftHand ? "LEFT" : "RIGHT") + "  " + reason +
                "\nTracking: " + hand.TrackingStatus + "\nPinch source: " + source +
                "\nTip gap: " + gap + "   armed: " + hand.Armed +
                "\nPinch: " + hand.Pinching + "   select: " + input +
                "\nPen gap / reach: " + reach +
                "\nXRI hover: " + hover + "   held: " + held +
                "\nLayers: " + (direct == null ? "?" : direct.interactionLayers.value.ToString()) + "/" + (pen == null ? "?" : pen.interactionLayers.value.ToString()) +
                "\nInput: " + (direct == null ? "?" : direct.selectInput.inputSourceMode + " / " + direct.selectActionTrigger) + props;
        }

        private void Record(string value)
        {
            string entry = "[HandDebug] t=" + Time.unscaledTime.ToString("F2") + " frame=" + Time.frameCount + " " + value.Replace('\n', '|');
            Debug.Log(entry, this);
            if (!logAvailable || !writeLog || !isActiveAndEnabled) return;
            // Open only for the append: no disposed writer can survive a Play-mode
            // lifecycle change, and every completed entry is immediately on disk.
            try { File.AppendAllText(LogPath, entry + Environment.NewLine); }
            catch (Exception e) { logAvailable = false; Debug.LogWarning("[HandDebug] File logging stopped: " + e.Message, this); }
        }

        private void CreateVisuals()
        {
            var root = new GameObject("Hand debug panel (no raycast)", typeof(RectTransform), typeof(Canvas));
            panel = root.GetComponent<RectTransform>(); panel.sizeDelta = new Vector2(1100, 430); panel.localScale = Vector3.one * .00085f;
            canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
            var background = root.AddComponent<UnityEngine.UI.Image>(); background.color = new Color(.025f, .035f, .05f, .94f); background.raycastTarget = false;
            if (backgroundShader != null) { panelMaterial = new Material(backgroundShader); background.material = panelMaterial; }
            var selectedFont = font != null ? font : TMP_Settings.defaultFontAsset;
            if (textOverlayShader != null && selectedFont != null) { textMaterial = new Material(selectedFont.material); textMaterial.shader = textOverlayShader; }
            heading = Label("Title", new Vector2(20, -14), new Vector2(1060, 65), 26);
            columns = new TMP_Text[2]; rings = new LineRenderer[2];
            lineMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            lineMaterial.SetColor("_BaseColor", Color.cyan);
            for (int i = 0; i < 2; i++)
            {
                columns[i] = Label(i == 0 ? "Left" : "Right", new Vector2(20 + i * 540, -88), new Vector2(520, 330), 24);
                var ring = new GameObject("Hand debug reach " + i).AddComponent<LineRenderer>();
                ring.sharedMaterial = lineMaterial; ring.useWorldSpace = true; ring.loop = true; ring.positionCount = 48; ring.widthMultiplier = .0015f;
                ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; ring.receiveShadows = false;
                rings[i] = ring;
            }
        }
        private TMP_Text Label(string name, Vector2 position, Vector2 size, float fontSize)
        {
            var text = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.transform.SetParent(panel, false);
            var rect = text.rectTransform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1); rect.anchoredPosition = position; rect.sizeDelta = size;
            text.font = font != null ? font : TMP_Settings.defaultFontAsset; text.fontSize = fontSize; text.color = Color.white; text.raycastTarget = false; text.richText = false;
            if (textMaterial != null) text.fontSharedMaterial = textMaterial;
            return text;
        }
        private void DrawReach(int i)
        {
            var hand = hands[i]; var direct = hand != null ? hand.GrabInteractor : null;
            var sphere = direct != null ? direct.GetComponent<SphereCollider>() : null;
            var ring = rings[i]; ring.enabled = showPanel && showReach && hand != null && hand.IsTracked && sphere != null;
            if (!ring.enabled) return;
            for (int j = 0; j < ring.positionCount; j++)
            {
                float angle = j * Mathf.PI * 2 / ring.positionCount;
                ring.SetPosition(j, sphere.transform.TransformPoint(sphere.center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * sphere.radius));
            }
        }
    }
}

