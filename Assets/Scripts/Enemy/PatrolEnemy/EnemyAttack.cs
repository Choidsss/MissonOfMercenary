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

            Vector3 target = _findArea.DetectedTarget + Vector3.up;
            Vector3 direction = (target - _muzzle.transform.position).normalized;

            if (_enemyBulletPooling == null || direction.sqrMagnitude < 0.0001f)
            {
                return;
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
                _gunshotSource.PlayOneShot(_gunshotSource.clip);
            }
            Debug.Log("PatrolEnemy Fire!");
        }
    }
}
