using UnityEngine;

namespace ClassroomPrototype
{
    // Hide only environment rendering. Story objects and XR input keep their lifecycle.
    [DefaultExecutionOrder(800), DisallowMultipleComponent]
    public sealed class ScenarioSelectionBackdrop : MonoBehaviour
    {
        [SerializeField] private ScenarioSelectionController selection;
        [SerializeField] private Renderer[] environmentRenderers = System.Array.Empty<Renderer>();
        private bool[] previous;
        private bool hidden;
        private void OnEnable()
        {
            previous = new bool[environmentRenderers.Length];
            for (int i = 0; i < previous.Length; i++)
                if (environmentRenderers[i] != null)
                    previous[i] = environmentRenderers[i].forceRenderingOff;
            Apply();
        }
        private void LateUpdate() => Apply();
        private void Apply()
        {
            bool next = selection != null && !selection.HasSelection;
            if (next == hidden)
                return;
            hidden = next;
            for (int i = 0; i < environmentRenderers.Length; i++)
                if (environmentRenderers[i] != null)
                    environmentRenderers[i].forceRenderingOff = hidden || previous[i];
        }
        private void OnDisable()
        {
            if (hidden && previous != null)
                for (int i = 0; i < environmentRenderers.Length; i++)
                    if (environmentRenderers[i] != null)
                        environmentRenderers[i].forceRenderingOff = previous[i];
            hidden = false;
        }
    }
}
