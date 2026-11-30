using UnityEngine;

namespace ClassroomPrototype
{
    // Shared by world labels, conversations and distraction subtitles.
    public static class SpeakerNameColors
    {
        public static Color For(string speaker)
        {
            switch ((speaker ?? string.Empty).Trim().ToUpperInvariant())
            {
                case "AARON": return new Color32(112, 211, 255, 255);
                case "TEACHER": return new Color32(255, 219, 128, 255);
                case "STUDENT 1": return new Color32(255, 157, 166, 255);
                case "STUDENT 2": return new Color32(201, 171, 255, 255);
                case "STUDENT 3": return new Color32(139, 235, 183, 255);
                default: return Color.white;
            }
        }
    }
}
