using UnityEngine;
using System.Collections;
using System;
using MissionOfMercenary;

namespace MIssionOfMercenary
{
    
    public class AssultRifle : MonoBehaviour, IFirearm, IPlayerWeaponBindable
    {
        readonly HitscanResolver _hitscanResolver = new HitscanResolver();
        
        public enum SingleOrAuto
        {
            single,
            auto
        }

        public SingleOrAuto AttackType { get; set; } = SingleOrAuto.auto;

        TryGetAimHit _getAimRay;
        ShellEjector _shell;
        Coroutine _autoFireCoroutine;
        Coroutine _reloadRoutine;

        int _currentAmmo;
        float _reloadDelay = 2.0f;
        bool _isReloading = false;
        
        public bool CanReload => !_isReloading && _currentAmmo<_firearmDefinition.MagazineCapacity;
    
        public bool IsShot { get; private set; } = false;

        public AimType AimType { get { return _firearmDefinition.GunAimType; }}

        public WeaponType WeaponType { get { return _firearmDefinition.GunWeaponType; } }

        public int Damage { get { return _firearmDefinition.Damage; } }

        public float AttackRange { get { return _firearmDefinition.Range; } }

        public int CurrentAmmo { get { return _currentAmmo; } }

        // *** 픽업 시 씬 인스턴스가 아닌 원본 프리팹을 찾는 데 사용한다.
        public FirearmDefinition Definition => _firearmDefinition;

        [SerializeField] ReloadHandMotion _reloadHandMotion;

        [Header("Sound Manager")]
        [SerializeField] SoundPlayManager _soundPlayManager;

        [Header("Firearm Definition")]
        [SerializeField] FirearmDefinition _firearmDefinition;

        [Header("WeaponEffect Definition")]
        [SerializeField] WeaponEffectDefinition _weaponEffectDefinition;

        [Header("MuzzleFlashEffect")]
        [SerializeField] MuzzleFlashEffect _weaponMuzzleFlashEffect;

        [Header("AimController")]
        [SerializeField] PlayerAimController _playerAimController;

        [SerializeField] WeaponRecoil _weaponRecoil;
        [SerializeField] PlayerBulletTrailPooling _bulletTrailPooling;
        [SerializeField] BulletMarkPooling _bulletMarkPooling;
        [SerializeField] float _trailRendererSpeed;

        [Header("Muzzle")]
        [SerializeField] Transform _muzzle;


        float _nextFireTime;

        private void Awake()
        {
            _shell = GetComponent<ShellEjector>();
            _getAimRay = GetComponentInParent<TryGetAimHit>();

            if (_weaponRecoil == null)
            {
                _weaponRecoil = GetComponent<WeaponRecoil>(); 
            }

            if (_getAimRay == null)
            {
                _getAimRay = GetComponentInParent<TryGetAimHit>();
            }
        }
        private void Start()
        {
            _currentAmmo = _firearmDefinition.MagazineCapacity;
            
        }

        void OnDisable()
        {
            TriggeredReleased();
            

            if (_reloadRoutine != null)
            {
                StopCoroutine(_reloadRoutine);
                _reloadRoutine = null;
            }
            _reloadHandMotion?.Cancel();

            _isReloading = false;
            IsShot = false;
        }

        private void ExecuteShot()
        {
            IsShot = false;

            float spreadAngle = _playerAimController.IsAiming ? _firearmDefinition.AimSpreadAngle : _firearmDefinition.DefaultSpreadAngle;

            ShotResult shot = _hitscanResolver.Resolver(_getAimRay.GetAimRay(spreadAngle), _muzzle.position, AttackRange);

            _weaponMuzzleFlashEffect?.PlayMuzzleFlash();

            // Trail is visual only; hitscan still resolves the shot.
            // if(shot.Distance >= 0.01f)
            // {
            // _bulletTrailPooling.PlayTrail(shot.Origin, shot.Direction, shot.Distance, _trailRendererSpeed);
            // }

            PlayerWeaponContext context = this.GetComponentInParent<PlayerWeaponContext>();
            context?.OpenUpCrossHair?.OnShot();

            if (!shot.IsHit) { return; }

            RaycastHit hit = shot.Hit;
            IHitReceiver hitReceiver = hit.collider.GetComponentInParent<IHitReceiver>();
            
            if (hitReceiver != null)
            {
                hitReceiver.ReceiveHit(hit, Damage);

                if(hit.collider.GetComponentInParent<EnemyHealth>() != null)
                {
                    //PlayerWeaponContext context = this.GetComponentInParent<PlayerWeaponContext>();
                    context?.ShowHitMarker?.ShowHit();
                }
            }
            else
            {
                _bulletMarkPooling.GetBulletMark(hit.point + hit.normal * 0.01f, Quaternion.LookRotation(-hit.normal));
            }

            IsShot = true;
        }

        IEnumerator AutoFireRoutine()
        {
            while (_currentAmmo > 0 && !_isReloading)
            {
                TryFire();

                yield return null;
            }
            _autoFireCoroutine = null;
        }

        bool TryFire()
        {
            if (_isReloading || _currentAmmo <= 0) { return false; }
            if (_muzzle == null || _getAimRay == null) { return false; }
            if (!isActiveAndEnabled) { return false; }
            if (Time.time < _nextFireTime) { return false; } //시간이 지나야만 다음 입력을 받음

            _nextFireTime = Time.time + _firearmDefinition.FireInterval;

            // Notify nearby enemies when a shot succeeds.
            SoundPositionGiveToEnemy sound = GetComponentInParent<SoundPositionGiveToEnemy>();
            if (sound != null)
            {
                sound.NotifyShot();
            }

            _soundPlayManager?.PlayFireSound();
            ExecuteShot();

            _currentAmmo--;
            _weaponRecoil?.WeaponRecoilApply();
            _shell?.Ejector();

            return true;
        }

        public void TriggeredPressed()
        {
            if (_isReloading) return;

            if (_currentAmmo <= 0)
            {
                _currentAmmo = 0;
                TriggeredReleased();
                return;
            }

            if (AttackType == SingleOrAuto.auto)
            {
                if (_autoFireCoroutine != null) return;

                _autoFireCoroutine = StartCoroutine(AutoFireRoutine());
            }
            else
            {
                TryFire();
            }
        }

        public void TriggeredReleased()
        {
            if (_autoFireCoroutine != null)
            {
                StopCoroutine(_autoFireCoroutine);
                _autoFireCoroutine = null;
            }
        }

        public void TryReload()
        {
            if (!CanReload) { return; }

            _isReloading = true;
            //Debug.Log("Reloading");
            TriggeredReleased();//재장전중엔 무기공격 캔슬

            _soundPlayManager?.PlayARReloadSound();
            _reloadRoutine = StartCoroutine(ReloadDelayRoutine());
        }

        IEnumerator ReloadDelayRoutine()
        {
            if (_reloadHandMotion != null && _reloadHandMotion.IsReady)
            {
                yield return _reloadHandMotion.Play(_reloadDelay);
            }
            else
            {
                yield return new WaitForSeconds(_reloadDelay);
            }

            _currentAmmo = _firearmDefinition.MagazineCapacity;
            _isReloading = false;
            _reloadRoutine = null;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.black;
            Gizmos.DrawLine(_muzzle.transform.position, _muzzle.transform.position + _muzzle.forward * 100f);
        }

        public bool BindPlayer(PlayerWeaponContext weaponContext)
        {
            if (weaponContext == null || weaponContext.AimHit == null || weaponContext.BulletMarkPooling == null || weaponContext.PlayerAimController == null)
            {
                Debug.Log("Player의 사격 참조가 부족합니다.");
                return false;
            }

            if (_firearmDefinition == null || _muzzle == null)
            {
                Debug.Log("무기 설정 또는 총구가 없습니다.");
                return false;
            }

            _getAimRay = weaponContext.AimHit;
            _bulletTrailPooling = weaponContext.BulletTrailPooling;
            _bulletMarkPooling = weaponContext.BulletMarkPooling;
            _playerAimController = weaponContext.PlayerAimController;
            // *** 새로 장착한 무기도 현재 Player의 사운드 매니저를 사용한다.
            _soundPlayManager = weaponContext.GetComponent<SoundPlayManager>();

            return true;
        }
    }
}
