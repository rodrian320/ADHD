using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;

namespace ClassroomPrototype
{
    [DefaultExecutionOrder(200)]
    public sealed class QuestUIPointer : MonoBehaviour
    {
        [SerializeField] private VRClassroomUI ui;
        [SerializeField] private XRRayInteractor ray;
        [SerializeField] private XRInteractorLineVisual line;
        [SerializeField] private InputAction tracked;
        [SerializeField] private ExperienceComfortController comfort;
        [SerializeField] private bool leftHand;
        [SerializeField] private TrackedHandInteraction trackedHand;
        private UnityEngine.UI.Image hitMarker, markerCenter;
        [SerializeField] private Color backgroundColor = new Color(1f, .72f, .2f), buttonColor = new Color(.3f, 1f, .8f);
        [SerializeField, Min(1)] private float markerSize = 14, markerCenterSize = 8;
        [SerializeField, Min(0)] private float markerSurfaceOffset = .002f;
        private Gradient backgroundGradient, buttonGradient;
        public InputAction TrackingInput
        {
            get => tracked; set => tracked = value;
        }
        private void OnEnable()
        {
            backgroundGradient = Solid(backgroundColor);
            buttonGradient = Solid(buttonColor);
            tracked.Enable();
            // Aim feedback must match the ray used by the UI event system.
            line.smoothMovement = false;
            ray.enableUIInteraction = false;
            ray.enabled = true;
            line.enabled = false;
        }
        private void OnDisable()
        {
            tracked.Disable();
            ray.enableUIInteraction = false;
            ray.enabled = line.enabled = false;
            if (hitMarker != null)
                Destroy(hitMarker.gameObject);
            hitMarker = markerCenter = null;
        }

        private void OnDestroy() => tracked?.Dispose();

        private void Update()
        {
            // Hands and controllers can be reported simultaneously by Quest Link.
            // A tracked hand must never veto a tracked controller's UI input.
            bool available = ui.IsVRLayout && ui.IsMenuVisible && tracked.ReadValue<float>() > .5f;
            // Keep ray samples and input readers initialized through narration.
            // Only UI participation and the visual follow interactive surfaces.
            ray.enableUIInteraction = available;
            line.enabled = available;
        }

        private void LateUpdate()
        {
            if (!ray.isActiveAndEnabled || !line.enabled ||
                !ray.TryGetCurrentUIRaycastResult(out var hit) || hit.gameObject == null)
            {
                if (hitMarker != null)
                    hitMarker.gameObject.SetActive(false);
                return;
            }
            var graphic = hit.gameObject.GetComponent<UnityEngine.UI.Graphic>();
            if (graphic == null || graphic.canvas == null)
            {
                if (hitMarker != null)
                    hitMarker.gameObject.SetActive(false);
                return;
            }
            Transform canvasTransform = graphic.canvas.transform;
            var button = hit.gameObject.GetComponentInParent<UnityEngine.UI.Button>();
            bool clickable = button != null && button.IsActive() && button.IsInteractable();
            line.validColorGradient = clickable ? buttonGradient : backgroundGradient;

            // Place the cursor in the hit Canvas itself: this shows the actual
            // clickable location even if the controller ray is hard to judge in VR.
            if (hitMarker == null)
            {
                hitMarker = MakeMarker(name + " Hit Cursor", canvasTransform, markerSize, Color.black);
                markerCenter = MakeMarker("Center", hitMarker.transform, markerCenterSize, Color.white);
            }
            // Reparent only when moving between the menu and subtitle canvases.
            if (hitMarker.transform.parent != canvasTransform)
                hitMarker.transform.SetParent(canvasTransform, false);
            bool preferred = comfort != null && comfort.PreferredHand != PreferredController.Either && comfort.IsPreferredHand(leftHand);
            float scale = preferred ? comfort.Profile.preferredPointerScale : 1;
            hitMarker.rectTransform.sizeDelta = Vector2.one * markerSize * scale;
            markerCenter.rectTransform.sizeDelta = Vector2.one * markerCenterSize * scale;
            hitMarker.transform.SetPositionAndRotation(hit.worldPosition - canvasTransform.forward * markerSurfaceOffset,
                canvasTransform.rotation);
            hitMarker.material = markerCenter.material = graphic.material;
            markerCenter.color = clickable ? buttonColor : backgroundColor;
            hitMarker.gameObject.SetActive(true);
        }

        private static UnityEngine.UI.Image MakeMarker(string label, Transform parent, float size, Color color)
        {
            var marker = new GameObject(label, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            marker.layer = 5;
            marker.transform.SetParent(parent, false);
            var image = marker.GetComponent<UnityEngine.UI.Image>();
            image.raycastTarget = false;
            image.color = color;
            image.rectTransform.sizeDelta = Vector2.one * size;
            return image;
        }

        private static Gradient Solid(Color color)
        {
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(color, 0), new GradientColorKey(color, 1) },
                new[] { new GradientAlphaKey(color.a, 0), new GradientAlphaKey(color.a, 1) });
            return gradient;
        }
    }
}
