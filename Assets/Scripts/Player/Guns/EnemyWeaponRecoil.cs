using UnityEngine;

namespace MIssionOfMercenary
{
    public class EnemyWeaponRecoil : MonoBehaviour
    {
        [Header("Recoil Weapon")]
        [SerializeField] GameObject _enemyWeapon;

        [Header("Recoil Variable")]
        [SerializeField] float _kickBack;
        [SerializeField] float _upDown;
        [SerializeField] float _maxOffset;
        [SerializeField] float _recoverySpeed;
        [SerializeField] float _snapSpeed;

        Vector3 _originPosition;
        Vector3 _targetPosition;
        Vector3 _currentPosition;

        void Start()
        {
            if (_enemyWeapon == null)
            {
                enabled = false;
                return;
            }

            InitializeEnemyWeapon();
        }

        void LateUpdate()
        {
            SetRecoilPositionAndRecovery();
        }

        void InitializeEnemyWeapon()
        {
            _originPosition = _enemyWeapon.transform.localPosition;
            _targetPosition = Vector3.zero;
            _currentPosition = Vector3.zero;
        }

        public void RecoilFromEnemyWeapon()
        {
            _targetPosition = new Vector3(0f, _upDown, -_kickBack);
            _targetPosition = Vector3.ClampMagnitude(_targetPosition, _maxOffset);
        }

        void SetRecoilPositionAndRecovery()
        {
            _targetPosition = Vector3.Lerp(_targetPosition, Vector3.zero, _recoverySpeed * Time.deltaTime);

            _currentPosition = Vector3.Lerp(_currentPosition, _targetPosition, _snapSpeed * Time.deltaTime);

            _enemyWeapon.transform.localPosition = _originPosition + _enemyWeapon.transform.localRotation * _currentPosition;
        }
    }
}
