using TMPro;
using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

namespace ClassroomPrototype
{
    [DisallowMultipleComponent]
    public sealed class ExperienceMenuController : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;
        [SerializeField] private ExperienceFlowController flow;
        [SerializeField] private ClassroomViewController view;
        [SerializeField] private ExperienceComfortController comfort;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text title, instruction;
        [SerializeField] private TMP_Text[] values;
        [SerializeField] private UnityEngine.UI.Button settingsButton, exitButton, restartSceneButton, floatingPauseButton;
        [SerializeField] private UnityEngine.UI.Button resetViewButton;
        [SerializeField] private GameObject pauseActions;
        [SerializeField] private UnityEngine.UI.Button[] decreaseButtons, increaseButtons;
        [SerializeField] private UnityEngine.UI.Button visualsButton, audioButton, handButton, resetButton, practiceButton, doneButton;
        [SerializeField] private UnityEngine.UI.Button instantSubtitlesButton;
        [SerializeField] private UnityEngine.UI.Button scenarioReturnButton;
        private readonly List<(UnityEngine.UI.Button button, UnityAction action)> bindings = new List<(UnityEngine.UI.Button, UnityAction)>();
        private bool setup, setupAccepted, practiced;
        public bool IsOpen => panel != null && panel.activeSelf;
        public bool IsSetup => IsOpen && setup;
        public bool HasPracticed => practiced;
        private ExperienceComfortProfile Content => comfort.Profile;
        private void OnEnable()
        {
            Bind(settingsButton, OpenSettings);
            Bind(exitButton, Exit);
            Bind(restartSceneButton, RestartScene);
            Bind(resetViewButton, view.Recenter);
            Bind(floatingPauseButton, session.PauseSession);
            floatingPauseButton.gameObject.SetActive(false); // Legacy passive-screen control; pause is available from input.
            Bind(decreaseButtons[0], () => comfort.ChangeSubtitleSize(-1));
            Bind(increaseButtons[0], () => comfort.ChangeSubtitleSize(1));
            Bind(decreaseButtons[1], () => comfort.ChangeDialogueVolume(-1));
            Bind(increaseButtons[1], () => comfort.ChangeDialogueVolume(1));
            Bind(decreaseButtons[2], () => comfort.ChangeEffectsVolume(-1));
            Bind(increaseButtons[2], () => comfort.ChangeEffectsVolume(1));
            Bind(visualsButton, comfort.ToggleVisuals);
            Bind(audioButton, comfort.ToggleAudio);
            Bind(handButton, comfort.ChangeHand);
            if (instantSubtitlesButton != null)
                Bind(instantSubtitlesButton, comfort.ToggleInstantSubtitles);
            resetButton.gameObject.SetActive(false);
            Bind(practiceButton, Practice);
            Bind(doneButton, Done);
            comfort.Changed += Render;
            panel.SetActive(false);
        }
        private void Bind(UnityEngine.UI.Button button, UnityAction action)
        {
            button.onClick.AddListener(action);
            bindings.Add((button, action));
        }
        private void OnDisable()
        {
            if (comfort != null)
                comfort.Changed -= Render;
            foreach (var binding in bindings)
                if (binding.button != null)
                    binding.button.onClick.RemoveListener(binding.action);
            bindings.Clear();
            if (panel != null)
                panel.SetActive(false);
        }
        public bool TryOpenSetup()
        {
            if (setupAccepted)
                return false;
            setup = true;
            practiced = false;
            Open();
            return true;
        }
        public void OpenSettings()
        {
            setup = false;
            practiced = false;
            Open();
        }
        private void Open()
        {
            if (session.IsDeveloperMenuOpen)
                return;
            if (session.CanPause && !session.IsPaused)
                session.PauseSession();
            session.HideForOverlay();
            panel.SetActive(true);
            Render();
            UIInteraction.ClearSelection();
        }
        private void Practice()
        {
            practiced = true;
            Render();
        }
        private void Done()
        {
            bool begin = setup;
            if (begin)
                setupAccepted = true;
            Close();
            if (begin)
                session.BeginOrResume();
        }
        public void Close(bool restorePresentation = true)
        {
            panel.SetActive(false);
            setup = false;
            if (restorePresentation)
                session.RestorePresentation();
            UIInteraction.ClearSelection();
        }
        public void ResetSetup() => setupAccepted = false;
        public void SetContext(bool starting, bool paused)
        {
            settingsButton.gameObject.SetActive(paused);
            exitButton.gameObject.SetActive(starting || paused);
            restartSceneButton.gameObject.SetActive(paused);
            resetViewButton.gameObject.SetActive(paused);
            pauseActions.SetActive(paused);
        }
        public bool Back()
        {
            if (!IsOpen)
                return false;
            Close();
            return true;
        }
        private void RestartScene()
        {
            Close(false);
            flow.RestartCurrentScene();
        }
        private void Exit()
        {
            Close(false);
            session.EndSession();
            if (!Application.isEditor)
                Application.Quit();
        }
        private void Render()
        {
            if (comfort == null)
                return;
            title.text = setup ? Content.setupTitle : Content.settingsTitle;
            if (scenarioReturnButton != null)
                scenarioReturnButton.gameObject.SetActive(!setup);
            instruction.text = practiced ? Content.practiceComplete : setup ? Content.practicePrompt : Content.instructions;
            values[0].text = Content.subtitleSizeNames[comfort.SubtitleSize];
            values[1].text = comfort.DialogueVolume.ToString("P0");
            values[2].text = comfort.EffectsVolume.ToString("P0");
            visualsButton.GetComponentInChildren<TMP_Text>().text = comfort.ReducedVisuals ? Content.enabledLabel : Content.disabledLabel;
            audioButton.GetComponentInChildren<TMP_Text>().text = comfort.ReducedAudio ? Content.enabledLabel : Content.disabledLabel;
            if (instantSubtitlesButton != null)
                instantSubtitlesButton.GetComponentInChildren<TMP_Text>().text = comfort.InstantSubtitles ? Content.enabledLabel : Content.disabledLabel;
            handButton.GetComponentInChildren<TMP_Text>().text = comfort.PreferredHand == PreferredController.Either ? Content.eitherLabel : comfort.PreferredHand == PreferredController.Left ? Content.leftLabel : Content.rightLabel;
            doneButton.GetComponentInChildren<TMP_Text>().text = setup ? Content.beginAction : Content.backAction;
            doneButton.interactable = true;
        }
    }
}
