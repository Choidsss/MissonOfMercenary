using System.Collections;
using UnityEngine;

namespace MIssionOfMercenary
{
    // 시작 대사의 지정한 줄이 나오면 경보를 울리고, 정지 대사가 나오면 멈춘다.
    // 크기는 Loudness로, 소리 파일과 들리는 거리는 같은 오브젝트의 AudioSource에서 조절한다.
    [RequireComponent(typeof(AudioSource))]
    public class LabAlarm : MonoBehaviour
    {
        [Header("Start")]
        [SerializeField] DialogueTrigger _startTrigger;
        [SerializeField] DialogueSequence _startSequence;
        // 첫 줄이 1이다.
        [SerializeField, Min(1)] int _startLine = 1;

        [Header("Stop")]
        [SerializeField] DialogueTrigger _stopTrigger;

        // 1이 원본 크기이다. 원본이 작아서 3.4일 때 총소리와 최대 크기가 비슷하다.
        [Header("Sound")]
        [SerializeField, Range(0f, MAX_LOUDNESS)] float _loudness = 3.4f;

        const int MAX_LOUDNESS = 4;

        // AudioSource 하나의 음량은 1을 넘을 수 없으므로 여러 개를 겹쳐 재생한다.
        readonly AudioSource[] _sources = new AudioSource[MAX_LOUDNESS];

        AudioSource _source;
        DialoguePlayer _player;
        bool _isWaitingForLine;

        // 지정한 줄이 실제로 화면에 나왔을 때만 알린다.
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

        // 플레이 중에 Loudness를 바꾸면 바로 들리게 한다.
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

        // 경보가 울리던 도중의 저장에서 이어 하면 다시 울린다.
        private IEnumerator Start()
        {
            // 저장된 상태가 복원되고 체크포인트의 대사가 다시 시작될 때까지 기다린다.
            yield return null;
            yield return null;

            bool hasStarted = _startTrigger != null && _startTrigger.HasTriggered;
            if (hasStarted && !_isWaitingForLine)
            {
                PlayAlarm();
            }
        }

        // 부활해서 대사를 다시 볼 때도 지정한 줄부터 울리도록 먼저 끈다.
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

        // 지정한 줄이 나오기 전에 대사가 끊기거나 건너뛰어도 경보는 울린다.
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