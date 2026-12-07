using System;
using TMPro;
using UnityEngine;

namespace ClassroomPrototype
{
    public enum PreferredController
    {
        Either, Left, Right
    }
    public enum ExperienceAudioKind
    {
        Dialogue, Effect
    }

    [CreateAssetMenu(menuName = "Open Tabs/Comfort and menu content")]
    public sealed class ExperienceComfortProfile : ScriptableObject
    {
        public string title, setupTitle, settingsTitle, instructions, practicePrompt, practiceComplete;
        public string subtitleLabel, dialogueLabel, effectsLabel, visualLabel, audioLabel, handLabel;
        public string instantSubtitlesLabel = "Instant subtitles";
        public string settingsAction, exitAction, restartSceneAction, resetAction, practiceAction, beginAction, backAction;
        public string enabledLabel, disabledLabel, leftLabel, rightLabel, eitherLabel;
        public string[] subtitleSizeNames;
        public float[] subtitleSizeScales;
        [Range(0, 1)] public float defaultDialogueVolume = 1, defaultEffectsVolume = 1;
        public int defaultSubtitleSize = 1;
        [Range(.01f, 1)] public float volumeStep = .1f;
        [Range(0, 1)] public float reducedVisualScale = .35f, reducedEffectVolume = .45f;
        [Min(.01f)] public float reducedAudioFadeRate = 1;
        [Min(.01f)] public float audioGainFadeSeconds = .15f;
        [Min(1)] public float preferredPointerScale = 1.2f;
    }
}
