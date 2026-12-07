using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ClassroomPrototype
{
    // Reuses URP's RenderGraph/XR-compatible fullscreen pass and color-copy handling.
    public sealed class ClassroomComicFeature : FullScreenPassRendererFeature
    {
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            // The Link stereo color-copy path can return black while depth remains valid,
            // leaving only the comic edge lines. Keep the XR scene's original color pass.
            // This does not affect object-local attention outlines or the tracked camera pose.
            if (renderingData.cameraData.xr.enabled || renderingData.cameraData.camera.stereoEnabled)
                return;
            var look = ClassroomComicLook.Active;
            if (look == null || !look.isActiveAndEnabled || look.style == ClassroomComicLook.LookStyle.Original || passMaterial == null)
                return;
            float strength = look.strength;
            if (strength <= 0)
                return;
            passMaterial.SetFloat("_Strength", strength);
            passMaterial.SetFloat("_InkStrength", look.inkStrength);
            passMaterial.SetFloat("_LineWidth", look.lineWidth);
            passMaterial.SetFloat("_ShadingBands", look.shadingBands);
            passMaterial.SetFloat("_Saturation", look.saturation);
            passMaterial.SetFloat("_Warmth", look.warmth);
            base.AddRenderPasses(renderer, ref renderingData);
        }
    }
}
