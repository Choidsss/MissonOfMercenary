using UnityEngine;
using UnityEngine.UI;

namespace MIssionOfMercenary
{
    public class PlayerDamageVignette : MonoBehaviour
    {
        [SerializeField] PlayerHealth _playerHealth;
        [SerializeField] Image _vignette;

        [Header("Effect Settings")]
        [SerializeField, Range(0.0f, 1f)]
        float _startHealthRatio = 0.5f;

        [SerializeField, Range(0f, 1f)]
        float _maxAlpha = 0.8f;

        [SerializeField, Min(0f)]
        float _fadeSpeed = 2f;

        float _targetAlpha;

        private void OnEnable()
        {
            if(_playerHealth == null)
            {
                return;
            }

            _playerHealth.HealthChanged += RefreshVignette;
            RefreshVignette(_playerHealth.CurrentHealth, _playerHealth.MaxHealth);
        }

        private void OnDisable()
        {
            if (_playerHealth != null)
            {
                _playerHealth.HealthChanged -= RefreshVignette;
            }
        }

        void Update()
        {
            if(_vignette == null)
            {
                return;
            }

            Color color = _vignette.color;

            color.a = Mathf.MoveTowards(color.a, _targetAlpha, _fadeSpeed * Time.deltaTime);

            _vignette.color = color;
        }

        void RefreshVignette(int currentHealth, int maxHealth)
        {
            float healthRatio = maxHealth > 0 ? Mathf.Clamp01((float)currentHealth / maxHealth) : 1f;
            float threshold = Mathf.Max(0.01f, _startHealthRatio);
            float intensity = Mathf.Clamp01((threshold - healthRatio) / threshold);

            _targetAlpha = intensity * _maxAlpha;
        }
    }
}
