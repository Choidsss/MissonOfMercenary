using UnityEngine;

namespace MIssionOfMercenary
{
    public class CameraShaker : MonoBehaviour
    {
        [SerializeField] CameraShakerEditor _profile;
        [SerializeField] Transform _shakePivot;

        Vector3 _origin;
        float _remainingTime;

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
            }
        }

        public void StartShake()
        {
            if (_shakePivot == null || _profile == null)
            {
                return;
            }

            _remainingTime = _profile.Duration;
        }

        void Play()
        {
            if (_shakePivot == null || _profile == null)
            {
                return;
            }

            if(_remainingTime <= 0f)
            {
                return;
            }

            _remainingTime = Mathf.Max(0f, _remainingTime - Time.deltaTime);

            float strength = _remainingTime / _profile.Duration;

            Vector2 random = Random.insideUnitCircle;

            Vector3 offset = new Vector3(random.x * _profile.HorizontalVibration, random.y * _profile.VerticalVibration, 0f);

            _shakePivot.localPosition = _origin + offset * strength;
        }
    }
}
