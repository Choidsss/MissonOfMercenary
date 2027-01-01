using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;

namespace MIssionOfMercenary
{
    public class EnemyAttack : MonoBehaviour
    {
        EnemyFindArea _findArea;

        [SerializeField] EnemyBulletPooling _enemyBulletPooling;

        [SerializeField] float _attackRange;
        [SerializeField] float _bulletSpeed;
        [SerializeField] GameObject _ammo;
        [SerializeField] GameObject _muzzle;
        [SerializeField] GameObject _muzzleFire;

        [Header("Hit Scan")]
        [SerializeField] LayerMask _hitMask = Physics.DefaultRaycastLayers;
        [SerializeField, Min(0f)] float _targetHeight = 1.2f;

        [Header("Gunshot Audio")]
        [SerializeField] AudioSource _gunshotSource;

        public AimType aimType { get; } = AimType.None;

        public WeaponType weaponType { get; set; } = WeaponType.SR;

        public int Damage { get; } = 30;

        public float AttackRange { get { return _attackRange; } }

        private void Start()
        {
            _findArea = GetComponent<EnemyFindArea>();
        }

        public void OnFire()
        {
            if (_findArea == null || !_findArea.IsDetectedPlayer || !isActiveAndEnabled)
            {
                return;
            }
            EnemyHealth health = GetComponent<EnemyHealth>();
            if (health != null && health.IsDeath)
            {
                return;
            }
            if (_ammo == null || _muzzle == null)
            {
                return;
            }

            Vector3 target = _findArea.DetectedTarget + Vector3.up * _targetHeight;
            Vector3 toTarget = target - _muzzle.transform.position;
            Vector3 direction = toTarget.normalized;

            if (_enemyBulletPooling == null || direction.sqrMagnitude < 0.0001f)
            {
                return;
            }

            int hitMask = _hitMask.value & ~LayerMask.GetMask("Ignore Raycast", "EnemyAmmo", "Weapons", "Effects");
            RaycastHit[] hits = Physics.RaycastAll(_muzzle.transform.position, direction, toTarget.magnitude, hitMask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));
            foreach (RaycastHit hit in hits)
            {
                Transform hitTransform = hit.collider.transform;
                if (hitTransform == transform || hitTransform.IsChildOf(transform))
                {
                    continue;
                }

                // *** Apply damage only when an exposed player collider is the first obstruction.
                PlayerHealth playerHealth = hit.collider.GetComponentInParent<PlayerHealth>();
                if (playerHealth != null)
                {
                    playerHealth.ReceiveEnemyBulletHit(Damage);
                }

                break;
            }

            // *** Align the projectile with its actual direction and pass this enemy's damage.
            GameObject ammo = _enemyBulletPooling.GetBullet(_muzzle.transform.position, Quaternion.LookRotation(direction));
            if (ammo == null)
            {
                return;
            }
            EnemyBullet enemyBullet = ammo.GetComponent<EnemyBullet>();
            if (enemyBullet != null)
            {
                enemyBullet.Initialize(Damage);
            }
            Rigidbody ammoRb = ammo.GetComponent<Rigidbody>();

            if(ammoRb == null)
            {
                Debug.Log("RigidBody does not exist! Please Check the Component");
                _enemyBulletPooling.ReturnBullet(ammo);
                return;
            }

            ammoRb.useGravity = false;
            ammoRb.linearVelocity = direction * _bulletSpeed;
            // *** 실제로 탄환이 발사된 프레임에 총구에서 효과음을 재생한다.
            if (_gunshotSource != null && _gunshotSource.clip != null)
            {
                _gunshotSource.PlayOneShot(_gunshotSource.clip, SoundSettings.GetVolume(SoundCategory.Gun));
            }
            Debug.Log("PatrolEnemy Fire!");
        }
    }
}
