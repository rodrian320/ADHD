using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using TMPro;
using UnityEngine;

public sealed class AccessibilityAudioMeter : MonoBehaviour
{
    public volatile float Peak;
    private void OnAudioFilterRead(float[] data, int channels)
    {
        double energy = 0;
        foreach (float sample in data) energy += sample * sample;
        float rms = (float)Math.Sqrt(energy / Math.Max(1, data.Length));
        if (rms > Peak) Peak = rms;
    }
}

public static class VerifyAccessibilitySettings
{
    private const string Output = "Builds/Verification/AccessibilitySettings";
    private static T Field<T>(object target, string name) => (T)target.GetType()
        .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    private static void Check(bool value, string reason)
    {
        if (!value) throw new InvalidOperationException(reason);
    }
    private static void Click(UnityEngine.UI.Button button, int times = 1)
    {
        Check(button != null, "Missing settings button.");
        for (int i = 0; i < times; i++) button.onClick.Invoke();
    }
    private static async Task<float> Measure(AccessibilityAudioMeter meter)
    {
        await Task.Delay(850);
        meter.Peak = 0;
        await Task.Delay(200);
        return meter.Peak;
    }

    public static async Task<object> Run()
    {
        Check(Application.isPlaying, "Enter Play first.");
        Directory.CreateDirectory(Output);
        var menus = UnityEngine.Object.FindFirstObjectByType<ExperienceMenuController>();
        var comfort = UnityEngine.Object.FindFirstObjectByType<ExperienceComfortController>();
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var conversation = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        int originalSize = comfort.SubtitleSize;
        float originalDialogue = comfort.DialogueVolume, originalEffects = comfort.EffectsVolume;
        bool originalVisuals = comfort.ReducedVisuals, originalAudio = comfort.ReducedAudio;
        var originalHand = comfort.PreferredHand;
        var increases = Field<UnityEngine.UI.Button[]>(menus, "increaseButtons");
        var decreases = Field<UnityEngine.UI.Button[]>(menus, "decreaseButtons");
        int volumeClicks = Mathf.CeilToInt(1 / comfort.Profile.volumeStep) + 1;
        var voice = Field<AudioSource>(conversation, "teacherVoice");
        var effect = Field<AttentionDistraction[]>(director, "distractions")[1].sound;
        var oldVoiceClip = voice.clip; var oldEffectClip = effect.clip;
        bool oldVoiceLoop = voice.loop, oldEffectLoop = effect.loop;
        float oldVoiceVolume = voice.volume, oldEffectVolume = effect.volume;
        AccessibilityAudioMeter voiceMeter = null, effectMeter = null;
        AudioClip tone = null;
        int resets = 0;
        Action onReset = () => resets++;
        try
        {
            flow.RestartExperience();
            menus.OpenSettings();
            Check(menus.IsOpen, "Settings menu did not open.");
            var texts = Field<TMP_Text[]>(comfort, "subtitles");
            Click(decreases[0], comfort.Profile.subtitleSizeScales.Length);
            await Task.Delay(120);
            float[] small = texts.Select(text => text.fontSize).ToArray();
            Click(increases[0], comfort.Profile.subtitleSizeScales.Length);
            await Task.Delay(120);
            float ratio = comfort.Profile.subtitleSizeScales.Last() / comfort.Profile.subtitleSizeScales.First();
            for (int i = 0; i < texts.Length; i++)
            {
                Check(!texts[i].enableAutoSizing, "Auto-sizing overrides the chosen subtitle size: " + texts[i].name);
                Check(Mathf.Abs(texts[i].fontSize - small[i] * ratio) < .05f, "Subtitle scale mismatch: " + texts[i].name);
            }
            Check(texts.Contains(Field<TMP_Text>(conversation, "heading")), "Conversation speaker name is omitted from font settings.");
            Check(texts.Any(text => text.name == "SourceLabel"), "Thought label is omitted from font settings.");

            var overlays = Field<UnityEngine.UI.Image[]>(comfort, "visualOverlays");
            if (comfort.ReducedVisuals) Click(Field<UnityEngine.UI.Button>(menus, "visualsButton"));
            await Task.Delay(80);
            float[] normalAlpha = overlays.Select(image => image.color.a).ToArray();
            Click(Field<UnityEngine.UI.Button>(menus, "visualsButton"));
            await Task.Delay(80);
            Check(overlays.Select((image, i) => Mathf.Abs(image.color.a - normalAlpha[i] * comfort.Profile.reducedVisualScale) < .001f).All(value => value),
                "Reduced visuals did not change the dimming overlays.");
            Check(comfort.VisualScale < 1, "Reduced visual scale is not lower.");

            var hand = Field<UnityEngine.UI.Button>(menus, "handButton");
            while (comfort.PreferredHand != PreferredController.Either) Click(hand);
            Click(hand);
            Check(comfort.IsPreferredHand(true) && !comfort.IsPreferredHand(false), "Left hand preference.");
            Click(hand);
            Check(comfort.IsPreferredHand(false) && !comfort.IsPreferredHand(true), "Right hand preference.");
            Click(hand);
            Check(comfort.IsPreferredHand(true) && comfort.IsPreferredHand(false), "Either hand preference.");
            Check(UnityEngine.Object.FindObjectsByType<QuestUIPointer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .All(pointer => Field<ExperienceComfortController>(pointer, "comfort") == comfort), "A hand pointer is missing its comfort settings reference.");
            mode.Recentered += onReset;
            Click(Field<UnityEngine.UI.Button>(menus, "resetButton"));
            Check(!Field<UnityEngine.UI.Button>(menus, "resetButton").gameObject.activeSelf && resets == 0,
                "Accessibility settings still expose reset view.");
            Click(Field<UnityEngine.UI.Button>(menus, "practiceButton"));
            Check(menus.HasPracticed && Field<TMP_Text>(menus, "instruction").text == comfort.Profile.practiceComplete,
                "Selection practice has no visible feedback in Settings.");

            // A quiet test tone checks the actual DSP chain, with the original clips restored below.
            tone = AudioClip.Create("Accessibility verification tone", 48000, 1, 48000, false);
            var samples = new float[48000];
            for (int i = 0; i < samples.Length; i++) samples[i] = .02f * Mathf.Sin(2 * Mathf.PI * 440 * i / 48000f);
            tone.SetData(samples, 0);
            voiceMeter = voice.gameObject.AddComponent<AccessibilityAudioMeter>();
            effectMeter = effect.gameObject.AddComponent<AccessibilityAudioMeter>();
            voice.clip = effect.clip = tone;
            voice.loop = effect.loop = true;
            voice.volume = effect.volume = .05f;
            Click(increases[1], volumeClicks); Click(increases[2], volumeClicks);
            if (comfort.ReducedAudio) Click(Field<UnityEngine.UI.Button>(menus, "audioButton"));
            voice.Play(); effect.Play();
            float voiceFull = await Measure(voiceMeter);
            float effectFull = await Measure(effectMeter);
            Check(voiceFull > .00001f && effectFull > .00001f, "Audio DSP meter did not receive the test tone.");

            Click(decreases[1], volumeClicks);
            float voiceMuted = await Measure(voiceMeter);
            Check(voiceMuted < .000001f && await Measure(effectMeter) > effectFull * .8f, "Dialogue mute affects the wrong audio group.");
            Click(decreases[2], volumeClicks); Click(increases[1], volumeClicks);
            float effectsMuted = await Measure(effectMeter);
            Check(effectsMuted < .000001f && await Measure(voiceMeter) > voiceFull * .8f, "Effects mute affects the wrong audio group.");
            Click(increases[2], volumeClicks);
            Click(Field<UnityEngine.UI.Button>(menus, "audioButton"));
            float reducedEffect = await Measure(effectMeter);
            float reducedVoice = await Measure(voiceMeter);
            Check(reducedEffect < effectFull * .6f && reducedVoice > voiceFull * .8f, "Reduced audio does not reduce effects independently of dialogue.");
            var cue = director.GetComponent<AttentionCueController>();
            Check(cue.Profile.reducedBackgroundSpeechGain < 1, "Reduced overlapping-speech mix is missing.");

            var result = new {
                status = "PASS", textTargets = texts.Length,
                subtitleSizeViaButtons = true, actualDspVolumeControls = true,
                reducedAudio = true, reducedVisuals = true, preferredHands = true,
                seatedReset = true, practiceFeedback = true,
                audio = new { voiceFull, effectFull, voiceMuted, effectsMuted, reducedEffect, reducedVoice }
            };
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(result, Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText(Output + "/Functional.json", json);
            return json;
        }
        finally
        {
            mode.Recentered -= onReset;
            voice.Stop(); effect.Stop();
            voice.clip = oldVoiceClip; effect.clip = oldEffectClip;
            voice.loop = oldVoiceLoop; effect.loop = oldEffectLoop;
            voice.volume = oldVoiceVolume; effect.volume = oldEffectVolume;
            if (voiceMeter != null) UnityEngine.Object.Destroy(voiceMeter);
            if (effectMeter != null) UnityEngine.Object.Destroy(effectMeter);
            if (tone != null) UnityEngine.Object.Destroy(tone);
            comfort.ChangeSubtitleSize(originalSize - comfort.SubtitleSize);
            comfort.ChangeDialogueVolume(Mathf.RoundToInt((originalDialogue - comfort.DialogueVolume) / comfort.Profile.volumeStep));
            comfort.ChangeEffectsVolume(Mathf.RoundToInt((originalEffects - comfort.EffectsVolume) / comfort.Profile.volumeStep));
            if (comfort.ReducedAudio != originalAudio) comfort.ToggleAudio();
            if (comfort.ReducedVisuals != originalVisuals) comfort.ToggleVisuals();
            while (comfort.PreferredHand != originalHand) comfort.ChangeHand();
            menus.Close();
            flow.RestartExperience();
        }
    }
}
