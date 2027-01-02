using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using System;

namespace MIssionOfMercenary
{
    public class DialoguePlayer : MonoBehaviour
    {
        [SerializeField] AudioSource _voiceSource;

        Coroutine _playRoutine;
        Action _pendingCompletion;

        public event Action<DialogueLine> LineStarted;
        public event Action<DialogueLine> LineEnded;
        public event Action DialogueCompleted;
        public event Action DialogueStopped;

        private void OnDisable()
        {
            Stop();
        }

        public void Play(DialogueSequence sequence) => Play(sequence, null);

        public void Play(DialogueSequence sequence, Action onCompleted)
        {
            if(sequence == null)
            {
                return;
            }

            PlayLines(sequence.Lines, onCompleted);
        }

        public void PlayLines(IReadOnlyList<DialogueLine> lines) => PlayLines(lines, null);

        void PlayLines(IReadOnlyList<DialogueLine> lines, Action onCompleted)
        {
            if(lines == null || lines.Count == 0)
            {
                return;
            }

            Action interruptedCompletion = _pendingCompletion;
            Stop();
            _pendingCompletion = onCompleted;
            _playRoutine = StartCoroutine(PlayRoutine(lines));
            interruptedCompletion?.Invoke();
        }

        public void Skip()
        {
            Action skippedCompletion = _pendingCompletion;
            Stop();
            skippedCompletion?.Invoke();
        }

        public void Stop()
        {
            bool wasPlaying = _playRoutine != null;
            _pendingCompletion = null;
            if(_playRoutine != null)
            {
                StopCoroutine(_playRoutine);
                _playRoutine = null;
            }

            if (_voiceSource != null)
            {
                _voiceSource.Stop();
                _voiceSource.clip = null;
            }

            if (wasPlaying)
            {
                DialogueStopped?.Invoke();
            }
        }

        IEnumerator PlayRoutine(IReadOnlyList<DialogueLine> lines)
        {
            foreach (DialogueLine line in lines)
            {
                if (line == null)
                {
                    continue;
                }

                float duration = Mathf.Max(0.1f, line.DisplayDuration);

                if (_voiceSource != null && line.VoiceClip != null)
                {
                    _voiceSource.clip = line.VoiceClip;
                    _voiceSource.pitch = 1f;
                    _voiceSource.Play();

                    duration = Mathf.Max(duration, line.VoiceClip.length);
                }

                LineStarted?.Invoke(line);

                yield return new WaitForSeconds(duration);

                if(_voiceSource != null)
                {
                    _voiceSource.Stop();
                    _voiceSource.clip = null;
                }

                LineEnded?.Invoke(line);

                if(line.DelayAfter > 0f)
                {
                    yield return new WaitForSeconds(line.DelayAfter);
                }
            }

            _playRoutine = null;
            Action onCompleted = _pendingCompletion;
            _pendingCompletion = null;

            try
            {
                DialogueCompleted?.Invoke();
            }
            finally
            {
                onCompleted?.Invoke();
            }
        }
    }
}
