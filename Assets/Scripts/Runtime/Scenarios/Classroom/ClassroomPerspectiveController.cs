using System;
using UnityEngine;

namespace ClassroomPrototype
{
    [DefaultExecutionOrder(150), DisallowMultipleComponent]
    public sealed class ClassroomPerspectiveController : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;
        [SerializeField] private ExperienceModeController view;
        [SerializeField] private Transform studentSeat;
        [SerializeField] private Transform teacherSeat;
        [SerializeField] private GameObject aaron;
        [SerializeField] private GameObject teacherVisual;
        [SerializeField] private Material fadeMaterial;
        [SerializeField] private Canvas interfaceCanvas;
        [SerializeField] private int coverSortingOrder = 32760;
        [SerializeField] private GameObject[] meetingHiddenObjects = Array.Empty<GameObject>();
        [SerializeField] private TMPro.TMP_Text contextBoard;
        [SerializeField, TextArea] private string meetingBoardText;
        [SerializeField] private bool startInMeeting;
        [SerializeField] private bool animateDesktopTransitions = true;
        [SerializeField, Min(.5f)] private float desktopTravelSeconds = 2.2f;
        [SerializeField, Min(0)] private float desktopTravelHeight = .15f;
        [SerializeField] private ExperienceComfortController comfort;
        [SerializeField] private GameObject teacherContextProps;
        [SerializeField, HideInInspector] private int presentationRevision;
        private bool initialViewApplied;
        [SerializeField, Min(.2f)] private float fadeOutSeconds = .45f;
        [SerializeField, Min(0)] private float blackHoldSeconds = .12f;
        [SerializeField, Min(.2f)] private float fadeInSeconds = .6f;
        private Canvas fadeCanvas;
        private CanvasGroup fade;
        private UnityEngine.UI.Image fadeImage;
        private Action completed;
        private Action covered;
        private bool targetTeacher, targetMeeting, switched, teacherWasVisible;
        private bool[] classroomVisibility;
        private string classroomBoardText;
        private float elapsed;
        private bool desktopTransition;
        private Vector3 transitionStartPosition;
        private Quaternion transitionStartRotation;
        public bool IsTeacherView
        {
            get; private set;
        }
        public bool IsMeetingView
        {
            get; private set;
        }
        public bool IsTransitioning
        {
            get; private set;
        }
        public float FadeOpacity => fade != null ? fade.alpha : 0;
        public Transform StudentSeat => studentSeat;
        public Transform TeacherSeat => teacherSeat;
        public GameObject Aaron => aaron;
        public event Action<bool> StudentEnvironmentChanged;
        public void ConfigureStudentSeat(Transform seat) => studentSeat = seat;

        private void Awake()
        {
            teacherWasVisible = teacherVisual != null && teacherVisual.activeSelf;
            classroomVisibility = new bool[meetingHiddenObjects.Length];
            for (int i = 0; i < classroomVisibility.Length; i++)
                classroomVisibility[i] = meetingHiddenObjects[i] != null && meetingHiddenObjects[i].activeSelf;
            if (contextBoard != null)
                classroomBoardText = contextBoard.text;
        }
        private void OnEnable() => view.Ready += OnViewReady;
        private void Start()
        {
            if (view.IsReady)
                OnViewReady();
        }
        private void OnViewReady()
        {
            if (!initialViewApplied)
            {
                initialViewApplied = true;
                if (startInMeeting)
                    ApplySeat(true, true);
                else if (view.SeatAnchor == null)
                    view.SetSeatAnchor(studentSeat);
            }
            else if (view.SeatAnchor == null)
                view.SetSeatAnchor(IsTeacherView ? teacherSeat : studentSeat);
            ConfigureFade();
        }
        public void EnterInitialView(Action onComplete = null)
        {
            if (startInMeeting)
                EnterMeetingView(onComplete);
            else
                EnterStudentView(onComplete);
        }

        public void EnterTeacherView(Action onComplete = null) => BeginTransition(true, onComplete);
        public void EnterStudentView(Action onComplete = null, Action onCovered = null, bool allowDesktopTravel = true, bool alreadyCovered = false) => BeginTransition(false, onComplete, false, false, onCovered, allowDesktopTravel, alreadyCovered);
        public void EnterMeetingView(Action onComplete = null, bool replayTransition = false, bool allowDesktopTravel = true) => BeginTransition(true, onComplete, true, replayTransition, null, allowDesktopTravel);

        private void BeginTransition(bool teacher, Action onComplete, bool meeting = false, bool force = false, Action onCovered = null, bool allowDesktopTravel = true, bool alreadyCovered = false)
        {
            CancelTransition();
            if (!force && IsTeacherView == teacher && IsMeetingView == meeting)
            {
                if (view.SeatAnchor != (teacher ? teacherSeat : studentSeat))
                    ApplySeat(teacher, meeting);
                onCovered?.Invoke();
                onComplete?.Invoke();
                return;
            }
            EnsureFade();
            ConfigureFade();
            elapsed = alreadyCovered ? fadeOutSeconds : 0;
            targetTeacher = teacher;
            targetMeeting = meeting;
            switched = false;
            completed = onComplete;
            covered = onCovered;
            transitionStartPosition = view.ViewCamera.transform.position;
            transitionStartRotation = view.ViewCamera.transform.rotation;
            Transform destination = teacher ? teacherSeat : studentSeat;
            bool poseChanges = view.SeatAnchor != destination &&
                (Vector3.Distance(transitionStartPosition, destination.position) > .01f || Quaternion.Angle(transitionStartRotation, destination.rotation) > .1f);
            desktopTransition = allowDesktopTravel && animateDesktopTransitions && poseChanges && !view.IsHeadTracked && (comfort == null || !comfort.ReducedVisuals);
            IsTransitioning = true;
            session.SetViewTransition(true);
        }

        private void Update()
        {
            if (!IsTransitioning)
                return;
            bool paused = session.IsPaused || session.IsDeveloperMenuOpen || session.IsSettingsOpen;
            // Keep the scene at the paused opacity; only the menu should draw over the cover.
            fadeCanvas.sortingOrder = paused && interfaceCanvas != null ? interfaceCanvas.sortingOrder - 1 : coverSortingOrder;
            if (paused)
            {
                return;
            }
            elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
            float coveredAt = desktopTransition ? Mathf.Max(desktopTravelSeconds, fadeOutSeconds) : fadeOutSeconds;
            float fadeStartsAt = coveredAt - fadeOutSeconds;
            if (desktopTransition && !view.IsHeadTracked && !switched)
            {
                Transform destination = targetTeacher ? teacherSeat : studentSeat;
                float progress = Mathf.Clamp01(elapsed / coveredAt);
                float blend = Mathf.SmoothStep(0, 1, progress);
                Vector3 position = Vector3.Lerp(transitionStartPosition, destination.position, blend);
                position += Vector3.up * desktopTravelHeight * Mathf.Sin(progress * Mathf.PI);
                view.SetTransitionPose(position, Quaternion.Slerp(transitionStartRotation, destination.rotation, blend));
            }
            if (elapsed < coveredAt)
                fade.alpha = Mathf.SmoothStep(0, 1, Mathf.Clamp01((elapsed - fadeStartsAt) / fadeOutSeconds));
            else
            {
                fade.alpha = 1;
                if (!switched)
                {
                    ApplySeat(targetTeacher, targetMeeting);
                    switched = true;
                    var onCovered = covered;
                    covered = null;
                    onCovered?.Invoke();
                }
                float revealTime = elapsed - coveredAt - blackHoldSeconds;
                if (revealTime > 0)
                    fade.alpha = 1 - Mathf.SmoothStep(0, 1, revealTime / fadeInSeconds);
                if (revealTime >= fadeInSeconds)
                {
                    var callback = completed;
                    completed = null;
                    IsTransitioning = false;
                    session.SetViewTransition(false);
                    callback?.Invoke();
                }
            }
        }

        private void ApplySeat(bool teacher, bool meeting)
        {
            IsTeacherView = teacher;
            SetMeetingContext(teacher && meeting);
            aaron.SetActive(teacher);
            if (teacherContextProps != null)
                teacherContextProps.SetActive(teacher);
            if (teacherVisual != null)
                teacherVisual.SetActive(!teacher && teacherWasVisible);
            var destination = teacher ? teacherSeat : studentSeat;
            if (view.SeatAnchor != destination)
                view.SetSeatAnchor(destination);
            StudentEnvironmentChanged?.Invoke(!teacher);
        }

        private void SetMeetingContext(bool meeting)
        {
            IsMeetingView = meeting;
            for (int i = 0; i < meetingHiddenObjects.Length; i++)
                if (meetingHiddenObjects[i] != null)
                    meetingHiddenObjects[i].SetActive(!meeting && classroomVisibility[i]);
            if (contextBoard != null)
                contextBoard.text = meeting ? meetingBoardText : classroomBoardText;
        }

        public void CancelTransition()
        {
            if (desktopTransition && IsTransitioning && !switched && view != null && view.ViewCamera != null)
                view.SetSeatAnchor(IsTeacherView ? teacherSeat : studentSeat);
            desktopTransition = false;
            covered = null;
            completed = null;
            IsTransitioning = false;
            if (fade != null)
                fade.alpha = 0;
            if (session != null && session.IsTransitioning)
                session.SetViewTransition(false);
        }

        private void EnsureFade()
        {
            if (fadeCanvas != null)
                return;
            var root = new GameObject("Perspective Fade", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup), typeof(UnityEngine.UI.Image));
            root.layer = 5;
            fadeCanvas = root.GetComponent<Canvas>();
            fadeCanvas.sortingOrder = coverSortingOrder;
            fade = root.GetComponent<CanvasGroup>();
            fade.alpha = 0;
            fade.blocksRaycasts = fade.interactable = false;
            fadeImage = root.GetComponent<UnityEngine.UI.Image>();
            fadeImage.color = Color.black;
            fadeImage.raycastTarget = false;
        }

        private void ConfigureFade()
        {
            if (fadeCanvas == null || view.ViewCamera == null)
                return;
            var rect = (RectTransform)fadeCanvas.transform;
            if (view.IsHeadTracked)
            {
                rect.SetParent(view.ViewCamera.transform, false);
                fadeCanvas.renderMode = RenderMode.WorldSpace;
                fadeCanvas.worldCamera = view.ViewCamera;
                rect.sizeDelta = new Vector2(4096, 4096);
                rect.localPosition = Vector3.forward * .2f;
                rect.localRotation = Quaternion.identity;
                rect.localScale = Vector3.one * .001f;
                fadeImage.material = fadeMaterial;
            }
            else
            {
                rect.SetParent(null, false);
                rect.localScale = Vector3.one;
                fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                fadeImage.material = null;
            }
        }

        private void OnDisable()
        {
            view.Ready -= OnViewReady;
            CancelTransition();
            SetMeetingContext(false);
            if (aaron != null)
                aaron.SetActive(false);
            if (teacherVisual != null)
                teacherVisual.SetActive(teacherWasVisible);
            if (teacherContextProps != null)
                teacherContextProps.SetActive(false);
            if (fadeCanvas != null)
                Destroy(fadeCanvas.gameObject);
        }
    }
}
