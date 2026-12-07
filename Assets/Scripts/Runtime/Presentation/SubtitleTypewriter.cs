using System;
using TMPro;
using UnityEngine;

namespace ClassroomPrototype
{
    // Reveal the already laid-out text: line breaks and panel size stay stable.
    [Serializable]
    public sealed class SubtitleTypewriter
    {
        public bool enabled = true;
        [Min(1)] public float charactersPerSecond = 55;
        [Range(.1f, .9f)] public float maximumRevealFraction = .5f;
        [Min(0)] public float fullTextHoldSeconds = .75f;
        [Min(0)] public float shortCaptionSeconds = 3;
        [Min(0)] public float shortCaptionRevealSeconds = .3f;
        [SerializeField] private ExperienceComfortController comfort;
        [NonSerialized] private TMP_Text cachedTarget;
        [NonSerialized] private string cachedText;
        [NonSerialized] private int characterCount;

        public void Apply(TMP_Text target, float elapsed, float availableSeconds)
        {
            if (target == null)
                return;
            if (!enabled || !Application.isPlaying || (comfort != null && comfort.InstantSubtitles))
            {
                target.maxVisibleCharacters = int.MaxValue;
                return;
            }
            if (target != cachedTarget || target.text != cachedText)
            {
                cachedTarget = target;
                cachedText = target.text;
                target.maxVisibleCharacters = int.MaxValue;
                target.ForceMeshUpdate(true);
                characterCount = target.textInfo.characterCount;
            }
            float window = Mathf.Min(Mathf.Max(0, availableSeconds) * maximumRevealFraction,
                Mathf.Max(0, availableSeconds - fullTextHoldSeconds));
            float duration = Mathf.Min(characterCount / Mathf.Max(1, charactersPerSecond), window);
            if (availableSeconds <= shortCaptionSeconds)
                duration = Mathf.Min(duration, Mathf.Max(0, shortCaptionRevealSeconds));
            target.maxVisibleCharacters = duration <= 0 || elapsed >= duration ? int.MaxValue :
                Mathf.Clamp(Mathf.FloorToInt(characterCount * Mathf.Max(0, elapsed) / duration), 0, characterCount);
        }
    }
}
