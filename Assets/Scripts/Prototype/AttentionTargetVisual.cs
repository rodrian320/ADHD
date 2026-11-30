using System;
using UnityEngine;

namespace ClassroomPrototype
{
    // A local material response; the renderer references can be replaced with final art.
    [DefaultExecutionOrder(220), DisallowMultipleComponent]
    public sealed class AttentionTargetVisual : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;
        [SerializeField] private AttentionCueController guidance;
        [SerializeField] private ExperienceComfortController comfort;
        [SerializeField] private Renderer[] renderers = Array.Empty<Renderer>();
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorProperty = Shader.PropertyToID("_Color");
        private MaterialPropertyBlock[] originals, working;
        private Color[] colors;
        private int[] properties;
        private Renderer[] slotRenderers;
        private int[] materialSlots;
        private bool applied;
        public float AppliedStrength { get; private set; }

        private void Awake()
        {
            var slots = new System.Collections.Generic.List<Renderer>();
            var indices = new System.Collections.Generic.List<int>();
            foreach (var renderer in renderers)
            {
                if (renderer == null) continue;
                for (int slot = 0; slot < renderer.sharedMaterials.Length; slot++)
                {
                    slots.Add(renderer);
                    indices.Add(slot);
                }
            }
            slotRenderers = slots.ToArray();
            materialSlots = indices.ToArray();
            originals = new MaterialPropertyBlock[slotRenderers.Length]; working = new MaterialPropertyBlock[slotRenderers.Length];
            colors = new Color[slotRenderers.Length]; properties = new int[slotRenderers.Length];
            for (int i = 0; i < slotRenderers.Length; i++)
            {
                if (slotRenderers[i] == null || slotRenderers[i].sharedMaterials[materialSlots[i]] == null) continue;
                var material = slotRenderers[i].sharedMaterials[materialSlots[i]];
                int property = material.HasProperty(BaseColor) ? BaseColor : ColorProperty;
                if (!material.HasProperty(property)) continue;
                properties[i] = property; colors[i] = material.GetColor(property);
                originals[i] = new MaterialPropertyBlock(); working[i] = new MaterialPropertyBlock();
                slotRenderers[i].GetPropertyBlock(originals[i], materialSlots[i]);
            }
        }
        private void LateUpdate()
        {
            if (session.IsPaused) return;
            float strength = session.IsRunning && guidance.isActiveAndEnabled && guidance.Target == transform
                ? guidance.LocalVisualStrength * comfort.VisualScale : 0;
            if (strength <= 0) { Restore(); return; }
            AppliedStrength = strength;
            var profile = guidance.Profile;
            float amount = strength <= profile.subtleVisualStrength
                ? profile.subtleLighten * strength / Mathf.Max(.01f, profile.subtleVisualStrength)
                : Mathf.Lerp(profile.subtleLighten, profile.strongLighten,
                    Mathf.InverseLerp(profile.subtleVisualStrength, profile.strongVisualStrength, strength));
            for (int i = 0; i < slotRenderers.Length; i++)
            {
                if (working[i] == null || slotRenderers[i] == null) continue;
                slotRenderers[i].GetPropertyBlock(working[i], materialSlots[i]);
                working[i].SetColor(properties[i], Color.Lerp(colors[i], Color.white, amount));
                slotRenderers[i].SetPropertyBlock(working[i], materialSlots[i]);
            }
            applied = true;
        }
        private void Restore()
        {
            AppliedStrength = 0;
            if (!applied) return;
            for (int i = 0; i < slotRenderers.Length; i++)
                if (slotRenderers[i] != null && originals[i] != null) slotRenderers[i].SetPropertyBlock(originals[i], materialSlots[i]);
            applied = false;
        }
        private void OnDisable() => Restore();
    }
}

