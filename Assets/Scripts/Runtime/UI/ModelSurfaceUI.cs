using UnityEngine;

namespace ClassroomPrototype
{
    // A physical display follows its model, never the viewer or the subtitle rig.
    [DefaultExecutionOrder(400), DisallowMultipleComponent, RequireComponent(typeof(Canvas))]
    public sealed class ModelSurfaceUI : MonoBehaviour
    {
        [SerializeField] private Transform surface;
        [SerializeField] private Vector3 surfaceLocalPosition;
        [SerializeField] private Quaternion surfaceLocalRotation = Quaternion.identity;

        private void OnEnable() => SnapToSurface();
        private void LateUpdate() => SnapToSurface();

        public void SnapToSurface()
        {
            if (surface == null) return;
            transform.SetPositionAndRotation(surface.TransformPoint(surfaceLocalPosition),
                surface.rotation * surfaceLocalRotation);
        }
    }
}
