using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;

namespace ClassroomPrototype
{
    // Read actual OpenXR joints; controller poses are never presented as tracked hands.
    [DefaultExecutionOrder(-110)]
    public sealed class TrackedHandInteraction : MonoBehaviour
    {
        [SerializeField] private bool leftHand;
        [SerializeField] private Transform trackingSpace;
        [SerializeField] private ExperienceModeController mode;
        [SerializeField] private VRClassroomUI ui;
        [SerializeField] private DeskWritingInteraction writing;
        [SerializeField] private XRDirectInteractor grab;
        [SerializeField] private XRGrabInteractable[] pickupProps;
        public XRGrabInteractable[] PickupProps => pickupProps;
        [SerializeField] private XRRayInteractor ray;
        [SerializeField] private XRInteractorLineVisual line;
        [SerializeField] private Renderer[] handRenderers;
        [SerializeField, Min(0)] private float aimSmoothingTime = .035f;
        private bool aimInitialized, menuVisuals;
        private Pose filteredAim;
        private Material[][] originalHandMaterials, menuHandMaterials;
        private int[] originalHandSorting;
        private Material originalLineMaterial, menuLineMaterial;
        private LineRenderer rayRenderer;
        private int originalLineSorting;
        private UnityEngine.UI.Image hitMarker, markerCenter;
        private static readonly Color IdleColor = new Color(.65f, .8f, 1f, .45f);
        private static readonly Color HoverColor = new Color(.3f, 1f, .8f);
        private static readonly Color PressColor = new Color(1f, .85f, .35f);
        [SerializeField] private float pinchClosedDistance = .025f, pinchOpenDistance = .04f;
        [Tooltip("Seated pickup assistance for classroom props on the shared interaction layer.")]
        [SerializeField, Range(.06f, .45f)] private float seatedGrabRadius = .30f;
        [SerializeField, Range(0, .1f)] private float grabExitMargin = .05f;
        private SphereCollider grabSphere;
        private bool withinReach;
        private readonly List<XRHandSubsystem> subsystems = new List<XRHandSubsystem>();
        private XRHandSubsystem subsystem;
        private bool pinching, armed, wasInteractive;
        private int context;
        public bool IsTracked
        {
            get; private set;
        }
        public bool IsLeftHand => leftHand;
        public XRDirectInteractor GrabInteractor => grab;
        public bool Pinching => pinching;
        public bool Armed => armed;
        public float PinchDistance { get; private set; } = float.NaN;
        public bool? RuntimePinch
        {
            get; private set;
        }
        public bool SystemGesture
        {
            get; private set;
        }
        public string TrackingStatus { get; private set; } = "Waiting for sample";

        private void OnEnable()
        {
            armed = false;
            grabSphere = grab.GetComponent<SphereCollider>();
            ResetReach();
            // A natural pinch can begin just outside the overlap volume. Keep
            // selecting while held; arming below still requires a fresh release.
            grab.selectActionTrigger = XRBaseInputInteractor.InputTriggerType.State;
            // Menus use controllers only. Keep joint tracking for desk interaction.
            ray.enableUIInteraction = false;
            ray.enabled = false;
            line.enabled = false;
            // Smooth the actual aim, never a separate visual that misses the click target.
            line.smoothMovement = false;
            line.overrideInteractorLineOrigin = false;
            line.stopLineAtFirstRaycastHit = true;
            line.lineWidth = .002f;
            line.widthCurve = AnimationCurve.Linear(0, .35f, 1, 1);
            line.setLineColorGradient = false;
        }
        private void OnDisable()
        {
            TrackingStatus = "Hand component disabled";
            Invalidate();
        }
        private void Update()
        {
            if (!mode.IsReady || mode.ActiveMode != ExperienceModeController.ExperienceMode.VR)
            {
                TrackingStatus = "VR mode not ready/active";
                Invalidate();
                return;
            }
            if (subsystem == null || !subsystem.running)
            {
                SubsystemManager.GetSubsystems(subsystems);
                subsystem = subsystems.Find(s => s.running);
            }
            if (subsystem == null)
            {
                TrackingStatus = "No running XRHandSubsystem";
                Invalidate();
                return;
            }
            XRHand hand = leftHand ? subsystem.leftHand : subsystem.rightHand;
            if (!hand.isTracked)
            {
                TrackingStatus = "Hand not tracked";
                Invalidate();
                return;
            }
            if (!hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out var thumb) ||
                !hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out var index) ||
                !hand.GetJoint(XRHandJointID.IndexProximal).TryGetPose(out var knuckle) ||
                !hand.GetJoint(XRHandJointID.Palm).TryGetPose(out var palm))
            {
                TrackingStatus = "Missing thumb/index/knuckle/palm pose";
                Invalidate();
                return;
            }
            Vector3 forward = index.position - knuckle.position;
            if (forward.sqrMagnitude < .00001f)
            {
                TrackingStatus = "Invalid index direction";
                Invalidate();
                return;
            }
            Pose pinchPose = new Pose((thumb.position + index.position) * .5f,
                Quaternion.LookRotation(forward, palm.rotation * Vector3.up));
            var aimHand = leftHand ? MetaAimHand.left : MetaAimHand.right;
            bool aimValid = aimHand != null && aimHand.isTracked.isPressed &&
                ((MetaAimFlags)aimHand.aimFlags.ReadValue() & MetaAimFlags.Valid) != 0;
            bool systemGesture = aimValid &&
                ((MetaAimFlags)aimHand.aimFlags.ReadValue() & MetaAimFlags.SystemGesture) != 0;
            // Runtime aim is more stable than a ray along a bending index finger.
            Pose aimPose = aimValid ? new Pose(aimHand.devicePosition.ReadValue(), aimHand.deviceRotation.ReadValue()) : pinchPose;
            // The wrist-to-knuckle direction does not curl with the fingertip during a pinch.
            if (!aimValid && hand.GetJoint(XRHandJointID.Wrist).TryGetPose(out var wrist))
            {
                Vector3 stableForward = knuckle.position - wrist.position;
                if (stableForward.sqrMagnitude > .00001f)
                    aimPose.rotation = Quaternion.LookRotation(stableForward, palm.rotation * Vector3.up);
            }
            ApplySample(pinchPose, Vector3.Distance(thumb.position, index.position), aimPose, !systemGesture,
                aimValid ? (bool?)aimHand.indexPressed.isPressed : null);
        }

        private void ApplySample(Pose pinchPose, float distance, Pose aimPose, bool allowInput, bool? runtimePinch)
        {
            IsTracked = true;
            TrackingStatus = "Tracked";
            PinchDistance = distance;
            RuntimePinch = runtimePinch;
            SystemGesture = !allowInput;
            grab.transform.SetPositionAndRotation(trackingSpace.TransformPoint(pinchPose.position), trackingSpace.rotation * pinchPose.rotation);
            bool menu = ui.IsVRLayout && ui.IsMenuVisible;
            if (!aimInitialized || !menu || !allowInput || !wasInteractive)
                filteredAim = aimPose;
            else
            {
                float blend = aimSmoothingTime <= 0 ? 1 : 1 - Mathf.Exp(-Time.unscaledDeltaTime / aimSmoothingTime);
                filteredAim.position = Vector3.Lerp(filteredAim.position, aimPose.position, blend);
                filteredAim.rotation = Quaternion.Slerp(filteredAim.rotation, aimPose.rotation, blend);
            }
            aimInitialized = menu && allowInput;
            ray.transform.SetPositionAndRotation(trackingSpace.TransformPoint(filteredAim.position), trackingSpace.rotation * filteredAim.rotation);
            bool desk = writing.Available && !menu;
            int nextContext = desk ? 2 : 0;
            bool interactive = allowInput && nextContext != 0;
            // A pinch held through tracking recovery or a menu transition cannot click/grab.
            if (!wasInteractive || nextContext != context)
            {
                armed = false;
                pinching = false;
            }
            wasInteractive = interactive;
            context = nextContext;
            // Joint contact remains available for desk grabs even when Link's
            // runtime pinch signal stays false. Menu UI belongs to controllers.
            // A clearly open hand always releases even if runtime input is stale.
            bool opened = distance >= pinchOpenDistance;
            bool closed = distance <= pinchClosedDistance || runtimePinch == true;
            if (opened)
            {
                armed = true;
                pinching = false;
            }
            else if (closed && armed && interactive)
                pinching = true;
            if (!interactive)
            {
                pinching = false;
                armed = false;
            }
            UpdateReach(desk && interactive);
            SetButton(grab.selectInput, desk && pinching && interactive);
            SetButton(ray.uiPressInput, false);
            grab.enabled = desk && allowInput;
            ray.enableUIInteraction = false;
            line.enabled = false;
        }

        private void ResetReach()
        {
            withinReach = false;
            if (grabSphere != null)
                grabSphere.radius = seatedGrabRadius;
        }

        private void UpdateReach(bool available)
        {
            if (!available || grabSphere == null)
            {
                ResetReach();
                return;
            }
            Vector3 center = grabSphere.transform.TransformPoint(grabSphere.center);
            float nearest = DistanceTo(writing.GrabInteractable, center);
            if (pickupProps != null)
                foreach (var item in pickupProps)
                    nearest = Mathf.Min(nearest, DistanceTo(item, center));
            float scale = Mathf.Abs(grabSphere.transform.lossyScale.x);
            float threshold = (seatedGrabRadius + (withinReach ? grabExitMargin : 0)) * scale;
            withinReach = nearest <= threshold;
            grabSphere.radius = seatedGrabRadius + (withinReach ? grabExitMargin : 0);
        }

        private float DistanceTo(XRGrabInteractable item, Vector3 center)
        {
            if (item == null || !item.isActiveAndEnabled || item.isSelected && !grab.IsSelecting(item))
                return float.PositiveInfinity;
            float distance = float.PositiveInfinity;
            foreach (var collider in item.colliders)
                if (collider != null && collider.enabled && collider.gameObject.activeInHierarchy)
                    distance = Mathf.Min(distance, Vector3.Distance(center, collider.ClosestPoint(center)));
            return distance;
        }

        private static void SetButton(XRInputButtonReader input, bool pressed)
        {
            if (pressed != input.manualPerformed)
            {
                if (pressed)
                    input.manualFramePerformed = Time.frameCount;
                else
                    input.manualFrameCompleted = Time.frameCount;
            }
            input.manualPerformed = pressed;
            input.manualValue = pressed ? 1 : 0;
        }

        private void Invalidate()
        {
            aimInitialized = false;
            SetMenuVisuals(false);
            if (hitMarker != null)
                hitMarker.gameObject.SetActive(false);
            IsTracked = false;
            pinching = armed = wasInteractive = false;
            context = 0;
            PinchDistance = float.NaN;
            RuntimePinch = null;
            SystemGesture = false;
            ResetReach();
            if (grab != null)
            {
                SetButton(grab.selectInput, false);
                grab.enabled = false;
            }
            if (ray != null)
            {
                SetButton(ray.uiPressInput, false);
                ray.enableUIInteraction = false;
            }
            if (line != null)
                line.enabled = false;
            if (handRenderers != null)
                foreach (var renderer in handRenderers)
                    if (renderer != null)
                        renderer.enabled = false;
        }

        private void LateUpdate()
        {
            foreach (var renderer in handRenderers)
                renderer.enabled = IsTracked;
            bool visible = IsTracked && line.enabled && ray.enableUIInteraction;
            SetMenuVisuals(visible);
            UpdateMenuCursor(visible);
        }

        private void InitializeMenuVisuals()
        {
            if (originalHandMaterials != null)
                return;
            // Resources keeps the runtime-only shader in headset builds as well as the Editor.
            var shader = Resources.Load<Shader>("HandMenuOverlay");
            if (shader == null)
                return;
            originalHandMaterials = new Material[handRenderers.Length][];
            menuHandMaterials = new Material[handRenderers.Length][];
            originalHandSorting = new int[handRenderers.Length];
            for (int i = 0; i < handRenderers.Length; i++)
            {
                originalHandMaterials[i] = handRenderers[i].sharedMaterials;
                originalHandSorting[i] = handRenderers[i].sortingOrder;
                menuHandMaterials[i] = new Material[originalHandMaterials[i].Length];
                for (int j = 0; j < menuHandMaterials[i].Length; j++)
                {
                    var source = originalHandMaterials[i][j];
                    var material = new Material(shader) { name = "Hand menu feedback" };
                    material.SetColor("_Color", source != null && source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : new Color(.72f, .57f, .44f));
                    material.SetFloat("_Shading", 1);
                    menuHandMaterials[i][j] = material;
                }
            }
            rayRenderer = line.GetComponent<LineRenderer>();
            originalLineMaterial = rayRenderer.sharedMaterial;
            originalLineSorting = rayRenderer.sortingOrder;
            menuLineMaterial = new Material(shader) { name = "Hand menu ray" };
        }

        private void SetMenuVisuals(bool visible)
        {
            if (originalHandMaterials == null || menuVisuals == visible)
                return;
            menuVisuals = visible;
            for (int i = 0; i < handRenderers.Length; i++)
            {
                if (handRenderers[i] == null)
                    continue;
                handRenderers[i].sharedMaterials = visible ? menuHandMaterials[i] : originalHandMaterials[i];
                handRenderers[i].sortingOrder = visible ? 100 : originalHandSorting[i];
            }
            rayRenderer.sharedMaterial = visible ? menuLineMaterial : originalLineMaterial;
            rayRenderer.sortingOrder = visible ? 101 : originalLineSorting;
        }

        private void UpdateMenuCursor(bool visible)
        {
            if (hitMarker != null)
                hitMarker.gameObject.SetActive(false);
            if (rayRenderer != null)
                rayRenderer.startColor = rayRenderer.endColor = IdleColor;
            if (!visible || !ray.TryGetCurrentUIRaycastResult(out var hit) || hit.gameObject == null)
                return;
            var graphic = hit.gameObject.GetComponent<UnityEngine.UI.Graphic>();
            if (graphic == null || graphic.canvas == null)
                return;
            var button = hit.gameObject.GetComponentInParent<UnityEngine.UI.Button>();
            bool clickable = button != null && button.IsActive() && button.IsInteractable();
            Color color = pinching ? PressColor : clickable ? HoverColor : IdleColor;
            if (rayRenderer != null)
                rayRenderer.startColor = rayRenderer.endColor = color;
            var canvasTransform = graphic.canvas.transform;
            if (hitMarker == null)
            {
                hitMarker = MakeCursor("Hand aim cursor", canvasTransform, 14, Color.black);
                markerCenter = MakeCursor("Center", hitMarker.transform, 8, Color.white);
                var canvas = hitMarker.gameObject.AddComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = 102;
            }
            if (hitMarker.transform.parent != canvasTransform)
                hitMarker.transform.SetParent(canvasTransform, false);
            hitMarker.transform.SetPositionAndRotation(hit.worldPosition - canvasTransform.forward * .002f, canvasTransform.rotation);
            hitMarker.material = markerCenter.material = graphic.material;
            hitMarker.rectTransform.sizeDelta = Vector2.one * (pinching ? 11 : 14);
            markerCenter.color = color;
            hitMarker.gameObject.SetActive(true);
        }

        private static UnityEngine.UI.Image MakeCursor(string label, Transform parent, float size, Color color)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<UnityEngine.UI.Image>();
            image.raycastTarget = false;
            image.color = color;
            image.rectTransform.sizeDelta = Vector2.one * size;
            return image;
        }

        private void OnDestroy()
        {
            SetMenuVisuals(false);
            if (hitMarker != null)
                Destroy(hitMarker.gameObject);
            if (menuLineMaterial != null)
                Destroy(menuLineMaterial);
            if (menuHandMaterials != null)
                foreach (var materials in menuHandMaterials)
                    foreach (var material in materials)
                        Destroy(material);
        }
    }
}
