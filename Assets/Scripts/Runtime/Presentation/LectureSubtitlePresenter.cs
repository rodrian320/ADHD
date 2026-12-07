using TMPro;
using UnityEngine;

namespace ClassroomPrototype
{
    [DisallowMultipleComponent]
    public sealed class LectureSubtitlePresenter : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;
        [SerializeField] private AudioSource lecture;
        [SerializeField] private LectureSubtitleContent content;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text speaker, text;
        [SerializeField] private SubtitleTypewriter typewriter = new SubtitleTypewriter();
        public int SentenceIndex { get; private set; } = -1;
        public LectureSubtitleContent Content => content;
        private void LateUpdate()
        {
            int index = -1;
            if ((session.IsRunning || session.IsClassroomPreview) && !session.IsPaused && !session.IsTransitioning &&
                lecture.isPlaying && content != null && lecture.clip == content.clip)
            {
                float time = lecture.time;
                for (int i = 0; i < content.lines.Length; i++)
                    if (time >= content.lines[i].startSeconds && time < content.lines[i].endSeconds)
                    {
                        index = i;
                        break;
                    }
            }
            panel.SetActive(index >= 0);
            if (index == SentenceIndex)
            {
                if (index >= 0)
                    Reveal(index);
                return;
            }
            SentenceIndex = index;
            speaker.text = index >= 0 ? content.lines[index].speaker.ToUpperInvariant() : string.Empty;
            speaker.color = new Color32(142, 232, 207, 255);
            text.text = index >= 0 ? content.lines[index].text : string.Empty;
            if (index >= 0)
                Reveal(index);
        }
        private void Reveal(int index)
        {
            var line = content.lines[index];
            typewriter.Apply(text, lecture.time - line.startSeconds, line.endSeconds - line.startSeconds);
        }
        private void OnDisable()
        {
            if (panel != null)
                panel.SetActive(false);
            SentenceIndex = -1;
        }
    }
}
