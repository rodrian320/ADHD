using System;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

namespace ClassroomPrototype
{
    [DisallowMultipleComponent]
    public sealed class InnerThoughtPresentation : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;
        [SerializeField] private CanvasGroup card;
        [SerializeField] private TMP_Text body;
        [SerializeField, Min(0.05f)] private float fadeSeconds = 0.2f;
        [SerializeField, Min(0)] private float holdAfterSpeech = 1f;
        [SerializeField, Min(16)] private int maximumPhraseCharacters = 90;

        [SerializeField] private SubtitleTypewriter typewriter = new SubtitleTypewriter();

        private string[] sentences = Array.Empty<string>();
        private float[] starts = Array.Empty<float>();
        private AudioSource voice;
        private float elapsed, duration, voicePitch = 1;
        public bool IsVisible
        {
            get; private set;
        }
        public int SentenceIndex { get; private set; } = -1;

        private void Awake() => Hide();

        public bool ValidateText(string text, out string reason)
        {
            reason = string.Empty;
            if (string.IsNullOrWhiteSpace(text))
                return true;
            var phrases = text.Contains("\n") ? text.Split('\n') : Regex.Split(text, @"(?<=[.!?。！？])\s*");
            foreach (var phrase in phrases)
            {
                if (phrase.Trim().Length <= maximumPhraseCharacters && Regex.Matches(phrase, @"[.!?。！？]+").Count <= 2)
                    continue;
                reason = "Split the thought into shorter phrases, each with at most two sentences and " + maximumPhraseCharacters + " characters.";
                return false;
            }
            return true;
        }

        public void Show(string text, AudioSource source, float[] sentenceStarts, float availableSeconds)
        {
            Hide();
            if (string.IsNullOrWhiteSpace(text) || card == null || body == null)
                return;

            // Explicit newlines let the author keep abbreviations or punctuation within a phrase.
            sentences = (text.Contains("\n") ? text.Split('\n') : Regex.Split(text, @"(?<=[.!?。！？])\s*"))
                .Select(s => s.Trim()).Where(s => s.Length > 0).ToArray();
            if (sentences.Length == 0)
                return;
            voice = source;
            voicePitch = source != null ? Mathf.Max(0.01f, Mathf.Abs(source.pitch)) : 1;
            float speechSeconds = source != null && source.clip != null
                ? source.clip.length / voicePitch : Mathf.Max(2, availableSeconds - holdAfterSpeech - fadeSeconds);
            duration = Mathf.Min(Mathf.Max(0.1f, availableSeconds), speechSeconds + holdAfterSpeech + fadeSeconds);
            starts = new float[sentences.Length];
            bool valid = sentenceStarts != null && sentenceStarts.Length == sentences.Length &&
                Mathf.Approximately(sentenceStarts[0], 0);
            for (int i = 0; valid && i < sentenceStarts.Length; i++)
                valid = !float.IsNaN(sentenceStarts[i]) && !float.IsInfinity(sentenceStarts[i]) &&
                    sentenceStarts[i] >= 0 && sentenceStarts[i] < Mathf.Min(speechSeconds, duration) &&
                    (i == 0 || sentenceStarts[i] > sentenceStarts[i - 1]);
            if (valid)
                Array.Copy(sentenceStarts, starts, starts.Length);
            else
            {
                float totalWeight = sentences.Sum(s => Mathf.Max(1, s.Length));
                float accumulated = 0;
                float window = Mathf.Min(speechSeconds, duration * 0.85f);
                for (int i = 0; i < sentences.Length; i++)
                {
                    starts[i] = window * accumulated / totalWeight;
                    accumulated += Mathf.Max(1, sentences[i].Length);
                }
            }
            IsVisible = true;
            SentenceIndex = 0;
            body.text = sentences[0];
            body.alpha = 1;
            card.alpha = 0;
            card.gameObject.SetActive(true);
            typewriter.Apply(body, 0, starts.Length > 1 ? starts[1] : duration);
        }

        private void LateUpdate()
        {
            if (!IsVisible || session == null || !session.IsRunning)
                return;
            // Follow the recording while it plays; continue the short reading hold after it finishes.
            elapsed = voice != null && voice.isPlaying
                ? Mathf.Max(elapsed, voice.time / voicePitch)
                : elapsed + Time.unscaledDeltaTime;
            if (elapsed >= duration)
            {
                Hide();
                return;
            }
            int index = 0;
            while (index + 1 < starts.Length && elapsed >= starts[index + 1])
                index++;
            if (index != SentenceIndex)
            {
                SentenceIndex = index;
                body.text = sentences[index];
            }
            typewriter.Apply(body, elapsed - starts[index], (index + 1 < starts.Length ? starts[index + 1] : duration) - starts[index]);
            float fade = Mathf.Max(0.05f, fadeSeconds);
            card.alpha = Mathf.Min(Mathf.Clamp01(elapsed / fade), Mathf.Clamp01((duration - elapsed) / fade));
            float phraseIn = index == 0 ? 1 : Mathf.Clamp01((elapsed - starts[index]) / fade);
            float phraseOut = index + 1 < starts.Length ? Mathf.Clamp01((starts[index + 1] - elapsed) / fade) : 1;
            body.alpha = Mathf.Min(phraseIn, phraseOut);
        }

        public void Hide()
        {
            IsVisible = false;
            SentenceIndex = -1;
            elapsed = 0;
            voice = null;
            sentences = Array.Empty<string>();
            starts = Array.Empty<float>();
            if (body != null)
            {
                body.text = string.Empty;
                body.alpha = 1;
            }
            if (card != null)
            {
                card.alpha = 0;
                card.gameObject.SetActive(false);
            }
        }

        private void OnDisable() => Hide();
    }
}
