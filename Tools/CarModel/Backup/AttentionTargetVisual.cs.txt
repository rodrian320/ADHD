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
        private bool applied;
        public float AppliedStrength { get; private set; }

        private void Awake()
        {
            originals = new MaterialPropertyBlock[renderers.Length]; working = new MaterialPropertyBlock[renderers.Length];
            colors = new Color[renderers.Length]; properties = new int[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || renderers[i].sharedMaterial == null) continue;
                var material = renderers[i].sharedMaterial;
                int property = material.HasProperty(BaseColor) ? BaseColor : ColorProperty;
                if (!material.HasProperty(property)) continue;
                properties[i] = property; colors[i] = material.GetColor(property);
                originals[i] = new MaterialPropertyBlock(); working[i] = new MaterialPropertyBlock();
                renderers[i].GetPropertyBlock(originals[i]);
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
            for (int i = 0; i < renderers.Length; i++)
            {
                if (working[i] == null || renderers[i] == null) continue;
                renderers[i].GetPropertyBlock(working[i]);
                working[i].SetColor(properties[i], Color.Lerp(colors[i], Color.white, amount));
                renderers[i].SetPropertyBlock(working[i]);
            }
            applied = true;
        }
        private void Restore()
        {
            AppliedStrength = 0;
            if (!applied) return;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null && originals[i] != null) renderers[i].SetPropertyBlock(originals[i]);
            applied = false;
        }
        private void OnDisable() => Restore();
    }
}
