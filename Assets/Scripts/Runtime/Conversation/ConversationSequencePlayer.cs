using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace ClassroomPrototype
{
    // Owns playback only; chapter destinations and participant records stay with the flow/conversation.
    [DisallowMultipleComponent]
    public sealed class ConversationSequencePlayer : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;
        [SerializeField] private PlayableDirector director;
        [SerializeField] private ClassroomConversationController conversation;
        [SerializeField] private AaronConversationPose actorPose;
        [SerializeField] private Animator actorAnimator;
        [SerializeField] private AudioSource teacherVoice, aaronVoice;
        private Action completed;
        private TimelineClip[] lines = Array.Empty<TimelineClip>();
        private RuntimeAnimatorController idleController;
        private bool idleControllerSuspended;
        public bool IsPlaying
        {
            get; private set;
        }
        public double Time => director != null ? director.time : 0;
        public double Duration => director != null ? director.duration : 0;

        private void OnEnable()
        {
            session.SessionPaused += Pause;
            session.SessionResumed += Resume;
        }
        private void OnDisable()
        {
            if (session != null)
            {
                session.SessionPaused -= Pause;
                session.SessionResumed -= Resume;
            }
            Stop();
        }
        public void Play(ConversationSequence sequence, Action onComplete)
        {
            Stop();
            completed = onComplete;
            lines = sequence.Lines;
            director.playOnAwake = false;
            director.timeUpdateMode = DirectorUpdateMode.UnscaledGameTime;
            director.extrapolationMode = DirectorWrapMode.Hold;
            director.playableAsset = sequence.timeline;
            director.SetGenericBinding(sequence.subtitles, conversation);
            director.SetGenericBinding(sequence.actorAnimation, actorAnimator);
            // Perspective owns actor visibility at runtime. The activation track is for Edit-mode preview;
            // its post-playback restoration must not show Aaron inside the student's own seat.
            director.SetGenericBinding(sequence.actorVisibility, null);
            director.SetGenericBinding(sequence.teacherAudio, teacherVoice);
            director.SetGenericBinding(sequence.aaronAudio, aaronVoice);
            actorPose.SetSequenceDriven(true);
            // Timeline owns this Animator until Stop; otherwise its idle controller
            // continues updating the visible skeleton when the director is paused.
            if (actorAnimator != null && actorAnimator.runtimeAnimatorController != null)
            {
                idleController = actorAnimator.runtimeAnimatorController;
                idleControllerSuspended = true;
                actorAnimator.runtimeAnimatorController = null;
            }
            IsPlaying = true;
            director.time = 0;
            director.Play();
            director.Evaluate();
            if (!session.CanInteractWithFlow)
                Pause();
        }
        private void Update()
        {
            if (!IsPlaying)
                return;
            if (!session.CanInteractWithFlow)
            {
                Pause();
                return;
            }
            if (director.time >= director.duration)
            {
                Finish();
                return;
            }
            Resume();
        }
        private void Pause()
        {
            if (IsPlaying && director != null && director.state == PlayState.Playing)
                director.Pause();
        }
        private void Resume()
        {
            if (IsPlaying && director != null && session.CanInteractWithFlow && director.state != PlayState.Playing)
                director.Resume();
        }
        public bool NextLine()
        {
            if (!IsPlaying || !session.CanInteractWithFlow)
                return false;
            foreach (var line in lines)
            {
                if (line.start <= director.time + .0001)
                    continue;
                director.time = line.start;
                director.Evaluate();
                return true;
            }
            Finish();
            return true;
        }
        private void Finish()
        {
            var callback = completed;
            Stop();
            callback?.Invoke();
        }
        public void Stop()
        {
            bool wasPlaying = IsPlaying;
            IsPlaying = false;
            completed = null;
            lines = Array.Empty<TimelineClip>();
            if (wasPlaying && director != null)
                director.Stop();
            if (idleControllerSuspended)
            {
                if (actorAnimator != null)
                    actorAnimator.runtimeAnimatorController = idleController;
                idleController = null;
                idleControllerSuspended = false;
            }
            if (actorPose != null)
                actorPose.SetSequenceDriven(false);
        }
    }
}
