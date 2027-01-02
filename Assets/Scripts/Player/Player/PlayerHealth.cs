using System;
using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class PlayerHealth : MonoBehaviour
    {
        public event Action<int, int> HealthChanged;
        public event Action Died;

        [SerializeField] CameraShaker _cameraShaker;
        [SerializeField] EnemyAttack _enemyAttack;

        [Header("Player Health Recovery Option")]
        [SerializeField] int _recoveryAmount = 30;
        [SerializeField] int _maxHealth = 200;
        [SerializeField] float _delay = 5f;
        [SerializeField] float _recoveryInterval = 1f;

        int _currentHealth;
        float _nextRecoveryTime;

        public int CurrentHealth { get { return _currentHealth; } }
        public int MaxHealth { get { return _maxHealth; } }

        private void Awake()
        {
            if (!TryGetComponent<PlayerDeathSequence>(out _))
            {
                gameObject.AddComponent<PlayerDeathSequence>();
            }
        }

        private void Start()
        {
            RestoreFullHealth();
        }

        public void RestoreFullHealth()
        {
            _currentHealth = _maxHealth;

            HealthChanged?.Invoke(_currentHealth, _maxHealth);
        }

        private void Update()
        {
            PlayerHealthRecovery();
        }

        public void PlayerChangeHealth(int damaged)
        {
            if (damaged <= 0 || _currentHealth <= 0)
            {
                return;
            }

            _currentHealth = Mathf.Clamp(_currentHealth - damaged, 0, _maxHealth);
            HealthChanged?.Invoke(_currentHealth, _maxHealth);
            if (_currentHealth == 0)
            {
                _cameraShaker?.StartShake();
                Died?.Invoke();
                return;
            }

            if (TryGetComponent(out SoundPlayManager soundPlayManager))
            {
                soundPlayManager.PlayHitSound(_currentHealth, _maxHealth);
            }

            _nextRecoveryTime = Time.time + _delay;
        }

        public void PlayerHealthRecovery()
        {
            if (_currentHealth <= 0 || _currentHealth >= _maxHealth)
            {
                return;
            }

            if (Time.time < _nextRecoveryTime)
            {
                return;
            }

            _currentHealth = Mathf.Min(_currentHealth + _recoveryAmount, _maxHealth);
            HealthChanged?.Invoke(_currentHealth, _maxHealth);

            _nextRecoveryTime = Time.time + _recoveryInterval;
        }

        public void ReceiveEnemyBulletHit(int damage)
        {
            if (_currentHealth <= 0) { return; }
            PlayerChangeHealth(damage);
            if (_currentHealth > 0) { _cameraShaker?.StartShake(); }
        }
    }
}
