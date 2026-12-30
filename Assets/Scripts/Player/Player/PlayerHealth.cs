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
        [SerializeField] int _recoveryAmount = 30; //회복량
        [SerializeField] int _maxHealth = 200; //최대 체력
        [SerializeField] float _delay = 5f; // 몇초 뒤에 회복시킬것인가
        [SerializeField] float _recoveryInterval = 1f; //몇초마다 회복되게 할 것인가

        int _currentHealth;//현재 체력
        float _nextRecoveryTime;//맞고 났을때의 시간 저장

        public int CurrentHealth { get { return _currentHealth; } }
        public int MaxHealth { get { return _maxHealth; } }


        private void Awake()
        {
            // *** Attach the death sequence to existing player instances.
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
            //맞은 데미지가 없다면, 현재 체력이 0이라면 리턴
            if (damaged <= 0 || _currentHealth <= 0)
            {
                return;
            }

            _currentHealth = Mathf.Clamp(_currentHealth - damaged, 0, _maxHealth);//여기서 바로 체력까고, Clamp까지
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

            _nextRecoveryTime = Time.time + _delay;//현재맞은시간 + Delay 해서 총 몇초뒤에 다시 회복시킬것인지 결정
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

            _nextRecoveryTime = Time.time + _recoveryInterval;//다음 회복시간 갱신
        }

        // *** The projectile supplies the damage before it returns to its pool.
        public void ReceiveEnemyBulletHit(int damage)
        {
            if (_currentHealth <= 0) { return; }
            PlayerChangeHealth(damage);
            if (_currentHealth > 0) { _cameraShaker?.StartShake(); }
        }
    }
}
