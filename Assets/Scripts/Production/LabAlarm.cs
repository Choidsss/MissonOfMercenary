using System.Collections;
using UnityEngine;

namespace MIssionOfMercenary
{
    [RequireComponent(typeof(AudioSource))]
    public class LabAlarm : MonoBehaviour
    {
        [Header("Start")]
        [SerializeField] DialogueTrigger _startTrigger;
        [SerializeField] DialogueSequence _startSequence;
        [SerializeField, Min(1)] int _startLine = 1;

        [Header("Stop")]
        [SerializeField] DialogueTrigger _stopTrigger;

        [Header("Sound")]
        [SerializeField, Range(0f, MAX_LOUDNESS)] float _loudness = 3.4f;

        const int MAX_LOUDNESS = 4;

        readonly AudioSource[] _sources = new AudioSource[MAX_LOUDNESS];

        AudioSource _source;
        DialoguePlayer _player;
        bool _isWaitingForLine;

        public event System.Action StartLineReached;
        public event System.Action AlarmStarted;
        public event System.Action AlarmStopped;

        public bool IsRinging => _source != null && _source.isPlaying;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _sources[0] = _source;
            for (int i = 1; i < _sources.Length; i++)
            {
                _sources[i] = CopySource();
            }

            SoundSettings.Changed += ApplyLoudness;
            ApplyLoudness();
        }

        private void OnDestroy()
        {
            SoundSettings.Changed -= ApplyLoudness;
        }

        private void OnValidate()
        {
            if (Application.isPlaying && _source != null)
            {
                ApplyLoudness();
            }
        }

        private AudioSource CopySource()
        {
            AudioSource copy = gameObject.AddComponent<AudioSource>();
            copy.playOnAwake = false;
            copy.clip = _source.clip;
            copy.loop = _source.loop;
            copy.priority = _source.priority;
            copy.dopplerLevel = _source.dopplerLevel;
            copy.spatialBlend = _source.spatialBlend;
            copy.rolloffMode = _source.rolloffMode;
            copy.minDistance = _source.minDistance;
            copy.maxDistance = _source.maxDistance;
            return copy;
        }

        private void ApplyLoudness()
        {
            foreach (AudioSource source in _sources)
            {
                source.volume = _loudness / _sources.Length * SoundSettings.GetVolume(SoundCategory.Effect);
            }
        }

        private void OnEnable()
        {
            if (_startTrigger != null)
            {
                _startTrigger.DialogueStarted += WaitForLine;
                _player = _startTrigger.Player;
            }

            if (_player != null)
            {
                _player.LineStarted += CheckLine;
                _player.DialogueCompleted += FinishWaiting;
                _player.DialogueStopped += FinishWaiting;
            }

            if (_stopTrigger != null) _stopTrigger.DialogueStarted += StopAlarm;
        }

        private void OnDisable()
        {
            if (_startTrigger != null) _startTrigger.DialogueStarted -= WaitForLine;
            if (_stopTrigger != null) _stopTrigger.DialogueStarted -= StopAlarm;

            if (_player != null)
            {
                _player.LineStarted -= CheckLine;
                _player.DialogueCompleted -= FinishWaiting;
                _player.DialogueStopped -= FinishWaiting;
            }
        }

        private IEnumerator Start()
        {
            yield return null;
            yield return null;

            bool hasStarted = _startTrigger != null && _startTrigger.HasTriggered;
            if (hasStarted && !_isWaitingForLine)
            {
                PlayAlarm();
            }
        }

        private void WaitForLine()
        {
            StopAlarm();
            _isWaitingForLine = true;
        }

        private void CheckLine(DialogueLine line)
        {
            if (!_isWaitingForLine || _startSequence == null || _startLine > _startSequence.Lines.Count)
            {
                return;
            }

            if (line == _startSequence.Lines[_startLine - 1])
            {
                FinishWaiting();
                StartLineReached?.Invoke();
            }
        }

        private void FinishWaiting()
        {
            if (!_isWaitingForLine)
            {
                return;
            }

            _isWaitingForLine = false;
            PlayAlarm();
        }

        private void PlayAlarm()
        {
            bool isStopped = _stopTrigger != null && _stopTrigger.HasTriggered;
            if (!isStopped && !_source.isPlaying)
            {
                foreach (AudioSource source in _sources)
                {
                    source.Play();
                }

                AlarmStarted?.Invoke();
            }
        }

        private void StopAlarm()
        {
            _isWaitingForLine = false;
            foreach (AudioSource source in _sources)
            {
                source.Stop();
            }

            AlarmStopped?.Invoke();
        }
    }
}