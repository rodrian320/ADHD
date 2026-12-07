using System;
using System.Linq;
using TMPro;
using UnityEngine;

namespace ClassroomPrototype
{
    // Participant preferences stay independent of the story's authored audio mix.
    [DefaultExecutionOrder(-300), DisallowMultipleComponent]
    public sealed class ExperienceComfortController : MonoBehaviour
    {
        [SerializeField] private ExperienceComfortProfile profile;
        [SerializeField] private TMP_Text[] subtitles;
        [SerializeField] private UnityEngine.UI.Image[] visualOverlays = Array.Empty<UnityEngine.UI.Image>();
        private float[] baseFontSizes, appliedFontSizes;
        private bool[] originalAutoSizing;
        private float[] overlayAlphas;
        public ExperienceComfortProfile Profile => profile;
        public int SubtitleSize
        {
            get; private set;
        }
        public float DialogueVolume
        {
            get; private set;
        }
        public float EffectsVolume
        {
            get; private set;
        }
        public bool ReducedVisuals
        {
            get; private set;
        }
        public bool ReducedAudio
        {
            get; private set;
        }
        public bool InstantSubtitles
        {
            get; private set;
        }
        public PreferredController PreferredHand
        {
            get; private set;
        }
        public float VisualScale => ReducedVisuals ? profile.reducedVisualScale : 1;
        public event Action Changed;

        private void Awake()
        {
            SubtitleSize = profile.defaultSubtitleSize;
            DialogueVolume = profile.defaultDialogueVolume;
            EffectsVolume = profile.defaultEffectsVolume;
            // Include speaker names and thought labels beside each configured reading text.
            subtitles = subtitles.Where(text => text != null)
                .SelectMany(text => text.transform.parent == null ? new[] { text } :
                    text.transform.parent.GetComponentsInChildren<TMP_Text>(true)
                        .Where(sibling => sibling.transform.parent == text.transform.parent))
                .Distinct().ToArray();
            baseFontSizes = new float[subtitles.Length];
            appliedFontSizes = new float[subtitles.Length];
            originalAutoSizing = new bool[subtitles.Length];
            for (int i = 0; i < subtitles.Length; i++)
            {
                baseFontSizes[i] = subtitles[i].fontSize;
                originalAutoSizing[i] = subtitles[i].enableAutoSizing;
                subtitles[i].enableAutoSizing = false;
            }
            overlayAlphas = new float[visualOverlays.Length];
            for (int i = 0; i < visualOverlays.Length; i++)
                overlayAlphas[i] = visualOverlays[i].color.a;
        }
        private void LateUpdate()
        {
            float scale = profile.subtitleSizeScales[SubtitleSize];
            for (int i = 0; i < subtitles.Length; i++)
            {
                var text = subtitles[i];
                text.enableAutoSizing = false;
                if (!Mathf.Approximately(text.fontSize, appliedFontSizes[i]))
                    baseFontSizes[i] = text.fontSize;
                appliedFontSizes[i] = baseFontSizes[i] * scale;
                text.fontSize = appliedFontSizes[i];
            }
            for (int i = 0; i < visualOverlays.Length; i++)
            {
                var color = visualOverlays[i].color;
                color.a = overlayAlphas[i] * VisualScale;
                visualOverlays[i].color = color;
            }
        }
        public float AudioGain(ExperienceAudioKind kind) => kind == ExperienceAudioKind.Dialogue ? DialogueVolume : EffectsVolume * (ReducedAudio ? profile.reducedEffectVolume : 1);
        private void OnDisable()
        {
            if (baseFontSizes == null)
                return;
            for (int i = 0; i < subtitles.Length; i++)
                if (subtitles[i] != null)
                {
                    if (Mathf.Approximately(subtitles[i].fontSize, appliedFontSizes[i]))
                        subtitles[i].fontSize = baseFontSizes[i];
                    subtitles[i].enableAutoSizing = originalAutoSizing[i];
                }
            for (int i = 0; i < visualOverlays.Length; i++)
                if (visualOverlays[i] != null)
                {
                    var color = visualOverlays[i].color;
                    color.a = overlayAlphas[i];
                    visualOverlays[i].color = color;
                }
        }
        public void ChangeSubtitleSize(int direction)
        {
            SubtitleSize = Mathf.Clamp(SubtitleSize + direction, 0, profile.subtitleSizeScales.Length - 1);
            Changed?.Invoke();
        }
        public void ChangeDialogueVolume(int direction)
        {
            DialogueVolume = Mathf.Clamp01(DialogueVolume + direction * profile.volumeStep);
            Changed?.Invoke();
        }
        public void ChangeEffectsVolume(int direction)
        {
            EffectsVolume = Mathf.Clamp01(EffectsVolume + direction * profile.volumeStep);
            Changed?.Invoke();
        }
        public void ToggleVisuals()
        {
            ReducedVisuals = !ReducedVisuals;
            Changed?.Invoke();
        }
        public void ToggleAudio()
        {
            ReducedAudio = !ReducedAudio;
            Changed?.Invoke();
        }
        public void ToggleInstantSubtitles()
        {
            InstantSubtitles = !InstantSubtitles;
            Changed?.Invoke();
        }
        public void ChangeHand()
        {
            PreferredHand = (PreferredController)(((int)PreferredHand + 1) % Enum.GetValues(typeof(PreferredController)).Length);
            Changed?.Invoke();
        }
        public bool IsPreferredHand(bool left) => PreferredHand == PreferredController.Either || (left ? PreferredHand == PreferredController.Left : PreferredHand == PreferredController.Right);
    }
}
