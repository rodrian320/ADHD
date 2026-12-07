using System;
using UnityEngine;

namespace ClassroomPrototype
{
    [DefaultExecutionOrder(160), DisallowMultipleComponent]
    public sealed class ClassroomMemoryTransition : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;
        [SerializeField] private ExperienceModeController view;
        [SerializeField] private ClassroomPerspectiveController perspective;
        [SerializeField] private ExperienceComfortController comfort;
        [SerializeField] private MemoryTransitionProfile profile;
        [SerializeField] private Transform focusTarget;
        [SerializeField] private Material overlayMaterial;
        [SerializeField] private Canvas interfaceCanvas;
        private Canvas canvas;
        private CanvasGroup group;
        private UnityEngine.UI.Image cover;
        private MemoryVignetteGraphic edge;
        private bool handingOff, revealing, perspectiveReady;
        private float elapsed, revealElapsed;
        private Vector3 startPosition;
        private Quaternion startRotation;
        private Action completed;
        public bool IsActive
        {
            get; private set;
        }
        public bool IsLeadIn => IsActive && !revealing;
        public float CoverOpacity => cover != null ? cover.color.a : 0;
        public float LectureGain => !IsActive ? 1 : revealing ? Mathf.Lerp(profile.previewLectureGain, 1, Mathf.Clamp01(revealElapsed / profile.revealSeconds)) :
            profile.previewLectureGain * Mathf.Clamp01((elapsed - profile.soundLeadDelay) / Mathf.Max(.01f, profile.soundFadeSeconds));

        private void OnEnable()
        {
            session.FlowStepExited += OnFlowExited;
            session.SessionEnded += Cancel;
        }
        private void OnDisable()
        {
            if (session != null)
            {
                session.FlowStepExited -= OnFlowExited;
                session.SessionEnded -= Cancel;
            }
            Cancel();
            if (canvas != null)
                Destroy(canvas.gameObject);
        }
        public void BeginLeadIn()
        {
            if (!Application.isPlaying || IsActive || !session.CanInteractWithFlow || !perspective.IsTeacherView)
                return;
            CreateOverlay();
            IsActive = true;
            revealing = false;
            elapsed = revealElapsed = 0;
            startPosition = view.ViewCamera.transform.position;
            startRotation = view.ViewCamera.transform.rotation;
            view.SetSessionInputEnabled(false);
        }
        public void PrepareHandoff() => handingOff = true;
        private void OnFlowExited()
        {
            if (!handingOff)
                Cancel();
            handingOff = false;
        }
        public void EnterStudent(Action onComplete)
        {
            if (!IsActive)
            {
                CreateOverlay();
                IsActive = true;
                elapsed = 0;
                startPosition = view.ViewCamera.transform.position;
                startRotation = view.ViewCamera.transform.rotation;
            }
            completed = onComplete;
            perspectiveReady = false;
            perspective.EnterStudentView(() => { perspectiveReady = true; session.SetViewTransition(true); }, () =>
            {
                session.BeginClassroomPreview();
                revealing = true;
                revealElapsed = 0;
                SetCover(1);
            }, false, CoverOpacity >= .98f);
        }
        private void Update()
        {
            if (!IsActive)
                return;
            bool paused = session.IsPaused || session.IsDeveloperMenuOpen || session.IsSettingsOpen;
            canvas.sortingOrder = paused && interfaceCanvas != null ? interfaceCanvas.sortingOrder - 1 : profile.coverSortingOrder;
            group.alpha = 1;
            if (paused)
                return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            if (!revealing)
            {
                if (view.SessionInputEnabled)
                    view.SetSessionInputEnabled(false);
                elapsed += dt;
                if (elapsed >= profile.soundLeadDelay)
                    session.BeginClassroomPreview();
                float progress = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / profile.fadeOutSeconds));
                SetCover(progress * progress);
                float visual = comfort != null && comfort.ReducedVisuals ? 0 : profile.edgeStrength;
                edge.SetStrength(visual * progress);
                if (!view.IsHeadTracked && (comfort == null || !comfort.ReducedVisuals))
                {
                    Vector3 target = startPosition + startRotation * Vector3.forward * profile.desktopPushDistance;
                    Quaternion facing = focusTarget == null ? startRotation : Quaternion.LookRotation(focusTarget.position - target, Vector3.up);
                    view.SetTransitionPose(Vector3.Lerp(startPosition, target, progress), Quaternion.Slerp(startRotation, facing, profile.desktopFocusBlend * progress));
                }
            }
            else
            {
                revealElapsed += dt;
                float progress = Mathf.SmoothStep(0, 1, Mathf.Clamp01(revealElapsed / profile.revealSeconds));
                SetCover(1 - progress);
                edge.SetStrength(profile.edgeStrength * (1 - progress) * (comfort != null && comfort.ReducedVisuals ? 0 : 1));
                if (progress >= 1 && perspectiveReady)
                {
                    var callback = completed;
                    completed = null;
                    IsActive = false;
                    group.alpha = 0;
                    session.SetViewTransition(false);
                    callback?.Invoke();
                }
            }
        }
        public void Cancel()
        {
            bool restore = IsActive;
            IsActive = false;
            handingOff = revealing = false;
            completed = null;
            if (restore && session != null)
                session.CancelClassroomPreview();
            if (group != null)
                group.alpha = 0;
            if (restore && view != null && view.ViewCamera != null && !view.IsHeadTracked && perspective != null)
                view.SetSeatAnchor(perspective.IsTeacherView ? perspective.TeacherSeat : perspective.StudentSeat);
            if (restore && view != null && session != null && session.CanInteractWithFlow)
                view.SetSessionInputEnabled(true);
        }
        private void SetCover(float value)
        {
            var color = cover.color;
            color.a = value;
            cover.color = color;
        }
        private void CreateOverlay()
        {
            if (canvas == null)
            {
                var root = new GameObject("Memory Veil", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
                root.layer = 5;
                canvas = root.GetComponent<Canvas>();
                group = root.GetComponent<CanvasGroup>();
                group.blocksRaycasts = group.interactable = false;
                cover = Layer<UnityEngine.UI.Image>("Cover");
                cover.color = Color.clear;
                edge = Layer<MemoryVignetteGraphic>("Edges");
                edge.color = profile.edgeColor;
            }
            canvas.sortingOrder = profile.coverSortingOrder;
            var rect = (RectTransform)canvas.transform;
            if (view.IsHeadTracked)
            {
                rect.SetParent(view.ViewCamera.transform, false);
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.worldCamera = view.ViewCamera;
                rect.sizeDelta = profile.vrCanvasSize;
                rect.localPosition = Vector3.forward * profile.vrCanvasDistance;
                rect.localRotation = Quaternion.identity;
                rect.localScale = Vector3.one * profile.vrCanvasScale;
                cover.material = edge.material = overlayMaterial;
            }
            else
            {
                rect.SetParent(null, false);
                rect.localScale = Vector3.one;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                cover.material = edge.material = null;
            }
            SetCover(0);
            edge.SetStrength(0);
            group.alpha = 1;
        }
        private T Layer<T>(string name) where T : UnityEngine.UI.Graphic
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.layer = 5;
            root.transform.SetParent(canvas.transform, false);
            var rect = (RectTransform)root.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var graphic = root.AddComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }
    }
}
