using UnityEngine;
using System.Collections;
using UnityEngine.AI;

namespace MIssionOfMercenary
{
    public class EnemyHit : MonoBehaviour, IHitReceiver
    {
        [SerializeField] Rigidbody _pelivisRb;
        [SerializeField] ParticleSystem _bloodEffectPrefab;
        EnemyBodyPart _part;
        EnemyHealth  _health;
        EnemyAnimation _enemyAnimation;
        Rigidbody[] _rigidbodies;

        Animator _anim;
        EnemyBT _bt;
        NavMeshAgent _nav;
        EnemyFindArea _area;

        [Header("Set Bonus Damage Numbers")]
        [SerializeField] int _bonusDamageArms = 5;
        [SerializeField] int _bonusDamageLegs = 5;
        [SerializeField] int _bonusDamageHead = 20;

        int _totalDamage;

        private void Start()
        {
            _part = GetComponent<EnemyBodyPart>();
            _health = GetComponent<EnemyHealth>();
            _rigidbodies = GetComponentsInChildren<Rigidbody>();
            _enemyAnimation = GetComponent<EnemyAnimation>();

            _anim = GetComponentInChildren<Animator>();
            _nav = GetComponent<NavMeshAgent>();
            _bt = GetComponent<EnemyBT>();
            _area = GetComponent<EnemyFindArea>();

            SetRagdoll(false);
        }

        public void SetRagdoll(bool active)
        {
            if (active)
            {
                if (_anim != null) _anim.enabled = false;
                if (_bt != null) _bt.enabled = false;
                if (_nav != null) _nav.enabled = false;
                if (_area != null) _area.enabled = false;

                var mover = GetComponent<AStarEnemyMover>();
                if (mover != null) mover.enabled = false;

                var combat = GetComponent<EnemyCombatController>();
                if (combat != null) combat.enabled = false;

                var attack = GetComponent<SentryEnemyAttack>();
                if (attack != null)
                {
                    attack.StopAllCoroutines();
                    attack.enabled = false;
                }
            }

            foreach (Rigidbody rb in _rigidbodies)
            {
                rb.isKinematic = !active;

                if (active)
                    rb.WakeUp();
            }
        }

        public void ReceiveHit(RaycastHit hit, int damage)
        {
            if (hit.collider.gameObject.layer == 10)
            {
                BodyPart hitPart = _part.GiveHitPart(hit);

                if (_bloodEffectPrefab != null)
                {
                    Instantiate(_bloodEffectPrefab, hit.point, Quaternion.LookRotation(hit.normal));
                }

                switch (hitPart)
                {
                    case BodyPart.Arms:
                        _totalDamage = damage + _bonusDamageArms;
                        break;
                    case BodyPart.Legs:
                        _totalDamage = damage + _bonusDamageLegs;
                        break;
                    case BodyPart.Head:
                        _totalDamage = damage + _bonusDamageHead;
                        break;
                    default:
                        _totalDamage = damage;
                        break;
                }

                _health.TakeDamege(_totalDamage);
                _enemyAnimation.EnemyHitAnimation();

                _pelivisRb.constraints = RigidbodyConstraints.FreezeRotationY;
            }
        }
    }
}
