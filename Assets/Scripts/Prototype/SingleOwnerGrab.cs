using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace ClassroomPrototype
{
    [RequireComponent(typeof(XRGrabInteractable))]
    public sealed class SingleOwnerGrab : MonoBehaviour, IXRSelectFilter
    {
        public bool canProcess => isActiveAndEnabled;
        private void OnEnable() => GetComponent<XRGrabInteractable>().selectFilters.Add(this);
        private void OnDisable() => GetComponent<XRGrabInteractable>().selectFilters.Remove(this);
        public bool Process(IXRSelectInteractor hand, IXRSelectInteractable item) =>
            (!item.isSelected || hand.IsSelecting(item)) && (!hand.hasSelection || hand.IsSelecting(item));
    }
}
