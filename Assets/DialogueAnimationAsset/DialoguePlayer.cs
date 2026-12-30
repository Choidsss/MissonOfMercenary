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
        // *** Notify the UI when playback is interrupted.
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

            // 다른 대사에 끊겨도 이전 대사의 완료 처리(다음 목표 해금 등)는 잃지 않는다.
            Action interruptedCompletion = _pendingCompletion;
            Stop();
            _pendingCompletion = onCompleted;
            _playRoutine = StartCoroutine(PlayRoutine(lines));
            interruptedCompletion?.Invoke();
        }

        // 대사를 바로 끝낸다. 끝까지 본 것과 같도록 완료 처리는 실행한다.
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

            //_playRoutine = null;

            //DialogueCompleted?.Invoke();

            //LineEnded?.Invoke();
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

                Debug.Log($"{line.Speaker} : {line.Message}", this);
                LineStarted?.Invoke(line);

                yield return new WaitForSeconds(duration);

                if(_voiceSource != null)
                {
                    _voiceSource.Stop();
                    _voiceSource.clip = null;
                }

                LineEnded?.Invoke(line);
                //LineEded?.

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
