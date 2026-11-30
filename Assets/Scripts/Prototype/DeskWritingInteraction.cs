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
        [SerializeField] private XRGrabInteractable grab;
        [SerializeField] private DeskWritingHand[] hands;
        [SerializeField] private Material paperMaterial;
        [SerializeField] private Vector2 paperSize = new Vector2(.34f, .43f);
        [SerializeField] private float contactTolerance = .012f;
        private Rigidbody body;
        private Vector3 restPosition;
        private Quaternion restRotation;
        private Texture2D ink;
        private Material inkMaterial;
        private GameObject surface;
        private Color32[] pixels;
        private bool desktopHeld, wasAvailable, dirty;
        private Vector2? previousPoint;
        private const int Resolution = 512;
        public bool Available => session != null && view.IsReady && session.IsRunning &&
            !session.IsPaused && !session.IsTransitioning && !session.IsSettingsOpen && !session.IsDeveloperMenuOpen;
        public bool IsHeld => desktopHeld || (grab != null && grab.isSelected);
        public int InkSegments { get; private set; }
        public Transform Pencil => pencil;
        public XRGrabInteractable GrabInteractable => grab;
        public string AvailabilityStatus => session == null ? "Session missing" :
            view == null || !view.IsReady ? "View not ready" :
            !session.IsRunning ? "Classroom not running" :
            session.IsPaused ? "Session paused" :
            session.IsTransitioning ? "Transition in progress" :
            session.IsSettingsOpen ? "Settings open" :
            session.IsDeveloperMenuOpen ? "Developer menu open" : "Available";
        public Vector3 Tip => pencil.TransformPoint(new Vector3(0, 0, .114f));
        public Vector3 PaperCenter => paper.position + paper.up * (paper.lossyScale.y * .5f + .001f);

        private void Awake()
        {
            body = pencil.GetComponent<Rigidbody>();
            restPosition = pencil.position; restRotation = pencil.rotation;
            body.isKinematic = true;
            ink = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, false);
            ink.name = "Session paper ink"; ink.wrapMode = TextureWrapMode.Clamp;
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
        }

        private void OnEnable()
        {
            session.SessionStarted += RestartActivity;
            session.SessionEnded += EndActivity;
            session.ClassroomExited += EndActivity;
            session.SessionPaused += PutBack;
        }
        private void OnDisable()
        {
            session.SessionStarted -= RestartActivity;
            session.SessionEnded -= EndActivity;
            session.ClassroomExited -= EndActivity;
            session.SessionPaused -= PutBack;
            PutBack();
        }
        private void OnDestroy()
        {
            if (surface != null) Destroy(surface);
            if (ink != null) Destroy(ink);
            if (inkMaterial != null) Destroy(inkMaterial);
        }
        private void RestartActivity() { PutBack(); ClearPaper(); }
        private void EndActivity() { PutBack(); if (surface != null) surface.SetActive(false); }

        public void PutBack()
        {
            if (body == null) return;
            foreach (var hand in hands) if (hand != null) hand.SetAvailable(false);
            grab.enabled = false;
            desktopHeld = false;
            body.isKinematic = true;
            pencil.SetPositionAndRotation(restPosition, restRotation);
            previousPoint = null;
        }

        private void Update()
        {
            bool available = Available;
            if (!available && wasAvailable) PutBack();
            wasAvailable = available;
            surface.SetActive(available || session.IsRunning || session.IsPaused && !session.IsFlowStep);
            bool vr = available && view.ActiveMode == ExperienceModeController.ExperienceMode.VR;
            grab.enabled = vr;
            foreach (var hand in hands) hand.SetAvailable(vr);
            if (!available) { previousPoint = null; return; }
            if (!IsHeld) body.isKinematic = false;
            if (!vr) ReadDesktop();
            if (!IsHeld && (pencil.position.y < restPosition.y - .35f || Vector3.Distance(pencil.position, restPosition) > 1.2f))
                PutBack();
            if (IsHeld) DrawAtTip(); else previousPoint = null;
            if (dirty) { ink.SetPixels32(pixels); ink.Apply(false); dirty = false; }
        }

        private void ReadDesktop()
        {
            var mouse = Mouse.current;
            if (mouse == null || view.ViewCamera == null) return;
            Ray ray = view.ViewCamera.ScreenPointToRay(mouse.position.ReadValue());
            if (!desktopHeld && mouse.rightButton.wasPressedThisFrame &&
                pencil.GetComponent<Collider>().Raycast(ray, out _, 3))
            { desktopHeld = true; body.isKinematic = true; }
            if (!desktopHeld) return;
            if (!mouse.rightButton.isPressed)
            { desktopHeld = false; body.isKinematic = false; previousPoint = null; return; }
            var plane = new Plane(paper.up, PaperCenter);
            if (!plane.Raycast(ray, out float distance) || distance > 3) { previousPoint = null; return; }
            Vector3 point = ray.GetPoint(distance);
            bool onPaper = TryPaperPoint(point, out _);
            pencil.rotation = Quaternion.LookRotation(-paper.up, paper.forward);
            pencil.position = point + paper.up * (.114f + (onPaper ? .001f : .025f));
        }

        private bool TryPaperPoint(Vector3 world, out Vector2 point)
        {
            Vector3 offset = Quaternion.Inverse(paper.rotation) * (world - PaperCenter);
            point = new Vector2(offset.x / paperSize.x + .5f, offset.z / paperSize.y + .5f);
            return Mathf.Abs(offset.y) <= contactTolerance && point.x >= 0 && point.x <= 1 && point.y >= 0 && point.y <= 1;
        }

        private void DrawAtTip()
        {
            if (!TryPaperPoint(Tip, out var point)) { previousPoint = null; return; }
            Vector2 end = point * (Resolution - 1);
            Vector2 start = previousPoint.HasValue ? previousPoint.Value * (Resolution - 1) : end;
            // A tracking jump must not draw a line across the entire page.
            if (Vector2.Distance(start, end) > Resolution * .3f) start = end;
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(start, end)));
            for (int i = 0; i <= steps; i++)
            {
                Vector2 p = Vector2.Lerp(start, end, i / (float)steps);
                int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.y);
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                {
                    int px = x + dx, py = y + dy;
                    if (px >= 0 && px < Resolution && py >= 0 && py < Resolution)
                        pixels[py * Resolution + px] = new Color32(43, 48, 55, 255);
                }
            }
            previousPoint = point; dirty = true; InkSegments++;
        }

        public void ClearPaper()
        {
            if (pixels == null) return;
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(240, 232, 207, 255);
            ink.SetPixels32(pixels); ink.Apply(false);
            previousPoint = null; dirty = false; InkSegments = 0;
        }
    }
}
