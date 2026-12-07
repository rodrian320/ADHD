using System.Collections.Generic;
using UnityEngine;
using TMPro;
namespace ClassroomPrototype
{
    [DisallowMultipleComponent]
    public sealed class AaronSeatedFade : MonoBehaviour
    {
        [SerializeField] private Material fadeTemplate;
        [SerializeField] private TMP_Text nameLabel;
        private SkinnedMeshRenderer[] renderers;
        private Material[][] originals;
        private readonly Dictionary<Material, Material> fades = new Dictionary<Material, Material>();
        private float labelAlpha;
        [System.NonSerialized] private bool active, assigned;
        public float Opacity { get; private set; } = 1;
        public void Begin()
        {
            Restore();
            renderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            originals = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
                originals[i] = renderers[i].sharedMaterials;
            labelAlpha = nameLabel != null ? nameLabel.alpha : 1;
            active = true;
            assigned = false;
            Opacity = 1;
        }
        public void Sample(float elapsed, float duration)
        {
            if (!active)
                return;
            Opacity = 1 - Mathf.SmoothStep(0, 1, (elapsed - .4f) / Mathf.Max(.1f, duration - .4f));
            if (Opacity < 1 && !assigned)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    var materials = new Material[originals[i].Length];
                    for (int j = 0; j < materials.Length; j++)
                    {
                        var source = originals[i][j];
                        if (!fades.TryGetValue(source, out var fade))
                        {
                            fade = new Material(fadeTemplate) { name = source.name + " Seated Fade" };
                            string map = source.HasProperty("_BASE_COLOR_MAP") ? "_BASE_COLOR_MAP" : "_BaseMap";
                            string color = source.HasProperty("_BASE_COLOR") ? "_BASE_COLOR" : "_BaseColor";
                            if (source.HasProperty(map))
                            {
                                fade.SetTexture("_BaseMap", source.GetTexture(map));
                                fade.SetTextureScale("_BaseMap", source.GetTextureScale(map));
                                fade.SetTextureOffset("_BaseMap", source.GetTextureOffset(map));
                            }
                            fade.SetColor("_BaseColor", source.HasProperty(color) ? source.GetColor(color) : Color.white);
                            // Keep authored surface detail; opacity changes coverage, never RGB tint.
                            if (source.HasProperty("_SPECULAR_ROUGHNESS_MAP") && source.GetTexture("_SPECULAR_ROUGHNESS_MAP") != null)
                            {
                                fade.SetTexture("_RoughnessMap", source.GetTexture("_SPECULAR_ROUGHNESS_MAP"));
                                fade.SetFloat("_UseRoughnessMap", 1);
                            }
                            fades.Add(source, fade);
                        }
                        materials[j] = fade;
                    }
                    renderers[i].sharedMaterials = materials;
                }
                assigned = true;
            }
            foreach (var pair in fades)
            {
                var c = pair.Value.GetColor("_BaseColor");
                c.a = Opacity;
                pair.Value.SetColor("_BaseColor", c);
            }
            if (nameLabel != null)
                nameLabel.alpha = labelAlpha * Opacity;
        }
        public void Restore()
        {
            if (!active)
                return;
            if (renderers != null && originals != null)
                for (int i = 0; i < renderers.Length && i < originals.Length; i++)
                    if (renderers[i] != null && originals[i] != null)
                        renderers[i].sharedMaterials = originals[i];
            if (nameLabel != null)
                nameLabel.alpha = labelAlpha;
            foreach (var m in fades.Values)
            {
                if (Application.isPlaying)
                    Destroy(m);
                else
                    DestroyImmediate(m);
            }
            fades.Clear();
            active = assigned = false;
            Opacity = 1;
        }
        private void OnDisable() => Restore();
    }
}
