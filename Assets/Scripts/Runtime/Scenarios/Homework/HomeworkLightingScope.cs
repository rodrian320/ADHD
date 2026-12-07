using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ClassroomPrototype
{
    // Bedroom lighting is active only while the memory environment is visible.
    public sealed class HomeworkLightingScope : MonoBehaviour
    {
        [SerializeField] private Light classroomSun;
        [SerializeField] private Light bedroomSun;
        [SerializeField] private ScriptableRendererFeature[] effectsToSuspend;
        [SerializeField] private Color nightAmbient = new Color(.12f, .15f, .22f);
        private bool[] previousEffects;
        private AmbientMode previousAmbientMode;
        private Color previousAmbientSky, previousAmbientEquator, previousAmbientGround;
        private float previousReflectionIntensity;
        private Light previousSun;
        private bool previousEnabled;
        private bool applied;

        private void OnEnable()
        {
            if (!Application.isPlaying || classroomSun == null || bedroomSun == null)
                return;
            previousSun = RenderSettings.sun;
            previousEnabled = classroomSun.enabled;
            classroomSun.enabled = false;
            RenderSettings.sun = bedroomSun;
            previousAmbientMode = RenderSettings.ambientMode;
            previousAmbientSky = RenderSettings.ambientSkyColor;
            previousAmbientEquator = RenderSettings.ambientEquatorColor;
            previousAmbientGround = RenderSettings.ambientGroundColor;
            previousReflectionIntensity = RenderSettings.reflectionIntensity;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = nightAmbient;
            RenderSettings.reflectionIntensity = .25f;
            previousEffects = new bool[effectsToSuspend.Length];
            for (int i = 0; i < effectsToSuspend.Length; i++)
            {
                if (effectsToSuspend[i] == null)
                    continue;
                previousEffects[i] = effectsToSuspend[i].isActive;
                effectsToSuspend[i].SetActive(false);
            }
            applied = true;
        }

        private void OnDisable()
        {
            if (!applied)
                return;
            if (classroomSun != null)
                classroomSun.enabled = previousEnabled;
            RenderSettings.sun = previousSun;
            RenderSettings.ambientMode = previousAmbientMode;
            RenderSettings.ambientSkyColor = previousAmbientSky;
            RenderSettings.ambientEquatorColor = previousAmbientEquator;
            RenderSettings.ambientGroundColor = previousAmbientGround;
            RenderSettings.reflectionIntensity = previousReflectionIntensity;
            for (int i = 0; i < effectsToSuspend.Length; i++)
                if (effectsToSuspend[i] != null)
                    effectsToSuspend[i].SetActive(previousEffects[i]);
            applied = false;
        }
    }
}
