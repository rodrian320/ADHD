using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ClassroomPrototype
{
    [DisallowMultipleComponent]
    public sealed class ClassroomConversationController : MonoBehaviour
    {
        public enum ConversationPhase
        {
            Inactive, WaitingForSeat, Introduction, Choosing, SelectedResponse, Consequence, Explanation, Completed, ReplayPrompt, Reaction
        }
        [Serializable]
        public sealed class ChoiceAttempt
        {
            public string responseId;
            public int attempt;
            public float decisionSeconds;
        }

        public sealed class ConversationResult
        {
            public string ConversationId
            {
                get; internal set;
            }
            public string FirstChoiceId
            {
                get; internal set;
            }
            public string LastChoiceId
            {
                get; internal set;
            }
            public int AttemptNumber
            {
                get; internal set;
            }
            public bool Completed
            {
                get; internal set;
            }
            public IReadOnlyList<ChoiceAttempt> Attempts
            {
                get; internal set;
            }
        }

        [SerializeField] private PrototypeSession session;
        [SerializeField] private ExperienceUIContent presentation;
        [SerializeField] private ConversationPresentationProfile panelLayout;
        [SerializeField] private AaronConversationPose aaronPose;
        [SerializeField] private ConversationSequencePlayer sequencePlayer;
        [SerializeField] private ClassroomMemoryTransition memory;
        [SerializeField] private AudioSource teacherVoice, aaronVoice;
        [SerializeField] private AudioSource thoughtVoice;
        [SerializeField] private GameObject panel, choices, dimmer;
        [SerializeField] private GameObject subtitlePanel, informationPanel;
        [SerializeField] private TMP_Text informationHeading, informationMessage;
        [SerializeField] private TMP_Text heading, message, difficulty, nextLabel;
        [SerializeField] private UnityEngine.UI.Button nextButton;
        [SerializeField] private UnityEngine.UI.Button[] responseButtons;
        [SerializeField] private SubtitleTypewriter subtitleTypewriter = new SubtitleTypewriter();
        private readonly List<ChoiceAttempt> attempts = new List<ChoiceAttempt>();
        private int[] displayOrder = Array.Empty<int>();
        public IReadOnlyList<int> DisplayOrder => Array.AsReadOnly(displayOrder);
        private readonly List<UnityEngine.Events.UnityAction> responseActions = new List<UnityEngine.Events.UnityAction>();
        private Action completed;
        private ConversationResponse selected;
        private AudioSource activeVoice;
        private int lineIndex;
        private float lineDuration;
        private ConversationLine currentLine;
        private bool lineStarted;
        private bool voicePaused;
        private ClassroomConversation activeContent;
        private bool completedThisRun;
        private readonly Dictionary<string, ConversationResult> results = new Dictionary<string, ConversationResult>();

        public ConversationPhase Phase
        {
            get; private set;
        }
        public int AttemptNumber
        {
            get; private set;
        }
        public string FirstChoiceId
        {
            get; private set;
        }
        public string LastChoiceId
        {
            get; private set;
        }
        public float PhaseElapsed
        {
            get; private set;
        }
        public IReadOnlyList<ChoiceAttempt> Attempts => attempts.AsReadOnly();
        public ClassroomConversation Content => activeContent;
        public bool IsSequencePlaying => sequencePlayer != null && sequencePlayer.IsPlaying;
        public TMP_Text SpeakerText => heading;
        public TMP_Text SubtitleText => message;
        public GameObject SubtitlePanel => subtitlePanel;
        public GameObject InformationPanel => informationPanel;
        public IReadOnlyDictionary<string, ConversationResult> Results => new System.Collections.ObjectModel.ReadOnlyDictionary<string, ConversationResult>(results);
        public bool IsActive => Phase != ConversationPhase.Inactive && Phase != ConversationPhase.Completed;
        public bool WantsPointer => Phase == ConversationPhase.Choosing || Phase == ConversationPhase.Explanation || Phase == ConversationPhase.ReplayPrompt;
        private bool CanInteract => IsActive && session.CanInteractWithFlow;
        private bool IsLine => Phase == ConversationPhase.Introduction || Phase == ConversationPhase.SelectedResponse || Phase == ConversationPhase.Consequence;

        private void OnEnable()
        {
            session.SessionPaused += Pause;
            session.SessionResumed += Resume;
            session.SessionEnded += Stop;
            session.FlowStepExited += Stop;
            for (int i = 0; i < responseButtons.Length; i++)
            {
                int index = i;
                UnityEngine.Events.UnityAction action = () => ChooseDisplayed(index);
                responseActions.Add(action);
                responseButtons[i].onClick.AddListener(action);
            }
        }
        private void OnDisable()
        {
            if (session != null)
            {
                session.SessionPaused -= Pause;
                session.SessionResumed -= Resume;
                session.SessionEnded -= Stop;
                session.FlowStepExited -= Stop;
            }
            for (int i = 0; i < responseActions.Count; i++)
                if (responseButtons[i] != null)
                    responseButtons[i].onClick.RemoveListener(responseActions[i]);
            responseActions.Clear();
            Stop();
        }

        public bool Prepare(ClassroomConversation configuration, Action onComplete)
        {
            Stop();
            if (configuration == null || !configuration.Validate(out _) || onComplete == null ||
                (configuration.mode == ConversationMode.Choice && responseButtons.Length < configuration.responses.Length))
            {
                Debug.LogError("Conversation content is missing or invalid.", this);
                return false;
            }
            activeContent = configuration;
            completedThisRun = false;
            displayOrder = Array.Empty<int>();
            if (configuration.introductionSequence != null && sequencePlayer == null)
            {
                Debug.LogError("The conversation sequence player is not connected.", this);
                return false;
            }
            attempts.Clear();
            FirstChoiceId = LastChoiceId = null;
            AttemptNumber = 1;
            completed = onComplete;
            Enter(ConversationPhase.WaitingForSeat);
            SaveResult();
            return true;
        }
        public void StartConversation()
        {
            if (Phase != ConversationPhase.WaitingForSeat || !session.IsFlowStep)
                return;
            StartIntroduction();
        }
        private void StartIntroduction()
        {
            if (sequencePlayer != null)
                sequencePlayer.Stop();
            if (memory != null)
                memory.Cancel();
            StopVoice();
            selected = null;
            lineIndex = 0;
            aaronPose.ResetPose();
            Enter(ConversationPhase.Introduction);
            if (Content.introductionSequence != null)
            {
                Render();
                sequencePlayer.Play(Content.introductionSequence, Complete);
            }
            else
                PlayLine(Content.introduction[0]);
        }
        private void Update()
        {
            if (!CanInteract || Phase == ConversationPhase.WaitingForSeat)
                return;
            if (IsSequencePlaying)
                return;
            PhaseElapsed += Time.unscaledDeltaTime;
            if (IsLine)
            {
                if (!lineStarted && PhaseElapsed >= currentLine.pauseBeforeSeconds)
                    StartLineVoice();
                if (lineStarted)
                    subtitleTypewriter.Apply(message, PhaseElapsed - currentLine.pauseBeforeSeconds,
                    lineDuration - currentLine.pauseBeforeSeconds);
                nextButton.interactable = activeVoice == null || !activeVoice.isPlaying;
                if (PhaseElapsed >= lineDuration)
                    AdvanceLine();
            }
            else if (Phase == ConversationPhase.Reaction && PhaseElapsed >= selected.reactionSeconds)
                ShowExplanation();
        }
        private void LateUpdate() => UpdateSurfaces();
        private void UpdateSurfaces()
        {
            if (subtitlePanel == null || informationPanel == null)
                return;
            bool visible = IsActive && panel.activeInHierarchy && !session.IsPaused && !session.IsSettingsOpen &&
                !session.IsDeveloperMenuOpen && !session.IsTransitioning;
            subtitlePanel.SetActive(visible && IsLine && !string.IsNullOrWhiteSpace(message.text));
            informationPanel.SetActive(visible && WantsPointer);
        }
        public void Advance()
        {
            if (!CanInteract)
                return;
            if (IsSequencePlaying)
                return; // Authored sequences advance automatically; GM can seek by line.
            if (IsLine)
            {
                if (lineStarted && PhaseElapsed >= Content.minimumAdvanceSeconds && (activeVoice == null || !activeVoice.isPlaying))
                    AdvanceLine();
            }
            else if (Phase == ConversationPhase.Explanation)
            {
                if (!selected.allowsProgress)
                {
                    Enter(ConversationPhase.ReplayPrompt);
                    Render();
                }
                else
                    Complete();
            }
            else if (Phase == ConversationPhase.ReplayPrompt)
                Replay();
        }
        public void Choose(int index)
        {
            if (!CanInteract || Phase != ConversationPhase.Choosing || index < 0 || index >= Content.responses.Length)
                return;
            selected = Content.responses[index];
            LastChoiceId = selected.id;
            if (FirstChoiceId == null)
                FirstChoiceId = selected.id;
            attempts.Add(new ChoiceAttempt { responseId = selected.id, attempt = AttemptNumber, decisionSeconds = PhaseElapsed });
            SaveResult();
            Enter(ConversationPhase.SelectedResponse);
            PlayLine(new ConversationLine
            {
                speaker = presentation.teacherName,
                role = ConversationSpeaker.Teacher,
                text = selected.text,
                voice = selected.teacherVoice,
                pose = ConversationPose.Hesitant
            });
            UIInteraction.ClearSelection();
        }
        public void ChooseDisplayed(int slot)
        {
            if (slot >= 0 && slot < displayOrder.Length)
                Choose(displayOrder[slot]);
        }
        private void ArrangeResponses()
        {
            var previous = displayOrder;
            displayOrder = new int[Content.responses.Length];
            for (int i = 0; i < displayOrder.Length; i++)
                displayOrder[i] = i;
            if (!Content.randomizeResponses)
                return;
            for (int i = displayOrder.Length - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (displayOrder[i], displayOrder[j]) = (displayOrder[j], displayOrder[i]);
            }
            bool same = previous.Length == displayOrder.Length;
            for (int i = 0; same && i < displayOrder.Length; i++)
                same &= previous[i] == displayOrder[i];
            if (same && displayOrder.Length > 1)
                (displayOrder[0], displayOrder[1]) = (displayOrder[1], displayOrder[0]);
        }
        private void AdvanceLine()
        {
            StopVoice();
            if (Phase == ConversationPhase.Introduction)
            {
                lineIndex++;
                if (lineIndex < Content.introduction.Length)
                    PlayLine(Content.introduction[lineIndex]);
                else if (Content.mode == ConversationMode.Linear)
                    Complete();
                else
                {
                    Enter(ConversationPhase.Choosing);
                    aaronPose.SetPose(ConversationPose.Hesitant);
                    Render();
                }
            }
            else if (Phase == ConversationPhase.SelectedResponse)
            {
                lineIndex = 0;
                Enter(ConversationPhase.Consequence);
                PlayLine(selected.consequence[0]);
            }
            else if (Phase == ConversationPhase.Consequence)
            {
                lineIndex++;
                if (lineIndex < selected.consequence.Length)
                    PlayLine(selected.consequence[lineIndex]);
                else
                {
                    aaronPose.SetPose(selected.finalPose);
                    if (selected.reactionSeconds > 0)
                    {
                        Enter(ConversationPhase.Reaction);
                        aaronPose.PlayAction(selected.endAction, selected.reactionSeconds);
                        heading.text = message.text = string.Empty;
                        Render();
                    }
                    else
                        ShowExplanation();
                }
            }
        }
        private void ShowExplanation()
        {
            aaronPose.FinishAction();
            Enter(ConversationPhase.Explanation);
            Render();
        }
        private void Complete()
        {
            var callback = completed;
            completed = null;
            completedThisRun = true;
            SaveResult();
            Enter(ConversationPhase.Completed);
            StopVoice();
            dimmer.SetActive(false);
            UIInteraction.ClearSelection();
            callback?.Invoke();
        }
        private void PlayLine(ConversationLine line)
        {
            PhaseElapsed = 0;
            currentLine = line;
            lineStarted = false;
            heading.text = message.text = string.Empty;
            aaronPose.SetFrozen(false);
            // Pose starts with the displayed subtitle, after the authored pause.
            float speechDuration = line.voice != null ? line.voice.length + Content.audioReadingHoldSeconds :
                line.seconds > 0 ? line.seconds : Mathf.Max(Content.minimumTextSeconds, line.text.Length / Mathf.Max(1, Content.charactersPerSecond));
            lineDuration = line.pauseBeforeSeconds + speechDuration + line.holdAfterSeconds;
            if (line.pauseBeforeSeconds <= 0)
                StartLineVoice();
            Render();
        }
        private void StartLineVoice()
        {
            lineStarted = true;
            aaronPose.BeginLine(currentLine.pose, currentLine.role == ConversationSpeaker.Aaron && !currentLine.thought,
                currentLine.voice != null ? currentLine.voice.length : Mathf.Max(.1f, lineDuration - currentLine.pauseBeforeSeconds - currentLine.holdAfterSeconds));
            heading.text = currentLine.speaker.ToUpperInvariant();
            message.text = currentLine.text;
            message.fontStyle = currentLine.thought ? FontStyles.Italic : FontStyles.Normal;
            heading.color = new Color32(142, 232, 207, 255);
            subtitleTypewriter.Apply(message, 0, lineDuration - currentLine.pauseBeforeSeconds);
            activeVoice = currentLine.thought && thoughtVoice != null ? thoughtVoice : currentLine.role == ConversationSpeaker.Teacher ? teacherVoice : aaronVoice;
            if (currentLine.voice != null)
            {
                activeVoice.clip = currentLine.voice;
                activeVoice.Play();
            }
            else
                activeVoice = null;
        }
        public void PresentSequencedLine(int index, ConversationLine line, float elapsed)
        {
            if (Application.isPlaying && (!IsSequencePlaying || Phase != ConversationPhase.Introduction))
                return;
            lineIndex = index;
            currentLine = line;
            PhaseElapsed = elapsed;
            heading.text = line == null ? string.Empty : line.speaker.ToUpperInvariant();
            heading.color = new Color32(142, 232, 207, 255);
            message.text = line == null ? string.Empty : line.text;
            message.fontStyle = line != null && line.thought ? FontStyles.Italic : FontStyles.Normal;
            if (line != null)
                subtitleTypewriter.Apply(message, elapsed,
                line.voice != null ? line.voice.length : line.seconds);
        }
        public void Replay()
        {
            if (!CanInteract || (Phase != ConversationPhase.Explanation && Phase != ConversationPhase.ReplayPrompt))
                return;
            AttemptNumber++;
            SaveResult();
            UIInteraction.ClearSelection();
            StopVoice();
            selected = null;
            aaronPose.ResetPose();
            aaronPose.SetPose(ConversationPose.Hesitant);
            Enter(ConversationPhase.Choosing);
            Render();
        }
        public void Stop()
        {
            if (sequencePlayer != null)
                sequencePlayer.Stop();
            if (IsActive || Phase == ConversationPhase.Completed)
                SaveResult();
            StopVoice();
            completed = null;
            selected = null;
            Enter(ConversationPhase.Inactive);
            if (aaronPose != null)
                aaronPose.ResetPose();
            if (choices != null)
                choices.SetActive(false);
            if (dimmer != null)
                dimmer.SetActive(false);
            if (difficulty != null)
                difficulty.gameObject.SetActive(false);
            if (subtitlePanel != null)
                subtitlePanel.SetActive(false);
            if (informationPanel != null)
                informationPanel.SetActive(false);
            if (nextButton != null)
            {
                nextButton.gameObject.SetActive(true);
                nextButton.interactable = true;
            }
        }
        private void StopVoice()
        {
            if (activeVoice != null)
                activeVoice.Stop();
            if (aaronPose != null)
                aaronPose.EndLine();
            if (teacherVoice != null)
                teacherVoice.Stop();
            if (aaronVoice != null)
                aaronVoice.Stop();
            activeVoice = null;
            voicePaused = false;
        }
        private void Pause()
        {
            voicePaused = activeVoice != null && activeVoice.clip != null;
            if (voicePaused)
                activeVoice.Pause();
            if (dimmer != null)
                dimmer.SetActive(false);
        }
        private void Resume()
        {
            if (voicePaused && activeVoice != null && IsLine)
                activeVoice.UnPause();
            voicePaused = false;
            if (IsActive)
                Render();
        }
        private void Render()
        {
            bool choosing = Phase == ConversationPhase.Choosing;
            bool explanation = Phase == ConversationPhase.Explanation;
            bool replay = Phase == ConversationPhase.ReplayPrompt;
            if (panelLayout != null)
            {
                if (subtitlePanel != null)
                    SetPanelRect(subtitlePanel, panelLayout.dialogueMin, panelLayout.dialogueMax);
                if (informationPanel != null)
                    SetPanelRect(informationPanel,
                        choosing ? panelLayout.choiceMin : panelLayout.informationMin,
                        choosing ? panelLayout.choiceMax : panelLayout.informationMax);
            }
            informationHeading.gameObject.SetActive(true);
            var surface = informationPanel.GetComponent<UnityEngine.UI.Image>();
            if (surface != null)
            {
                Color background = choosing ? new Color32(18, 58, 67, 255) : Color.white;
                background.a = panelLayout != null ? panelLayout.panelOpacity : .84f;
                surface.color = background;
            }
            var ink = choosing ? new Color32(250, 245, 233, 255) : new Color32(18, 58, 67, 255);
            informationHeading.color = informationMessage.color = difficulty.color = ink;
            informationMessage.gameObject.SetActive(!choosing);
            aaronPose.SetFrozen(choosing || explanation || replay);
            choices.SetActive(choosing);
            message.gameObject.SetActive(!choosing);
            nextButton.gameObject.SetActive(explanation || replay);
            nextButton.interactable = true;
            difficulty.gameObject.SetActive(explanation);
            dimmer.SetActive((explanation || replay) && !session.IsPaused && !session.IsDeveloperMenuOpen);
            if (choosing)
            {
                informationHeading.text = presentation.chooseResponse;
                informationMessage.text = string.Empty;
                for (int i = 0; i < responseButtons.Length; i++)
                {
                    responseButtons[i].gameObject.SetActive(i < Content.responses.Length);
                    if (i >= Content.responses.Length)
                        continue;
                    var response = Content.responses[displayOrder[i]];
                    responseButtons[i].GetComponentInChildren<TMP_Text>().text = string.IsNullOrWhiteSpace(response.choiceText) ? response.text : response.choiceText;
                }
            }
            else if (explanation)
            {
                informationHeading.text = selected.explanationTitle;
                informationMessage.text = selected.explanation;
                difficulty.text = !string.IsNullOrWhiteSpace(selected.primaryDifficultyLabel) ? selected.primaryDifficultyLabel
                    : string.IsNullOrWhiteSpace(selected.difficultyLabel) ? Content.difficultyLabel : selected.difficultyLabel;
                nextLabel.text = presentation.continueAction;
            }
            else if (replay)
            {
                informationHeading.text = presentation.replayHeading;
                informationMessage.text = string.IsNullOrWhiteSpace(Content.retryPrompt) ? presentation.replayPrompt : Content.retryPrompt;
                nextLabel.text = presentation.replayAction;
            }
            else
                nextLabel.text = presentation.nextLine;
            UpdateSurfaces();
        }
        private static void SetPanelRect(GameObject panel, Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        private void Enter(ConversationPhase phase)
        {
            Phase = phase;
            PhaseElapsed = 0;
            if (phase == ConversationPhase.Choosing)
                ArrangeResponses();
        }
        private void SaveResult()
        {
            if (Content == null || AttemptNumber == 0)
                return;
            var copy = new List<ChoiceAttempt>();
            foreach (var item in attempts)
                copy.Add(new ChoiceAttempt { responseId = item.responseId, attempt = item.attempt, decisionSeconds = item.decisionSeconds });
            results[Content.conversationId] = new ConversationResult
            {
                ConversationId = Content.conversationId,
                FirstChoiceId = FirstChoiceId,
                LastChoiceId = LastChoiceId,
                AttemptNumber = AttemptNumber,
                Completed = completedThisRun,
                Attempts = copy.AsReadOnly()
            };
        }
        public void ClearResults()
        {
            Stop();
            results.Clear();
            attempts.Clear();
            activeContent = null;
            FirstChoiceId = LastChoiceId = null;
            AttemptNumber = 0;
            completedThisRun = false;
        }
        public bool DeveloperNextLine()
        {
            if ((!Application.isEditor && !Debug.isDebugBuild) || !CanInteract || !IsLine)
                return false;
            if (IsSequencePlaying)
                return sequencePlayer.NextLine();
            AdvanceLine();
            return true;
        }
        public bool DeveloperReplay()
        {
            if ((!Application.isEditor && !Debug.isDebugBuild) || !CanInteract || Phase == ConversationPhase.WaitingForSeat)
                return false;
            AttemptNumber++;
            SaveResult();
            StartIntroduction();
            return true;
        }
    }
}
