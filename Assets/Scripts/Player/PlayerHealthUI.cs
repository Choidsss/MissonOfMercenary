using UnityEngine;
using UnityEngine.UI;

namespace MIssionOfMercenary
{
    public class PlayerHealthUI : MonoBehaviour
    {
        [SerializeField] PlayerHealth _playerHealth;
        [SerializeField] Image _healthBar;
        [SerializeField] Text _healthValue;

        private void OnEnable()
        {
            if (_playerHealth == null)
            {
                return;
            }
            _playerHealth.HealthChanged += RefreshHealth;
            RefreshHealth(_playerHealth.CurrentHealth, _playerHealth.MaxHealth);
        }

        private void OnDisable()
        {
            if (_playerHealth != null)
            {
                _playerHealth.HealthChanged -= RefreshHealth;
            }
        }

        void RefreshHealth(int currentHealth, int maxHealth)
        {
            if (_healthBar != null)
            {
                float ratio = maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;
                _healthBar.fillAmount = Mathf.Clamp01(ratio);
            }

            if (_healthValue != null)
            {
                _healthValue.text = $"{currentHealth}";
            }
        }
    }
}
