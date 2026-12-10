using UnityEngine;

namespace MIssionOfMercenary
{
    [RequireComponent(typeof(CanvasGroup))]
    public class HitMarkerUI : MonoBehaviour
    {
        [SerializeField, Min(0f)] float _holdDuration = 0.05f;
        [SerializeField, Min(0f)] float _fadeDuration = 0.15f;

        CanvasGroup _canvasGroup;
        float _remainingTime;

        private void OnDisable()
        {
            _remainingTime = 0f;

            if(_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
            }
        }

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            _canvasGroup.alpha = 0;
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;
        }

        void Update()
        {
            HitMarkerTimer();
        }

        public void ShowHit()
        {
            _remainingTime = _holdDuration + Mathf.Max(0.01f, _fadeDuration);

            _canvasGroup.alpha = 1f;
        }

        void HitMarkerTimer()
        {
            if(_remainingTime <= 0)
            {
                return;
            }

            _remainingTime = Mathf.Max(0.0f, _remainingTime - Time.deltaTime);
            _canvasGroup.alpha = Mathf.Clamp01(_remainingTime / Mathf.Max(0.1f, _fadeDuration));
        }
    }
}
