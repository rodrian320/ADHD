using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ClassroomPrototype
{
    [DisallowMultipleComponent]
    public sealed class PrototypeSession : MonoBehaviour
    {
        [SerializeField] private PhoneLookController look;
        [SerializeField] private RectTransform safeArea;
        [SerializeField] private GameObject sessionPanel;
        [SerializeField] private GameObject hud;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text message;
        [SerializeField] private TMP_Text primaryLabel;
        [SerializeField] private TMP_Text inputHint;
        [SerializeField] private UnityEngine.UI.Button primaryButton;
        [SerializeField] private UnityEngine.UI.Button endButton;
        [SerializeField] private UnityEngine.UI.Button recenterButton;
        [SerializeField] private UnityEngine.UI.Button pauseButton;
        [SerializeField] private ClassroomOpeningSequence opening;
        [SerializeField] private CanvasGroup sessionPanelGroup;
        [SerializeField] private CanvasGroup arrivalHint;
        [SerializeField] private string introductionTitle = "Classroom Experience - Context";
        [SerializeField, TextArea(5, 10)] private string introductionText = IntroductionText;

        private bool paused;
        private int previousSleepTimeout;
        private Rect previousSafeArea;
        private Vector2Int previousScreenSize;
        private string previousHint;
        private float arrivalHintRemaining;

        public bool IsRunning { get; private set; }
        public bool IsOpening { get; private set; }
        public event System.Action SessionStarted;
        public event System.Action SessionPaused;
        public event System.Action SessionResumed;
        public event System.Action SessionEnded;

        private void Awake()
        {
            previousSleepTimeout = Screen.sleepTimeout;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Application.targetFrameRate = 60;
        }

        private void OnEnable()
        {
            // Runtime button listeners must be restored after an Editor script reload.
            primaryButton.onClick.AddListener(BeginOrResume);
            endButton.onClick.AddListener(EndSession);
            recenterButton.onClick.AddListener(look.Recenter);
            pauseButton.onClick.AddListener(PauseSession);
            ShowIntroduction();
        }

        private void OnDisable()
        {
            primaryButton.onClick.RemoveListener(BeginOrResume);
            endButton.onClick.RemoveListener(EndSession);
            recenterButton.onClick.RemoveListener(look.Recenter);
            pauseButton.onClick.RemoveListener(PauseSession);
            // Opening callbacks cannot survive a script reload. Restart from Begin
            // instead of leaving the panel waiting for a callback that was discarded.
            IsRunning = IsOpening = paused = false;
            if (opening != null)
                opening.Cancel();
            look.SetLookingEnabled(false);
            SessionEnded?.Invoke();
        }

        private void Update()
        {
            ApplySafeArea();
            string hint = IsOpening ? "Settling into your seat..." : look.InputHint;
            if (previousHint != hint)
            {
                previousHint = hint;
                inputHint.text = previousHint;
            }
            if (sessionPanelGroup != null && IsOpening && !paused)
                sessionPanelGroup.alpha = opening.CardOpacity;
            if (arrivalHint != null && IsRunning && arrivalHintRemaining > 0)
            {
                arrivalHintRemaining = Mathf.Max(0, arrivalHintRemaining - Time.unscaledDeltaTime);
                arrivalHint.alpha = Mathf.Clamp01(arrivalHintRemaining / 0.7f);
            }
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && (IsRunning || IsOpening))
                PauseSession();
        }

        public void BeginOrResume()
        {
            if (paused && IsOpening)
            {
                paused = false;
                opening.Resume();
                if (opening.ViewRevealed)
                    RevealStudentView(false);
                else
                    ShowOpeningCard();
                return;
            }
            if (IsOpening)
            {
                PauseSession();
                return;
            }
            if (IsRunning)
                return;
            if (!paused && opening != null)
            {
                IsOpening = true;
                look.SetLookingEnabled(false);
                ShowOpeningCard();
                opening.Play(() => RevealStudentView(false), () => BeginLesson(false, false));
                return;
            }
            BeginLesson(paused, !paused);
        }

        private void BeginLesson(bool resuming, bool resetView)
        {
            IsOpening = false;
            look.SetLookingEnabled(true);
            if (resetView)
                look.Recenter();
            paused = false;
            IsRunning = true;
            sessionPanel.SetActive(false);
            hud.SetActive(true);
            primaryButton.interactable = true;
            recenterButton.interactable = true;
            if (!resuming && arrivalHint != null)
            {
                arrivalHintRemaining = 2.5f;
                arrivalHint.alpha = 1;
            }
            if (resuming)
                SessionResumed?.Invoke();
            else
                SessionStarted?.Invoke();
        }

        public void PauseSession()
        {
            if (paused || (!IsRunning && !IsOpening))
                return;
            IsRunning = false;
            paused = true;
            look.SetLookingEnabled(false);
            if (IsOpening)
                opening.Pause();
            ShowPanel("Paused", "Take a break whenever you need.\nYou can continue or end the session here.", "Continue", true);
            if (!IsOpening)
                SessionPaused?.Invoke();
        }

        public void EndSession()
        {
            HideArrivalHint();
            IsRunning = false;
            paused = false;
            IsOpening = false;
            if (opening != null)
                opening.Cancel();
            look.SetLookingEnabled(false);
            ShowPanel("Session ended", "Thank you.\nYou can put the phone down now.", "Start again", false);
            SessionEnded?.Invoke();
        }

        private void ShowIntroduction()
        {
            IsRunning = false;
            IsOpening = false;
            paused = false;
            if (opening != null)
                opening.PrepareIntroduction();
            look.SetLookingEnabled(false);
            ShowPanel(introductionTitle, introductionText, "Begin", false);
            HideArrivalHint();
        }

        private const string IntroductionText = "You're a student in a classroom setting, and your teacher says \"get ready to listen carefully.\" Your goal is to pay attention to the teacher.\n\nHold the phone sideways and rotate physically to look around.\nYou can pause or stop at any time.";

        private void ShowOpeningCard()
        {
            ShowPanel(introductionTitle, introductionText, "Pause", true);
        }

        private void RevealStudentView(bool resetView)
        {
            // Input is released only after the reveal and gentle look-up finish.
            look.SetLookingEnabled(false);
            recenterButton.interactable = false;
            if (resetView)
                look.Recenter();
            sessionPanel.SetActive(false);
            hud.SetActive(true);
        }

        private void ShowPanel(string heading, string body, string action, bool canEnd)
        {
            if (sessionPanelGroup != null)
                sessionPanelGroup.alpha = 1;
            title.text = heading;
            message.text = body;
            primaryLabel.text = action;
            primaryButton.interactable = true;
            endButton.gameObject.SetActive(canEnd);
            hud.SetActive(false);
            sessionPanel.SetActive(true);
        }

        private void HideArrivalHint()
        {
            arrivalHintRemaining = 0;
            if (arrivalHint != null)
                arrivalHint.alpha = 0;
        }

        private void ApplySafeArea()
        {
            Rect area = Screen.safeArea;
            var size = new Vector2Int(Screen.width, Screen.height);
            if (size.x <= 0 || size.y <= 0 || (area == previousSafeArea && size == previousScreenSize))
                return;
            previousSafeArea = area;
            previousScreenSize = size;
            safeArea.anchorMin = new Vector2(area.xMin / size.x, area.yMin / size.y);
            safeArea.anchorMax = new Vector2(area.xMax / size.x, area.yMax / size.y);
            safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause)
                PauseSession();
        }

        private void OnDestroy()
        {
            if (opening != null)
                opening.Cancel();
            Screen.sleepTimeout = previousSleepTimeout;
        }
    }
}
