using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ClassroomPrototype
{
    [DisallowMultipleComponent]
    public sealed class PrototypeSession : MonoBehaviour
    {
        [SerializeField] private ClassroomViewController look;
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
        [SerializeField] private ExperienceUIContent presentation;
        [SerializeField] private string introductionTitle;
        [SerializeField, TextArea(5, 10)] private string introductionText;
        [SerializeField] private bool showSceneBehindIntroduction;
        [SerializeField, Min(.01f)] private float arrivalHintSeconds = 2.5f, arrivalHintFadeSeconds = .7f;
        [SerializeField] private Key pauseKey = Key.Escape;
        [SerializeField] private ClassroomPerspectiveController perspective;
        [SerializeField] private ExperienceMenuController menus;
        [SerializeField] private ScenarioSelectionController scenarioSelection;
        [SerializeField] private GameObject conversationPanel;
        [SerializeField] private UnityEngine.UI.Button conversationContinue;
        [SerializeField] private UnityEngine.UI.Button conversationPause;
        [SerializeField] private UnityEngine.UI.Button conversationRecenter;

        private bool paused;
        private Rect previousSafeArea;
        private Vector2Int previousScreenSize;
        private string previousHint;
        private float arrivalHintRemaining;
        private System.Action flowContinue;
        private string flowTitle, flowMessage, flowAction;
        private bool flowUsesConversation;
        private GameObject customFlowPanel;
        private GameObject completionDisplay;
        public bool IsCompletionMenuOpen
        {
            get; private set;
        }
        public bool IsScenarioSelectionOpen => scenarioSelection != null && scenarioSelection.IsOpen;
        public bool IsCustomFlowPanelOpen => customFlowPanel != null && customFlowPanel.activeInHierarchy;
        public bool CustomFlowWantsPointer => IsCustomFlowPanelOpen && customFlowPanel.GetComponentInChildren<UnityEngine.UI.Selectable>() != null;
        public string IntroductionTitle => introductionTitle;
        public string IntroductionText => introductionText;
        public void ConfigureIntroduction(string heading, string body)
        {
            introductionTitle = heading;
            introductionText = body;
        }
        public void ReturnToScenarioSelection() => scenarioSelection?.ReturnToSelection();

        public bool IsRunning
        {
            get; private set;
        }
        public bool IsOpening
        {
            get; private set;
        }
        public bool IsClassroomPreview
        {
            get; private set;
        }
        public bool IsPaused => paused;
        public bool IsFlowStep => flowContinue != null;
        public bool IsSettingsOpen => menus != null && menus.IsOpen;
        public bool CanInteractWithFlow => IsFlowStep && !paused && !IsDeveloperMenuOpen && !IsTransitioning && !IsSettingsOpen;
        public bool IsClassroomActive => !IsFlowStep && (IsRunning || IsOpening || paused || IsTransitioning);
        public bool CanPause => IsRunning || IsOpening || IsFlowStep || IsTransitioning;
        public bool IsTransitioning
        {
            get; private set;
        }
        public bool IsViewReady => !(look is ExperienceModeController mode) || mode.IsReady;
        public bool IsDeveloperMenuOpen
        {
            get; internal set;
        }
        public event System.Action SessionStarted;
        public event System.Action SessionPaused;
        public event System.Action SessionResumed;
        public event System.Action SessionEnded;
        public event System.Action ClassroomExited;
        public event System.Action ClassroomCompleted;
        public event System.Action FlowStepExited;
        public event System.Action ExperienceStartRequested;
        public event System.Action ClassroomPreviewStarted;

        private void OnEnable()
        {
            if (look is ExperienceModeController mode)
                mode.Ready += OnViewReady;
            // Runtime button listeners must be restored after an Editor script reload.
            primaryButton.onClick.AddListener(BeginOrResume);
            endButton.onClick.AddListener(EndSession);
            recenterButton.onClick.AddListener(look.Recenter);
            pauseButton.onClick.AddListener(PauseSession);
            if (conversationContinue != null)
                conversationContinue.onClick.AddListener(BeginOrResume);
            if (conversationPause != null)
                conversationPause.onClick.AddListener(PauseSession);
            if (conversationRecenter != null)
                conversationRecenter.onClick.AddListener(look.Recenter);
            ShowIntroduction();
        }

        private void OnDisable()
        {
            HideCompletionPanel();
            if (look is ExperienceModeController mode)
                mode.Ready -= OnViewReady;
            primaryButton.onClick.RemoveListener(BeginOrResume);
            endButton.onClick.RemoveListener(EndSession);
            recenterButton.onClick.RemoveListener(look.Recenter);
            pauseButton.onClick.RemoveListener(PauseSession);
            if (conversationContinue != null)
                conversationContinue.onClick.RemoveListener(BeginOrResume);
            if (conversationPause != null)
                conversationPause.onClick.RemoveListener(PauseSession);
            if (conversationRecenter != null)
                conversationRecenter.onClick.RemoveListener(look.Recenter);
            // Opening callbacks cannot survive a script reload. Restart from Begin
            // instead of leaving the panel waiting for a callback that was discarded.
            IsRunning = IsOpening = paused = false;
            flowContinue = null;
            if (perspective != null)
                perspective.CancelTransition();
            if (opening != null)
                opening.Cancel();
            look.SetSessionInputEnabled(false);
            SessionEnded?.Invoke();
        }

        private void Update()
        {
            ApplySafeArea();
            string hint = IsOpening ? presentation.openingHint : look.InputHint;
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
                arrivalHint.alpha = Mathf.Clamp01(arrivalHintRemaining / arrivalHintFadeSeconds);
            }
            if (Keyboard.current != null && Keyboard.current[pauseKey].wasPressedThisFrame && CanPause)
                PauseSession();
        }

        public void BeginOrResume()
        {
            if (scenarioSelection != null && !scenarioSelection.HasSelection)
                return;
            if (IsDeveloperMenuOpen || IsCompletionMenuOpen || IsSettingsOpen)
                return;
            if (look is ExperienceModeController mode && !mode.IsReady)
                return;
            if (IsTransitioning)
            {
                if (paused)
                {
                    paused = false;
                    HidePresentation();
                    SessionResumed?.Invoke();
                }
                return;
            }
            if (IsFlowStep)
            {
                if (paused)
                {
                    paused = false;
                    ShowCurrentFlowStep();
                    SessionResumed?.Invoke();
                }
                else
                    flowContinue.Invoke();
                return;
            }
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
            if (!paused && ExperienceStartRequested != null)
            {
                if (menus != null && menus.TryOpenSetup())
                    return;
                ExperienceStartRequested.Invoke();
                return;
            }
            if (!paused && opening != null)
            {
                IsOpening = true;
                look.SetSessionInputEnabled(false);
                ShowOpeningCard();
                opening.Play(() => RevealStudentView(false), () => BeginLesson(false, false));
                return;
            }
            BeginLesson(paused, !paused);
        }

        private void BeginLesson(bool resuming, bool resetView)
        {
            if (!resuming && perspective != null && perspective.IsTeacherView)
            {
                IsOpening = false;
                perspective.EnterStudentView(() => BeginLessonCore(false, resetView));
                return;
            }
            BeginLessonCore(resuming, resetView);
        }

        private void BeginLessonCore(bool resuming, bool resetView)
        {
            IsClassroomPreview = false;
            IsOpening = false;
            look.SetSessionInputEnabled(true);
            if (resetView)
                look.ResetForSession();
            paused = false;
            IsRunning = true;
            sessionPanel.SetActive(false);
            hud.SetActive(true);
            if (conversationPanel != null)
                conversationPanel.SetActive(false);
            primaryButton.interactable = true;
            recenterButton.interactable = true;
            if (!resuming && arrivalHint != null)
            {
                arrivalHintRemaining = arrivalHintSeconds;
                arrivalHint.alpha = 1;
            }
            if (resuming)
                SessionResumed?.Invoke();
            else
                SessionStarted?.Invoke();
        }

        public void PauseSession()
        {
            if (paused || !CanPause)
                return;
            IsRunning = false;
            paused = true;
            look.SetSessionInputEnabled(false);
            if (IsOpening)
                opening.Pause();
            ShowPanel(presentation.pausedTitle, presentation.pausedMessage, presentation.continueAction, true);
            if (!IsOpening)
                SessionPaused?.Invoke();
        }

        public void EndSession()
        {
            IsClassroomPreview = false;
            if (menus != null)
                menus.Close(false);
            HideCompletionPanel();
            if (perspective != null)
                perspective.CancelTransition();
            HideArrivalHint();
            IsRunning = false;
            paused = false;
            IsOpening = false;
            flowContinue = null;
            if (opening != null)
                opening.Cancel();
            look.SetSessionInputEnabled(false);
            ShowPanel(presentation.endedTitle, look.EndInstructions, presentation.restart, false);
            SessionEnded?.Invoke();
        }

        // Classroom completion is a hand-off, not the end of the whole experience.
        public void CompleteClassroom()
        {
            if (!IsClassroomActive)
                return;
            StopClassroom();
            if (ClassroomCompleted != null)
                ClassroomCompleted.Invoke();
            else
                EndSession(); // Preserve older scenes without a flow controller.
        }

        public void ShowFlowStep(string heading, string body, string action, System.Action onContinue, bool useConversation = false, GameObject customPanel = null, bool preservePreview = false)
        {
            if (onContinue == null)
                throw new System.ArgumentNullException(nameof(onContinue));
            StopClassroom(preservePreview);
            flowTitle = heading;
            flowMessage = body;
            flowAction = action;
            flowContinue = onContinue;
            flowUsesConversation = useConversation;
            customFlowPanel = customPanel;
            ShowCurrentFlowStep();
        }

        private void ShowCurrentFlowStep()
        {
            if (customFlowPanel != null)
            {
                sessionPanel.SetActive(false);
                hud.SetActive(false);
                if (conversationPanel != null)
                    conversationPanel.SetActive(false);
                customFlowPanel.SetActive(!IsTransitioning);
                look.SetSessionInputEnabled(!IsTransitioning && !paused);
                return;
            }
            if (flowUsesConversation && conversationPanel != null)
            {
                sessionPanel.SetActive(false);
                hud.SetActive(false);
                conversationPanel.SetActive(!IsTransitioning);
                look.SetSessionInputEnabled(!IsTransitioning && !paused);
            }
            else
                ShowPanel(flowTitle, flowMessage, flowAction, true);
        }

        private void HidePresentation()
        {
            if (scenarioSelection != null)
                scenarioSelection.Hide();
            if (customFlowPanel != null)
                customFlowPanel.SetActive(false);
            sessionPanel.SetActive(false);
            hud.SetActive(false);
            if (conversationPanel != null)
                conversationPanel.SetActive(false);
            look.SetSessionInputEnabled(false);
        }

        public void SetViewTransition(bool active)
        {
            IsTransitioning = active;
            primaryButton.interactable = !active && IsViewReady;
            if (active)
                HidePresentation();
            else if (!paused)
            {
                if (IsFlowStep)
                    ShowCurrentFlowStep();
                else if (!IsRunning && !IsOpening)
                {
                    if (scenarioSelection != null && !scenarioSelection.HasSelection)
                    {
                        HidePresentation();
                        scenarioSelection.Show();
                    }
                    else
                        sessionPanel.SetActive(true);
                }
            }
        }

        private void StopClassroom(bool preservePreview = false)
        {
            if (menus != null)
                menus.Close(false);
            HideCompletionPanel();
            bool wasActive = IsClassroomActive || (IsClassroomPreview && !preservePreview);
            if (!preservePreview)
                IsClassroomPreview = false;
            if (IsFlowStep)
                FlowStepExited?.Invoke();
            if (customFlowPanel != null)
                customFlowPanel.SetActive(false);
            customFlowPanel = null;
            if (perspective != null)
                perspective.CancelTransition();
            IsRunning = IsOpening = paused = false;
            if (opening != null)
                opening.Cancel();
            HideArrivalHint();
            look.SetSessionInputEnabled(false);
            if (wasActive)
                ClassroomExited?.Invoke();
        }
        public void ShowCompletionPanel(GameObject panel)
        {
            HidePresentation();
            completionDisplay = panel;
            IsCompletionMenuOpen = true;
            panel.SetActive(true);
        }
        private void HideCompletionPanel()
        {
            if (completionDisplay != null)
                completionDisplay.SetActive(false);
            completionDisplay = null;
            IsCompletionMenuOpen = false;
        }

        public void StartClassroomImmediately(System.Action afterStarted = null)
        {
            if (!IsViewReady)
                return;
            StopClassroom(true);
            flowContinue = null;
            if (perspective != null)
                perspective.EnterStudentView(() => { BeginLessonCore(false, true); afterStarted?.Invoke(); });
            else
            {
                BeginLessonCore(false, true);
                afterStarted?.Invoke();
            }
        }

        public void BeginClassroomPreview()
        {
            if (IsClassroomPreview || !IsFlowStep)
                return;
            IsClassroomPreview = true;
            ClassroomPreviewStarted?.Invoke();
        }
        public void CancelClassroomPreview()
        {
            if (!IsClassroomPreview)
                return;
            IsClassroomPreview = false;
            ClassroomExited?.Invoke();
        }

        public void ReturnToIntroduction()
        {
            EndSession();
            if (menus != null)
                menus.ResetSetup();
            ShowIntroduction();
            if (perspective != null)
                perspective.EnterInitialView();
        }

        private void ShowIntroduction()
        {
            flowContinue = null;
            IsRunning = false;
            IsOpening = false;
            paused = false;
            if (opening != null)
            {
                if (showSceneBehindIntroduction)
                    opening.Cancel();
                else
                    opening.PrepareIntroduction();
            }
            look.SetSessionInputEnabled(false);
            ShowPanel(introductionTitle, IntroductionWithControls, presentation.begin, false);
            HideArrivalHint();
            if (scenarioSelection != null && !scenarioSelection.HasSelection)
            {
                HidePresentation();
                scenarioSelection.Show();
            }
        }

        private string IntroductionWithControls => introductionText.TrimEnd() + "\n\n" +
            "<size=75%><b><color=#426773>" + (look.IsHeadTracked ? "VR controls" : "Desktop controls") +
            "</color></b></size>\n\n" + look.IntroductionInstructions;

        private void OnViewReady()
        {
            if (!IsRunning && !IsOpening && !paused && !IsFlowStep && !IsTransitioning)
                ShowIntroduction();
        }

        private void ShowOpeningCard()
        {
            ShowPanel(introductionTitle, IntroductionWithControls, presentation.pauseAction, true);
        }

        private void RevealStudentView(bool resetView)
        {
            // Menu/story interaction is gated; headset tracking remains independent.
            look.SetSessionInputEnabled(false);
            recenterButton.interactable = false;
            if (resetView)
                look.ResetForSession();
            sessionPanel.SetActive(false);
            hud.SetActive(true);
        }

        private void ShowPanel(string heading, string body, string action, bool canEnd)
        {
            if (customFlowPanel != null)
                customFlowPanel.SetActive(false);
            if (conversationPanel != null)
                conversationPanel.SetActive(false);
            if (sessionPanelGroup != null)
                sessionPanelGroup.alpha = 1;
            title.text = heading;
            message.text = body;
            var readingCard = sessionPanel.GetComponentInChildren<ReadingCardLayout>(true);
            if (readingCard != null)
                readingCard.SetHeader(paused ? "PAUSED" : heading == introductionTitle ? "01  /  WELCOME" : "OPEN TABS", !paused && heading == introductionTitle);
            primaryLabel.text = action;
            primaryButton.interactable = !(look is ExperienceModeController mode) || mode.IsReady;
            endButton.gameObject.SetActive(canEnd && menus == null);
            if (menus != null)
                menus.SetContext(!CanPause && !IsCompletionMenuOpen, paused);
            if (scenarioSelection != null)
                scenarioSelection.SetIntroductionActionsVisible(heading == introductionTitle && !CanPause && !IsCompletionMenuOpen);
            hud.SetActive(false);
            sessionPanel.SetActive(true);
        }

        public void HideForOverlay() => HidePresentation();
        public bool BackFromScenarioPreview() => scenarioSelection != null && scenarioSelection.Back();
        public void CloseSettings()
        {
            if (menus != null && menus.IsOpen)
                menus.Close();
        }
        public void RestorePresentation()
        {
            if (paused)
                ShowPanel(presentation.pausedTitle, presentation.pausedMessage, presentation.continueAction, true);
            else if (IsFlowStep)
                ShowCurrentFlowStep();
            else if (!IsRunning && !IsOpening)
                ShowIntroduction();
        }

        private void HideArrivalHint()
        {
            arrivalHintRemaining = 0;
            if (arrivalHint != null)
                arrivalHint.alpha = 0;
        }

        private void ApplySafeArea()
        {
            if (look.IsHeadTracked)
                return;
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
        }
    }
}
