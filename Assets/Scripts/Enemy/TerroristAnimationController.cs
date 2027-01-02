using UnityEngine;
using UnityEngine.AI;

namespace MIssionOfMercenary
{
    public class TerroristAnimationController : MonoBehaviour
    {
        const float MOTION_DELAY = 0.05f;

        Animator _animator;
        NavMeshAgent _agent;
        SentryEnemyAttack _enemyAttack;

        float _firingUtil;

        void Awake()
        {
            _animator = GetComponentInChildren<Animator>();
            _agent = GetComponent<NavMeshAgent>();
            _enemyAttack = GetComponent<SentryEnemyAttack>();
        }

        void Update()
        {
            TerroristRunningAnimation();
            UpdateCombatAnimation();
        }

        private void OnEnable()
        {
            _firingUtil = 0f;

            if (_enemyAttack != null) 
            {
                _enemyAttack._firedAction += HandleShotFired;
            }
        }

        private void OnDisable()
        {
            if (_enemyAttack != null)
            {
                _enemyAttack._firedAction -= HandleShotFired;
            }
        }

        void TerroristRunningAnimation()
        {
            if (_animator == null || !_animator.isActiveAndEnabled)
            {
                return;
            }

            bool isMoving = false;

            if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
            {
                isMoving = !_agent.isStopped && _agent.velocity.sqrMagnitude > 0.01f;
            }

            _animator.SetBool("IsMoving", isMoving);
        }

        void UpdateCombatAnimation()
        {
            if (_animator == null || !_animator.isActiveAndEnabled)
            {
                return;
            }

            bool attackActive = _enemyAttack != null && _enemyAttack.isActiveAndEnabled;
            bool isReloading = attackActive && _enemyAttack.IsReloading;

            if (isReloading || !attackActive)
            {
                _firingUtil = 0f;
            }

            bool isFiring = attackActive && !isReloading && Time.time < _firingUtil;

            _animator.SetBool("IsReloading", isReloading);
            _animator.SetBool("IsFiring", isFiring);
        }

        void HandleShotFired()
        {
            _firingUtil = Time.time + _enemyAttack.FireInterval + MOTION_DELAY;
        }
    }
}
