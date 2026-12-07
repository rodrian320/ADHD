using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

namespace ClassroomPrototype
{
    [DisallowMultipleComponent]
    public sealed class ScenarioSelectionController : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;
        [SerializeField] private ExperienceFlowController flow;
        [SerializeField] private ExperienceMenuController menus;
        [SerializeField] private HomeworkScenarioController homework;
        [SerializeField] private GameObject panel, scenarios, homeworkPreview;
        [SerializeField] private UnityEngine.UI.Button classroomButton, homeworkButton, backButton, settingsButton, exitButton;
        [SerializeField] private UnityEngine.UI.Button[] returnButtons;
        [SerializeField] private UnityEngine.UI.Button introductionReturnButton, settingsReturnButton;
        private readonly List<(UnityEngine.UI.Button button, UnityAction action)> bindings = new List<(UnityEngine.UI.Button, UnityAction)>();
        public bool HasSelection
        {
            get; private set;
        }
        public string SelectedScenarioId => HasSelection ? homework != null && homework.IsSelected ? "homework" : "classroom" : null;
        public bool IsOpen => panel != null && panel.activeInHierarchy;
        public bool IsHomeworkPreview => IsOpen && homeworkPreview.activeSelf;
        private bool CanSelect => IsOpen && session.IsViewReady && !session.IsTransitioning && !session.IsDeveloperMenuOpen && !session.IsSettingsOpen;

        private void OnEnable()
        {
            Bind(classroomButton, SelectClassroom);
            Bind(homeworkButton, PreviewHomework);
            Bind(backButton, BackToScenarios);
            Bind(settingsButton, () => { if (CanSelect) menus.OpenSettings(); });
            Bind(exitButton, () => { if (CanSelect && !Application.isEditor) Application.Quit(); });
            foreach (var button in returnButtons)
                Bind(button, ReturnToSelection);
            SetIntroductionActionsVisible(false);
            flow.StageChanged += OnStageChanged;
        }
        private void OnDisable()
        {
            foreach (var binding in bindings)
                if (binding.button != null)
                    binding.button.onClick.RemoveListener(binding.action);
            bindings.Clear();
            if (flow != null)
                flow.StageChanged -= OnStageChanged;
            Hide();
        }
        private void Bind(UnityEngine.UI.Button button, UnityAction action)
        {
            if (button == null)
                return;
            button.onClick.AddListener(action);
            bindings.Add((button, action));
        }
        public void Show()
        {
            if (panel == null || HasSelection)
                return;
            panel.SetActive(true);
            scenarios.SetActive(true);
            homeworkPreview.SetActive(false);
            UIInteraction.ClearSelection();
        }
        public void Hide()
        {
            if (panel != null)
                panel.SetActive(false);
        }
        public void SetIntroductionActionsVisible(bool visible)
        {
            foreach (var button in returnButtons)
                if (button != null)
                    button.gameObject.SetActive(button == settingsReturnButton || (button == introductionReturnButton && visible));
        }
        public void SelectClassroom()
        {
            if (!CanSelect)
                return;
            if (homework != null)
                homework.Deselect();
            HasSelection = true;
            Hide();
            session.RestorePresentation();
            UIInteraction.ClearSelection();
        }
        public void PreviewHomework()
        {
            if (!CanSelect)
                return;
            if (homework != null)
            {
                homework.Select();
                HasSelection = true;
                Hide();
                session.RestorePresentation();
                UIInteraction.ClearSelection();
                return;
            }
            scenarios.SetActive(false);
            homeworkPreview.SetActive(true);
            UIInteraction.ClearSelection();
        }
        public void BackToScenarios()
        {
            if (!CanSelect)
                return;
            Show();
        }
        public bool Back()
        {
            if (!IsHomeworkPreview || !CanSelect)
                return false;
            BackToScenarios();
            return true;
        }
        private void Update()
        {
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
                Back();
        }
        public void ReturnToSelection()
        {
            if (session.IsDeveloperMenuOpen || session.IsTransitioning)
                return;
            if (menus != null && menus.IsOpen)
                menus.Close(false);
            HasSelection = false;
            flow.RestartExperience();
            if (homework != null)
                homework.Deselect();
        }
        private void OnStageChanged(ExperienceFlowController.FlowStage stage)
        {
            // Developer chapter jumps use the same selection boundary as normal entry.
            if (stage == ExperienceFlowController.FlowStage.Ready || stage == ExperienceFlowController.FlowStage.Ended)
                return;
            HasSelection = true;
            Hide();
        }
    }
}
