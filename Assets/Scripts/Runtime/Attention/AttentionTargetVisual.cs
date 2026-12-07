using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ClassroomPrototype
{
    // Separate outline renderers preserve the original character/prop materials.
    [DefaultExecutionOrder(220), DisallowMultipleComponent]
    public sealed class AttentionTargetVisual : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;
        [SerializeField] private AttentionCueController guidance;
        [SerializeField] private ExperienceComfortController comfort;
        [SerializeField] private Renderer[] renderers = Array.Empty<Renderer>();
        [SerializeField] private Material outlineMaterial;
        [SerializeField] private Material silhouetteMaterial;
        private readonly List<Renderer> outlines = new List<Renderer>();
        private readonly List<Renderer> sources = new List<Renderer>();
        private const int GlowLayers = 8;
        private MaterialPropertyBlock block;
        public float AppliedStrength
        {
            get; private set;
        }

        private void CreateOutlines()
        {
            if (outlineMaterial == null || silhouetteMaterial == null)
                return;
            block = new MaterialPropertyBlock();
            foreach (var source in renderers)
            {
                if (source == null)
                    continue;
                Mesh mesh = source is SkinnedMeshRenderer skin ? skin.sharedMesh : source.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh == null)
                    continue;
                // Overlapping translucent shells approximate a soft halo without a full-screen blur in XR.
                for (int layer = 0; layer <= GlowLayers; layer++)
                {
                    var root = new GameObject(layer == GlowLayers ? "Attention Silhouette Mask" : "Attention Outline");
                    root.layer = source.gameObject.layer;
                    root.transform.SetParent(source.transform, false);
                    Renderer outline;
                    if (source is SkinnedMeshRenderer skinned)
                    {
                        var copy = root.AddComponent<SkinnedMeshRenderer>();
                        copy.sharedMesh = mesh;
                        copy.bones = skinned.bones;
                        copy.rootBone = skinned.rootBone;
                        copy.quality = skinned.quality;
                        copy.localBounds = skinned.localBounds;
                        copy.updateWhenOffscreen = skinned.updateWhenOffscreen;
                        outline = copy;
                    }
                    else
                    {
                        root.AddComponent<MeshFilter>().sharedMesh = mesh;
                        outline = root.AddComponent<MeshRenderer>();
                    }
                    var materials = new Material[mesh.subMeshCount];
                    for (int i = 0; i < materials.Length; i++)
                        materials[i] = layer == GlowLayers ? silhouetteMaterial : outlineMaterial;
                    outline.sharedMaterials = materials;
                    outline.shadowCastingMode = ShadowCastingMode.Off;
                    outline.receiveShadows = false;
                    outline.lightProbeUsage = LightProbeUsage.Off;
                    outline.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    outline.enabled = false;
                    outlines.Add(outline);
                    sources.Add(source);
                }
            }
        }

        private void LateUpdate()
        {
            float strength = session != null && guidance != null && guidance.IsPresenting && !session.IsPaused &&
                guidance.isActiveAndEnabled && guidance.Target == transform
                ? guidance.LocalVisualStrength * (comfort != null ? comfort.VisualScale : 1) : 0;
            AppliedStrength = strength;
            if (strength > 0 && block == null)
                CreateOutlines();
            if (block == null)
                return;
            // Gentle 1.8-second pulse rather than abrupt on/off flashes.
            float pulse = .65f + .35f * (.5f + .5f * Mathf.Sin(guidance.Elapsed * Mathf.PI * 2 / 1.8f));
            float expansion = .9f + .25f * (.5f + .5f * Mathf.Sin(guidance.Elapsed * Mathf.PI * 2 / 2.4f));
            for (int i = 0; i < outlines.Count; i++)
            {
                if (outlines[i] == null)
                    continue;
                outlines[i].enabled = strength > .001f && sources[i] != null && sources[i].enabled && sources[i].gameObject.activeInHierarchy;
                int layer = i % (GlowLayers + 1);
                float t = layer / (float)(GlowLayers - 1);
                float width = sources[i] != null ? Mathf.Clamp(sources[i].bounds.size.magnitude * .015f, .003f, .024f) : .018f;
                block.SetFloat("_Width", width * (layer == 0 ? .35f : Mathf.Lerp(.6f, 4f, t) * expansion));
                float opacity = layer == 0 ? .48f : .19f * Mathf.Exp(-2.2f * t * t);
                block.SetColor("_OutlineColor", new Color(.06f, .55f, 1.35f, Mathf.Clamp01(strength * 2.5f) * pulse * opacity));
                outlines[i].SetPropertyBlock(block);
                if (sources[i] is SkinnedMeshRenderer source && outlines[i] is SkinnedMeshRenderer copy)
                    for (int b = 0; b < source.sharedMesh.blendShapeCount; b++)
                        copy.SetBlendShapeWeight(b, source.GetBlendShapeWeight(b));
            }
        }
        private void OnDisable()
        {
            AppliedStrength = 0;
            foreach (var outline in outlines)
                if (outline != null)
                    Destroy(outline.gameObject);
            outlines.Clear();
            sources.Clear();
            block = null;
        }
    }
}
