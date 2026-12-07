using UnityEngine;

namespace ClassroomPrototype
{
    // Per-source DSP gain preserves the director's spatial sound and ducking levels.
    [RequireComponent(typeof(AudioSource)), DisallowMultipleComponent]
    public sealed class ComfortAudioOutput : MonoBehaviour
    {
        [SerializeField] private ExperienceComfortController comfort;
        [SerializeField] private ExperienceAudioKind kind;
        [SerializeField] private AttentionCueController guidance;
        [SerializeField] private ClassroomMemoryTransition memoryBridge;
        [SerializeField] private AudioLowPassFilter attentionSpeechFilter;
        private AudioSource source;
        private volatile float targetGain = 1;
        private volatile float fadePerSample = 1;
        private float currentGain = 1;
        public float TargetGain => targetGain;
        public ExperienceAudioKind Kind => kind;
        private void OnEnable()
        {
            source = GetComponent<AudioSource>();
            UpdateGain();
            currentGain = targetGain;
        }
        private void Update() => UpdateGain();
        private void UpdateGain()
        {
            if (comfort == null)
                return;
            targetGain = comfort.AudioGain(kind);
            if (memoryBridge != null)
                targetGain *= memoryBridge.LectureGain;
            if (guidance != null)
                targetGain *= guidance.GainFor(source, comfort.ReducedAudio);
            if (attentionSpeechFilter != null && guidance != null)
            {
                float blend = 1 - Mathf.Exp(-Time.unscaledDeltaTime / Mathf.Max(.05f, guidance.Profile.fadeSeconds));
                attentionSpeechFilter.cutoffFrequency = Mathf.Lerp(attentionSpeechFilter.cutoffFrequency,
                    guidance.SpeechCutoffFor(source), blend);
            }
            float fadeRate = comfort.ReducedAudio ? comfort.Profile.reducedAudioFadeRate : 1 / Mathf.Max(.01f, comfort.Profile.audioGainFadeSeconds);
            fadePerSample = fadeRate / Mathf.Max(1, AudioSettings.outputSampleRate);
        }
        private void OnAudioFilterRead(float[] data, int channels)
        {
            float target = targetGain;
            for (int i = 0; i < data.Length; i += channels)
            {
                currentGain = target <= 0 ? 0 : Mathf.MoveTowards(currentGain, target, fadePerSample);
                for (int c = 0; c < channels; c++)
                    data[i + c] *= currentGain;
            }
        }
    }
}
