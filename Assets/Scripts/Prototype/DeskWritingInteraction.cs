using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ClassroomPrototype
{
    // Optional desk activity: never advances, pauses, or scores the narrative.
    [DefaultExecutionOrder(250)]
    public sealed class DeskWritingInteraction : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;
        [SerializeField] private ExperienceModeController view;
        [SerializeField] private Transform pencil, paper;
        [SerializeField] private GameObject phone;
        [SerializeField] private XRGrabInteractable grab;
        [SerializeField] private DeskWritingHand[] hands;
        [SerializeField] private Material paperMaterial;
        [SerializeField] private Vector2 paperSize = new Vector2(.34f, .43f);
        [SerializeField] private float contactTolerance = .02f;
        [Tooltip("Optional tip marker for replacement pen models. Local offset is used when unset.")]
        [SerializeField] private Transform penTip;
        [SerializeField] private Vector3 localTipOffset = new Vector3(0, 0, .114f);
        [SerializeField, Min(0)] private float liftOffMargin = .006f;
        [SerializeField, Min(0)] private float penetrationTolerance = .025f;
        [SerializeField, Range(.0005f, .005f)] private float inkWidth = .0018f;
        [SerializeField] private Color inkColor = new Color32(43, 48, 55, 255);
        [SerializeField, Range(0, .2f)] private float assistedWritingHeight = .18f;
        [SerializeField] private Material writingGuideMaterial;
        private LineRenderer writingGuide, writingCursor;
        private Rigidbody body;
        private Vector3 restPosition;
        private Quaternion restRotation;
        private Texture2D ink;
        private Material inkMaterial;
        private GameObject surface;
        private Color32[] pixels;
        private bool desktopHeld, desktopOnPaper, wasAvailable, dirty;
        private Vector2? previousPoint;
        private const int Resolution = 512;
        public bool Available => session != null && view != null && view.IsReady && session.IsRunning &&
            !session.IsPaused && !session.IsTransitioning && !session.IsSettingsOpen && !session.IsDeveloperMenuOpen;
        public bool PropsVisible => session != null && !session.IsClassroomPreview && !session.IsTransitioning &&
            (session.IsRunning || session.IsPaused && !session.IsFlowStep && !session.IsOpening);
        public bool IsHeld => desktopHeld || (grab != null && grab.isSelected);
        public int InkSegments { get; private set; }
        public bool IsWriting { get; private set; }
        public bool IsAssistedWriting { get; private set; }
        public Transform Pencil => pencil;
        public XRGrabInteractable GrabInteractable => grab;
        public string AvailabilityStatus => session == null ? "Session missing" :
            view == null || !view.IsReady ? "View not ready" :
            !session.IsRunning ? "Classroom not running" :
            session.IsPaused ? "Session paused" :
            session.IsTransitioning ? "Transition in progress" :
            session.IsSettingsOpen ? "Settings open" :
            session.IsDeveloperMenuOpen ? "Developer menu open" : "Available";
        public Vector3 Tip => penTip != null ? penTip.position : pencil.TransformPoint(localTipOffset);
        public Vector3 PaperCenter => paper.position + paper.up * (paper.lossyScale.y * .5f + .001f);

        // Read by the existing hand diagnostic log; use the same gates as the ink sampler.
        public string WritingStatus
        {
            get
            {
                if (!Available) return AvailabilityStatus;
                if (!IsHeld) return "Pen not held";
                if (desktopHeld && !desktopOnPaper) return "Mouse off paper";
                if (IsAssistedWriting && IsWriting) return "Assisted writing";
                Vector3 axis = penTip != null ? penTip.forward : pencil.forward;
                if (Vector3.Dot(axis, -paper.up) < -.1f) return "Tip points away from paper";
                Vector3 offset = Quaternion.Inverse(paper.rotation) * (Tip - PaperCenter);
                if (Mathf.Abs(offset.x) > paperSize.x * .5f || Mathf.Abs(offset.z) > paperSize.y * .5f) return "Tip outside paper";
                if (offset.y > contactTolerance + (IsWriting ? liftOffMargin : 0)) return "Tip above paper";
                if (offset.y < -penetrationTolerance) return "Tip below paper";
                return IsWriting ? "Writing" : "Contact ready";
            }
        }
        public string WritingDiagnostic => "InkStatus=" + WritingStatus + " Held=" + IsHeld +
            " TipWorld=" + Tip.ToString("F3") + " PaperCenter=" + PaperCenter.ToString("F3") +
            " TipHeightCm=" + (Vector3.Dot(Tip - PaperCenter, paper.up) * 100).ToString("F1") +
            " PaperOffsetCm=" + (Quaternion.Inverse(paper.rotation) * (Tip - PaperCenter) * 100).ToString("F1") +
            " TipDownDot=" + Vector3.Dot(penTip != null ? penTip.forward : pencil.forward, -paper.up).ToString("F2") +
            " InkSegments=" + InkSegments;
        private void Awake()
        {
            body = pencil.GetComponent<Rigidbody>();
            restPosition = pencil.position; restRotation = pencil.rotation;
            body.isKinematic = true;
            ink = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, false);
            ink.name = "Session paper ink"; ink.wrapMode = TextureWrapMode.Clamp;
            ink.filterMode = FilterMode.Bilinear;
            pixels = new Color32[Resolution * Resolution];
            surface = GameObject.CreatePrimitive(PrimitiveType.Quad);
            surface.name = "Writable paper surface";
            Destroy(surface.GetComponent<Collider>());
            surface.transform.SetParent(transform, true);
            surface.transform.SetPositionAndRotation(PaperCenter, paper.rotation * Quaternion.Euler(90, 0, 0));
            surface.transform.localScale = new Vector3(paperSize.x, paperSize.y, 1);
            inkMaterial = new Material(paperMaterial);
            inkMaterial.SetTexture("_BaseMap", ink);
            surface.GetComponent<Renderer>().sharedMaterial = inkMaterial;
            ClearPaper();
            SetPropsVisible(false);
        }

        private void OnEnable()
        {
            grab.selectEntered.AddListener(OnPenSelected);
            grab.selectExited.AddListener(OnPenReleased);
            session.SessionStarted += RestartActivity;
            session.SessionEnded += EndActivity;
            session.ClassroomExited += EndActivity;
            session.SessionPaused += PutBack;
        }
        private void OnDisable()
        {
            grab.selectEntered.RemoveListener(OnPenSelected);
            grab.selectExited.RemoveListener(OnPenReleased);
            session.SessionStarted -= RestartActivity;
            session.SessionEnded -= EndActivity;
            session.ClassroomExited -= EndActivity;
            session.SessionPaused -= PutBack;
            PutBack();
        }
        private void OnDestroy()
        {
            if (writingGuide != null) Destroy(writingGuide.gameObject);
            if (writingCursor != null) Destroy(writingCursor.gameObject);
            if (surface != null) Destroy(surface);
            if (ink != null) Destroy(ink);
            if (inkMaterial != null) Destroy(inkMaterial);
        }
        private void RestartActivity() { PutBack(); ClearPaper(); }
        private void EndActivity() { PutBack(); if (surface != null) surface.SetActive(false); }
        private void OnPenSelected(UnityEngine.XR.Interaction.Toolkit.SelectEnterEventArgs _) => EndStroke();
        private void OnPenReleased(UnityEngine.XR.Interaction.Toolkit.SelectExitEventArgs _) => EndStroke();
        private void EndStroke()
        {
            previousPoint = null; IsWriting = IsAssistedWriting = false;
            if (writingGuide != null) writingGuide.enabled = false;
            if (writingCursor != null) writingCursor.enabled = false;
        }

        public void PutBack()
        {
            if (body == null) return;
            foreach (var hand in hands) if (hand != null) hand.SetAvailable(false);
            grab.enabled = false;
            desktopHeld = false;
            body.isKinematic = true;
            pencil.SetPositionAndRotation(restPosition, restRotation);
            EndStroke();
        }

        private void SetPropsVisible(bool visible)
        {
            if (pencil.gameObject.activeSelf != visible) pencil.gameObject.SetActive(visible);
            if (phone != null && phone.activeSelf != visible) phone.SetActive(visible);
        }

        private void Update()
        {
            bool available = Available;
            if (!available && wasAvailable) PutBack();
            wasAvailable = available;
            SetPropsVisible(PropsVisible);
            surface.SetActive(available || session.IsRunning || session.IsPaused && !session.IsFlowStep);
            bool vr = available && view.ActiveMode == ExperienceModeController.ExperienceMode.VR;
            grab.enabled = vr;
            foreach (var hand in hands) hand.SetAvailable(vr);
            if (!available) { EndStroke(); return; }
            if (!IsHeld) body.isKinematic = false;
            if (!vr) ReadDesktop();
            if (!IsHeld && (pencil.position.y < restPosition.y - .35f || Vector3.Distance(pencil.position, restPosition) > 1.2f))
                PutBack();
        }

        private void LateUpdate()
        {
            // Sample after XRI/physics pose updates, so ink follows the visible tip.
            surface.transform.SetPositionAndRotation(PaperCenter, paper.rotation * Quaternion.Euler(90, 0, 0));
            if (Available && IsHeld && (!desktopHeld || desktopOnPaper)) DrawAtTip(); else EndStroke();
            if (dirty) { ink.SetPixels32(pixels); ink.Apply(false); dirty = false; }
        }

        private void ReadDesktop()
        {
            desktopOnPaper = false;
            var mouse = Mouse.current;
            if (mouse == null || view.ViewCamera == null) return;
            Ray ray = view.ViewCamera.ScreenPointToRay(mouse.position.ReadValue());
            if (!desktopHeld && mouse.rightButton.wasPressedThisFrame &&
                pencil.GetComponent<Collider>().Raycast(ray, out _, 3))
            { desktopHeld = true; body.isKinematic = true; }
            if (!desktopHeld) return;
            if (!mouse.rightButton.isPressed)
            { desktopHeld = false; body.isKinematic = false; EndStroke(); return; }
            var plane = new Plane(paper.up, PaperCenter);
            if (!plane.Raycast(ray, out float distance) || distance > 3) { EndStroke(); return; }
            Vector3 point = ray.GetPoint(distance);
            bool onPaper = TryPaperPoint(point, out _);
            desktopOnPaper = onPaper;
            pencil.rotation = Quaternion.LookRotation(-paper.up, paper.forward);
            pencil.position += point + paper.up * (onPaper ? .001f : .025f) - Tip;
        }

        private bool TryPaperPoint(Vector3 world, out Vector2 point)
        {
            Vector3 offset = Quaternion.Inverse(paper.rotation) * (world - PaperCenter);
            point = new Vector2(offset.x / paperSize.x + .5f, offset.z / paperSize.y + .5f);
            float maxHeight = contactTolerance + (IsWriting ? liftOffMargin : 0);
            return offset.y >= -penetrationTolerance && offset.y <= maxHeight &&
                point.x >= 0 && point.x <= 1 && point.y >= 0 && point.y <= 1;
        }

        private void DrawAtTip()
        {
            // Selection is required by the caller. Accept shallow writing angles and small tracking overshoot.
            Vector3 direction = penTip != null ? penTip.forward : pencil.forward;
            if (Vector3.Dot(direction, -paper.up) < -.1f || !TryWritingPoint(direction, out var point, out bool assisted))
            { EndStroke(); return; }
            IsWriting = true;
            IsAssistedWriting = assisted;
            UpdateWritingGuide(point, assisted);
            Vector2 end = point * (Resolution - 1);
            Vector2 start = previousPoint.HasValue ? previousPoint.Value * (Resolution - 1) : end;
            if (previousPoint.HasValue && Vector2.Distance(start, end) < .35f) return;
            // A tracking jump must not draw a line across the entire page.
            if (Vector2.Scale(point - (previousPoint ?? point), paperSize).magnitude > .08f) start = end;
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(start, end)));
            float radiusX = Mathf.Max(.5f, inkWidth * .5f / paperSize.x * (Resolution - 1));
            float radiusY = Mathf.Max(.5f, inkWidth * .5f / paperSize.y * (Resolution - 1));
            int extentX = Mathf.CeilToInt(radiusX), extentY = Mathf.CeilToInt(radiusY);
            Color32 color = inkColor;
            for (int i = 0; i <= steps; i++)
            {
                Vector2 p = Vector2.Lerp(start, end, i / (float)steps);
                int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.y);
                for (int dy = -extentY; dy <= extentY; dy++) for (int dx = -extentX; dx <= extentX; dx++)
                {
                    if (dx * dx / (radiusX * radiusX) + dy * dy / (radiusY * radiusY) > 1) continue;
                    int px = x + dx, py = y + dy;
                    if (px >= 0 && px < Resolution && py >= 0 && py < Resolution)
                        pixels[py * Resolution + px] = color;
                }
            }
            previousPoint = point; dirty = true; InkSegments++;
        }

        private bool TryWritingPoint(Vector3 direction, out Vector2 point, out bool assisted)
        {
            assisted = false;
            if (TryPaperPoint(Tip, out point)) return true;
            if (desktopHeld || view.ActiveMode != ExperienceModeController.ExperienceMode.VR) return false;
            float height = Vector3.Dot(Tip - PaperCenter, paper.up);
            float downward = Vector3.Dot(direction, -paper.up);
            // A short, downward extension only: neither a distant pointer nor infinite air writing.
            if (height <= contactTolerance || height > assistedWritingHeight || downward < .5f) return false;
            float reach = height / downward;
            if (reach > .24f || !TryPaperPoint(Tip + direction * reach, out point)) return false;
            assisted = true;
            return true;
        }

        private LineRenderer CreateGuide(string name, int count, float width)
        {
            var line = new GameObject(name, typeof(LineRenderer)).GetComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = writingGuideMaterial;
            line.useWorldSpace = true; line.positionCount = count;
            line.startWidth = line.endWidth = width;
            line.startColor = line.endColor = new Color(.1f, .65f, 1, .7f);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private void UpdateWritingGuide(Vector2 point, bool assisted)
        {
            if (writingGuideMaterial == null) return;
            if (writingGuide == null) writingGuide = CreateGuide("Pen to paper guide", 2, .0007f);
            if (writingCursor == null)
            {
                writingCursor = CreateGuide("Writing contact cursor", 24, .0007f);
                writingCursor.loop = true;
            }
            Vector3 hit = PaperCenter + paper.right * ((point.x - .5f) * paperSize.x) +
                paper.forward * ((point.y - .5f) * paperSize.y) + paper.up * .001f;
            writingGuide.enabled = assisted;
            writingGuide.SetPosition(0, Tip); writingGuide.SetPosition(1, hit);
            writingCursor.enabled = !desktopHeld;
            for (int i = 0; i < 24; i++)
            {
                float angle = i * Mathf.PI * 2 / 24;
                writingCursor.SetPosition(i, hit + .003f * (paper.right * Mathf.Cos(angle) + paper.forward * Mathf.Sin(angle)));
            }
        }

        public void ClearPaper()
        {
            if (pixels == null) return;
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(240, 232, 207, 255);
            ink.SetPixels32(pixels); ink.Apply(false);
            EndStroke(); dirty = false; InkSegments = 0;
        }
    }
}


