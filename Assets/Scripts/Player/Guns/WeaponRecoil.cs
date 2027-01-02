using MissionOfMercenary;
using System.Collections;
using UnityEngine;

namespace MIssionOfMercenary
{
    [DefaultExecutionOrder(10000)]
    public class WeaponRecoil : MonoBehaviour, IPlayerWeaponBindable
    {
        [Header("References")]
        [SerializeField] Transform _weaponPivot;

        [Header("Options")]
        [SerializeField] float _recoilKickBack;
        [SerializeField] float _recoilUpDown;
        [SerializeField] float _recoilVibration;

        [SerializeField] float _snapSpeed;
        [SerializeField] float _recoverySpeed;

        Vector3 _currentRecoilPos;
        Vector3 _currentRecoilRotation;

        Vector3 _targetRecoilPos;
        Vector3 _targetRecoilRotation;

        Vector3 _originPos;
        Quaternion _originRot;
        bool _isRecoilActive;
        bool _hasOriginPose;

        private void OnDisable()
        {
            StopRecoil();
        }

        private void Start()
        {
            if (!_hasOriginPose)
            {
                InitializeRecoil();
            }
        }

        public void InitializeRecoil()
        {
            if (_weaponPivot == null) { Debug.LogError($"{name}: Weapon Pivot이 없습니다."); return; }

            _originPos = _weaponPivot.localPosition;
            _originRot = _weaponPivot.localRotation;
            _hasOriginPose = true;

            _currentRecoilPos = Vector3.zero;
            _currentRecoilRotation = Vector3.zero;
            _targetRecoilPos = Vector3.zero;
            _targetRecoilRotation = Vector3.zero;
            _isRecoilActive = false;
        }

        void LateUpdate()
        {
            if (_weaponPivot == null) { return; }
            WeaponsRecoil();
        }

        void WeaponsRecoil()
        {
            if (!_isRecoilActive) { return; }

            _targetRecoilPos = Vector3.Lerp(_targetRecoilPos, Vector3.zero, _recoverySpeed * Time.deltaTime);
            _targetRecoilRotation = Vector3.Lerp(_targetRecoilRotation, Vector3.zero, _recoverySpeed * Time.deltaTime);

            _currentRecoilPos = Vector3.Lerp(_currentRecoilPos, _targetRecoilPos, _snapSpeed * Time.deltaTime);
            _currentRecoilRotation = Vector3.Lerp(_currentRecoilRotation, _targetRecoilRotation, _snapSpeed * Time.deltaTime);

            _weaponPivot.localPosition = _originPos + _currentRecoilPos;
            _weaponPivot.localRotation = _originRot * Quaternion.Euler(_currentRecoilRotation);

            if (_targetRecoilPos.sqrMagnitude < 0.000001f &&
                _targetRecoilRotation.sqrMagnitude < 0.000001f &&
                _currentRecoilPos.sqrMagnitude < 0.000001f &&
                _currentRecoilRotation.sqrMagnitude < 0.000001f)
            {
                _weaponPivot.SetLocalPositionAndRotation(_originPos, _originRot);
                _isRecoilActive = false;
            }
        }

        public void WeaponRecoilApply()
        {
            ApplyRecoil();
        }

        void ApplyRecoil()
        {
            _isRecoilActive = true;
            _targetRecoilPos = new Vector3(0f, 0f, -_recoilKickBack);
            _targetRecoilRotation = new Vector3(-_recoilUpDown, Random.Range(-_recoilVibration, _recoilVibration), 0f);
        }

        public void StopRecoil()
        {
            _isRecoilActive = false;

            _currentRecoilPos = Vector3.zero;
            _currentRecoilRotation = Vector3.zero;
            _targetRecoilPos = Vector3.zero;
            _targetRecoilRotation = Vector3.zero;

            if(!_hasOriginPose || _weaponPivot == null)
            {
                return;
            }

            _weaponPivot.SetLocalPositionAndRotation( _originPos, _originRot);  
        }

        public bool BindPlayer(PlayerWeaponContext weaponContext)
        {
            if(weaponContext == null || weaponContext.WeaponPivot == null)
            {
                return false;
            }

            _isRecoilActive = false;
            _currentRecoilPos = Vector3.zero;
            _currentRecoilRotation = Vector3.zero;
            _targetRecoilPos = Vector3.zero;
            _targetRecoilRotation = Vector3.zero;

            _weaponPivot = weaponContext.WeaponPivot;
            _hasOriginPose = false;

            return true;
        }
    }
}
