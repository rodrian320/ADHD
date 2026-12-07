using UnityEngine;

namespace ClassroomPrototype
{
    [CreateAssetMenu(menuName = "Open Tabs/Attention cue levels")]
    public sealed class AttentionCueProfile : ScriptableObject
    {
        [Min(0)] public float visualDelay = 2, strongerDelay = 4.5f, returnPromptDelay = 3;
        [Range(1, 40)] public float acquiredAngle = 18;
        [Min(.05f)] public float acquiredSeconds = .4f, fadeSeconds = .45f;
        [Range(0, 1)] public float subtleVisualStrength = .35f, strongVisualStrength = .8f;
        [Range(0, 1)] public float naturalAudioGain = .7f, strongerAudioGain = 1, noticedAudioGain = .45f;
        [Header("Speech clarity and single phone notification")]
        [Range(0, 1)] public float noticedSpeechAudioGain = 1;
        [Range(10, 22000)] public float unattendedSpeechCutoff = 2400, attendedSpeechCutoff = 18000;
        [Min(.05f)] public float phoneScreenSeconds = 1.2f;
        [Range(.1f, 1)] public float reducedBackgroundSpeechGain = .65f;
        public string returnPrompt;
        [Header("Local visual response")]
        [Range(0, .5f)] public float subtleLighten = .12f, strongLighten = .25f;
        public bool peripheralCuesEnabled = true;
        [Range(0, 1)] public float peripheralStrengthScale = .3f;
        [Header("Mix relative to participant volume preferences")]
        [Range(.1f, 1)] public float minimumTeacherGain = .85f;
        [Range(.1f, 1)] public float teacherGainWithDistraction = .9f, teacherGainWithThought = .85f;
        [Range(0, 1)] public float maximumStimulusGain = .65f, thoughtVoiceGain = .85f;
        [Header("Return to teacher")]
        public bool returnAfterDistraction = true;
        [Min(0)] public float minimumReturnSeconds = .75f;
        [Min(.1f)] public float maximumReturnSeconds = 6;
        [HideInInspector] public int mechanicsRevision;
    }
}
