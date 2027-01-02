using MissionOfMercenary;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MIssionOfMercenary
{
    public class HandGun : MonoBehaviour, IFirearm, IPlayerWeaponBindable
    {
        readonly HitscanResolver _hitscanResolver = new HitscanResolver();

        [Header("SoundPlayManager")]
        [SerializeField] SoundPlayManager _soundPlayManager;

        [Header("Definitions")]
        [SerializeField] FirearmDefinition _fireDef;
        [SerializeField] WeaponEffectDefinition _weaponDef;

        [SerializeField] BulletMarkPooling _bulletMarkPooling;
        TryGetAimHit _aimHit;

        [Header("Recoil")]
        [SerializeField] WeaponRecoil _weaponRecoil;

        [Header("Reload Motion")]
        [SerializeField] ReloadHandMotion _reloadHandMotion;

        [Header("MuzzleFlashEffect")]
        [SerializeField] MuzzleFlashEffect _weaponMuzzleFlashEffect;

        [Header("Needed Assets")]
        [SerializeField] InputReader _inputReader;
        [SerializeField] Transform _muzzle;
        [SerializeField] GameObject _bullet;
        [SerializeField] GameObject _bulletTrail;
        [SerializeField] PlayerBulletTrailPooling _bulletTrailPooling;
        [SerializeField] GameObject _shellEjector;
        [SerializeField] GameObject _bulletMark;

        [Header("PlayerAimController")]
        [SerializeField] PlayerAimController _playerAimController;

        [Header("Attack Fields")]
        [SerializeField] float _reloadDelay = 2.0f;
        [SerializeField] float _trailSpeeds = 1.0f;

        public AimType AimType { get { return _fireDef.GunAimType; } }

        public WeaponType WeaponType { get { return _fireDef.GunWeaponType; } }

        public int Damage { get { return _fireDef.Damage; }}

        public float AttackRange { get { return _fireDef.Range; }}

        public int CurrentAmmo { get { return Ammo.Loaded; }  }
        public FirearmDefinition Definition => _fireDef;
        public bool IsShot { get; private set;} = false;

        Coroutine _reloadRoutine;

        FirearmAmmo _ammo;
        public FirearmAmmo Ammo => _ammo ??= new FirearmAmmo(_fireDef);
        bool _isReloading = false;
        float _nextFireTime;

        private void OnDisable()
        {
            if(_reloadRoutine != null)
            {
                StopCoroutine(_reloadRoutine);
                _reloadRoutine = null;
            }

            _reloadHandMotion?.Cancel();
            _isReloading = false;
            IsShot = false;
        }

        void Start()
        {
            if (_aimHit == null)
            {
                _aimHit = GetComponentInParent<TryGetAimHit>();
            }
        }

        private void ExecuteShot()
        {
            IsShot = false;

            float spreadAngle = _playerAimController.IsAiming ? _fireDef.AimSpreadAngle : _fireDef.DefaultSpreadAngle;

            ShotResult shot = _hitscanResolver.Resolver(_aimHit.GetAimRay(spreadAngle), _muzzle.position, AttackRange);
            _weaponMuzzleFlashEffect?.PlayMuzzleFlash();

            PlayerWeaponContext context = this.GetComponentInParent<PlayerWeaponContext>();
            context?.OpenUpCrossHair?.OnShot();

            if (!shot.IsHit) { return; }

            RaycastHit hit = shot.Hit;
            IHitReceiver hitReceive = hit.collider.GetComponentInParent<IHitReceiver>();

            if (hit.collider.GetComponentInParent<EnemyHealth>() != null)
            {
                context?.ShowHitMarker?.ShowHit();
            }

            if (hitReceive != null)
            {
                hitReceive.ReceiveHit(hit, Damage);
            }
            else
            {
                _bulletMarkPooling.GetBulletMark(hit.point + hit.normal * 0.01f, Quaternion.LookRotation(-hit.normal));
            }
        }

        bool TryFire()
        {
            if (_muzzle == null || _fireDef == null) { return false; }
            if (_isReloading || CurrentAmmo <= 0) { return false; }
            if (!isActiveAndEnabled) { return false; }
            if (Time.time < _nextFireTime) { return false; }

            _nextFireTime = Time.time + _fireDef.FireInterval;

            SoundPositionGiveToEnemy sound = GetComponentInParent<SoundPositionGiveToEnemy>();
            if (sound != null)
            {
                sound.NotifyShot();
            }

            _soundPlayManager?.PlayFireSound();

            ExecuteShot();
            Ammo.ConsumeRound();
            IsShot = true;
            _weaponRecoil?.WeaponRecoilApply();

            return true;
        }

        public void TriggeredPressed()
        {
            if (_isReloading) { return; }

            if (CurrentAmmo <= 0)
            {
                TriggeredReleased();
                return;
            }

            TryFire();
        }

        public void TriggeredReleased()
        {
            return;
        }

        public void TryReload()
        {
            if (!Ammo.CanReload || _isReloading) { return; }
            _isReloading = true;

            _soundPlayManager?.PlayHGReloadSound();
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

            Ammo.FinishReload();

            _isReloading = false;
            _reloadRoutine = null;
        }

        public bool BindPlayer(PlayerWeaponContext weaponContext)
        {
            if (weaponContext == null || weaponContext.AimHit == null || weaponContext.BulletMarkPooling == null || weaponContext.PlayerAimController == null)
            {
                return false;
            }

            if (_fireDef == null || _muzzle == null)
            {
                return false;
            }

            _aimHit = weaponContext.AimHit;
            _bulletTrailPooling = weaponContext.BulletTrailPooling;
            _bulletMarkPooling = weaponContext.BulletMarkPooling;
            _playerAimController = weaponContext.PlayerAimController;
            _soundPlayManager = weaponContext.GetComponent<SoundPlayManager>();

            return true;
        }
    }
}
