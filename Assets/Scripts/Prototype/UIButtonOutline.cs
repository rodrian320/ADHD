using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

namespace ClassroomPrototype
{
    [RequireComponent(typeof(UnityEngine.UI.Button))]
    public sealed class UIButtonOutline : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private GameObject outline;
        private UnityEngine.UI.Button button;
        private readonly HashSet<int> hoveringPointers = new HashSet<int>();
        private void Awake() => button = GetComponent<UnityEngine.UI.Button>();
        private void OnEnable() { hoveringPointers.Clear(); if (outline != null) outline.SetActive(false); }
        private void OnDisable() { hoveringPointers.Clear(); if (outline != null) outline.SetActive(false); }
        public void OnPointerEnter(PointerEventData eventData) { hoveringPointers.Add(eventData.pointerId); Refresh(); }
        public void OnPointerExit(PointerEventData eventData) { hoveringPointers.Remove(eventData.pointerId); Refresh(); }
        private void Refresh() { if (outline != null) outline.SetActive(hoveringPointers.Count > 0 && button.IsInteractable()); }
    }
}
