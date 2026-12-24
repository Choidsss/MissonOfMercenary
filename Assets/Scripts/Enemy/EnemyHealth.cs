using UnityEngine;
using System;
using System.Collections;

namespace MIssionOfMercenary
{
    public class EnemyHealth : MonoBehaviour
    {
        public event Action<EnemyHealth> Died;

        EnemyHit _enemyHit;

        [Header("Enemy Health Option")]
        [SerializeField] int _enemyHealth = 100;

        [Header("Enemy Death Delay Sec Option")]
        [SerializeField] float _deathDelay = 3.0f;
        bool _isDeath;

        public bool IsDeath { get { return _isDeath; } private set { _isDeath = value; } }

        // *** Set health when spawning a target.
        public void SetStartingHealth(int health)
        {
            _enemyHealth = Mathf.Max(1, health);
        }

        private void Awake()
        {
            _enemyHit = GetComponent<EnemyHit>();
        }

        public void TakeDamege(int damaged)
        {
            if (_isDeath) { return; }
            _enemyHealth = _enemyHealth - damaged;
            // *** Keep each enemy's configured health; only prevent negative health.
            _enemyHealth = Mathf.Max(_enemyHealth, 0);

            Debug.Log($"현재 남아있는 적의 체력은 {_enemyHealth} 입니다.");

            if (_enemyHealth <= 0)
            {
                _isDeath = true;
                Died?.Invoke(this);
                _enemyHit.SetRagdoll(true);
                EnemyOnDeath();
            }
        }

        public void EnemyOnDeath()
        {
            if (_isDeath)
            {
                Debug.Log("적이 사살 되었습니다.");

                _enemyHit.SetRagdoll(true);
                StartCoroutine(EnemyDeathDelay());
            }
        }

        IEnumerator EnemyDeathDelay()
        {
            yield return new WaitForSeconds(_deathDelay);
            Debug.Log("Dealyed");
            Destroy(this.gameObject);
        }
    }
}
