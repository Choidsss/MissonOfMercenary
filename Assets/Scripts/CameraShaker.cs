using UnityEngine;

namespace MIssionOfMercenary
{
    public class CameraShaker : MonoBehaviour
    {
        [SerializeField] CameraShakerEditor _profile;
        [SerializeField] Transform _shakePivot;

        Vector3 _origin;
        float _remainingTime;
        CameraShakerEditor _activeProfile;
        float _activeStrength;
        Vector3 _appliedOffset;
        Vector3 _appliedPosition;

        void Awake()
        {
            if(_shakePivot != null)
            {
                _origin = _shakePivot.localPosition;
            }
        }

        void LateUpdate()
        {
            Play();
        }

        private void OnDisable()
        {
            _remainingTime = 0f;

            if (_shakePivot != null)
            {
                _shakePivot.localPosition = _origin;
                _appliedOffset = Vector3.zero;
            }
        }

        public void StartShake()
        {
            StartShake(null, 1f);
        }

        // 다른 흔들림 SO와 세기로 흔든다. SO가 없으면 기본 SO를 사용한다.
        public void StartShake(CameraShakerEditor profile, float strength)
        {
            CameraShakerEditor nextProfile = profile != null ? profile : _profile;
            if (_shakePivot == null || nextProfile == null || nextProfile.Duration <= 0f)
            {
                return;
            }

            _activeProfile = nextProfile;
            _activeStrength = strength;
            _remainingTime = nextProfile.Duration;
        }

        void Play()
        {
            if (_shakePivot == null || _remainingTime <= 0f || Time.timeScale == 0f)
            {
                return;
            }

            _remainingTime = Mathf.Max(0f, _remainingTime - Time.deltaTime);

            float strength = _remainingTime / _activeProfile.Duration * _activeStrength;

            Vector2 random = Random.insideUnitCircle;

            Vector3 offset = new Vector3(random.x * _activeProfile.HorizontalVibration, random.y * _activeProfile.VerticalVibration, 0f);

            // 걷기 흔들림 위에 더한다. 지난 프레임의 흔들림이 남아 있으면 먼저 뺀다.
            Vector3 basePosition = _shakePivot.localPosition;
            if (basePosition == _appliedPosition)
            {
                basePosition -= _appliedOffset;
            }

            _appliedOffset = offset * strength;
            _appliedPosition = basePosition + _appliedOffset;
            _shakePivot.localPosition = _appliedPosition;
        }
    }
}
