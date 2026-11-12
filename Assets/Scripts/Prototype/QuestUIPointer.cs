using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;

namespace ClassroomPrototype
{
    public sealed class QuestUIPointer : MonoBehaviour
    {
        [SerializeField] private VRClassroomUI ui;
        [SerializeField] private XRRayInteractor ray;
        [SerializeField] private XRInteractorLineVisual line;
        [SerializeField] private InputAction tracked;
        private UnityEngine.UI.Image hitMarker, markerCenter;
        private static readonly Color BackgroundColor = new Color(1f, .72f, .2f);
        private static readonly Color ButtonColor = new Color(.3f, 1f, .8f);
        private readonly Gradient backgroundGradient = Solid(BackgroundColor);
        private readonly Gradient buttonGradient = Solid(ButtonColor);
        public InputAction TrackingInput { get => tracked; set => tracked = value; }
        private void OnEnable()
        {
            tracked.Enable();
            // Aim feedback must match the ray used by the UI event system.
            line.smoothMovement = false;
        }
        private void OnDisable()
        {
            tracked.Disable();
            ray.enabled = line.enabled = false;
            if (hitMarker != null) Destroy(hitMarker.gameObject);
            hitMarker = markerCenter = null;
        }

        private void OnDestroy() => tracked?.Dispose();

        private void Update()
        {
            bool available = ui.IsVRLayout && tracked.ReadValue<float>() > .5f;
            ray.enabled = available;
            // Keep rays out of the lesson except when pointing at its controls.
            line.enabled = available && (ui.IsMenuVisible || ray.TryGetCurrentUIRaycastResult(out _));
        }

        private void LateUpdate()
        {
            if (!ray.isActiveAndEnabled || !line.enabled ||
                !ray.TryGetCurrentUIRaycastResult(out var hit) || hit.gameObject == null)
            {
                if (hitMarker != null) hitMarker.gameObject.SetActive(false);
                return;
            }
            var graphic = hit.gameObject.GetComponent<UnityEngine.UI.Graphic>();
            if (graphic == null || graphic.canvas == null)
            {
                if (hitMarker != null) hitMarker.gameObject.SetActive(false);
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
                hitMarker = MakeMarker(name + " Hit Cursor", canvasTransform, 14, Color.black);
                markerCenter = MakeMarker("Center", hitMarker.transform, 8, Color.white);
            }
            // Reparent only when moving between the menu and subtitle canvases.
            if (hitMarker.transform.parent != canvasTransform)
                hitMarker.transform.SetParent(canvasTransform, false);
            hitMarker.transform.SetPositionAndRotation(hit.worldPosition - canvasTransform.forward * .002f,
                canvasTransform.rotation);
            hitMarker.material = markerCenter.material = graphic.material;
            markerCenter.color = clickable ? ButtonColor : BackgroundColor;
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
