using UnityEngine;

namespace ClassroomPrototype
{
    // The teacher's final question trails over the bedroom fade, independent of
    // the conversation source that is stopped when the chapter changes.
    [DisallowMultipleComponent]
    public sealed class HomeworkMemoryEcho : MonoBehaviour
    {
        [SerializeField] private HomeworkScenarioController scenario;
        [SerializeField] private ExperienceFlowController flow;
        [SerializeField] private PrototypeSession session;
        [SerializeField] private AudioSource echo;
        private bool paused;
        private bool restartPending;
        private void OnEnable()
        {
            flow.StageChanged += OnStage;
            session.SessionEnded += Stop;
            session.FlowStepExited += OnFlowExited;
        }
        private void OnStage(ExperienceFlowController.FlowStage stage)
        {
            Stop();
            if (scenario.IsSelected && stage == ExperienceFlowController.FlowStage.ClassroomMemory)
                echo.Play();
        }
        private void Update()
        {
            if (!scenario.IsSelected)
            {
                Stop();
                return;
            }
            if (restartPending)
            {
                restartPending = false;
                if (flow.Stage == ExperienceFlowController.FlowStage.ClassroomMemory)
                    echo.Play();
            }
            bool next = session.IsPaused || session.IsSettingsOpen || session.IsDeveloperMenuOpen;
            if (next == paused)
                return;
            paused = next;
            if (paused)
                echo.Pause();
            else
                echo.UnPause();
        }
        private void OnFlowExited()
        {
            Stop();
            // Restarting the same chapter does not emit StageChanged.
            restartPending = scenario.IsSelected && flow.Stage == ExperienceFlowController.FlowStage.ClassroomMemory;
        }
        private void Stop()
        {
            if (echo != null)
                echo.Stop();
            paused = false;
            restartPending = false;
        }
        private void OnDisable()
        {
            if (flow != null)
                flow.StageChanged -= OnStage;
            if (session != null)
            {
                session.SessionEnded -= Stop;
                session.FlowStepExited -= OnFlowExited;
            }
            Stop();
        }
    }
}
