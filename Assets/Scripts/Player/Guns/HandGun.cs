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

        public int CurrentAmmo { get { return _hgCurrentAmmo; }  }
        // *** 픽업 시 씬 인스턴스가 아닌 원본 프리팹을 찾는 데 사용한다.
        public FirearmDefinition Definition => _fireDef;
        public bool IsShot { get; private set;} = false;

        Coroutine _reloadRoutine;

        int _hgCurrentAmmo = 1;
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

            _hgCurrentAmmo = _fireDef.MagazineCapacity;
        }

        private void ExecuteShot()
        {
            IsShot = false;

            float spreadAngle = _playerAimController.IsAiming ? _fireDef.AimSpreadAngle : _fireDef.DefaultSpreadAngle;

            ShotResult shot = _hitscanResolver.Resolver(_aimHit.GetAimRay(spreadAngle), _muzzle.position, AttackRange);
            _weaponMuzzleFlashEffect?.PlayMuzzleFlash();

            // Trail is visual only; hitscan still resolves the shot.
            // if (shot.Distance >= 0.01f)
            // {
            // _bulletTrailPooling.PlayTrail(shot.Origin, shot.Direction, shot.Distance, _trailSpeeds);
            // }

            PlayerWeaponContext context = this.GetComponentInParent<PlayerWeaponContext>();
            context?.OpenUpCrossHair?.OnShot();

            if (!shot.IsHit) { return; }

            RaycastHit hit = shot.Hit;
            IHitReceiver hitReceive = hit.collider.GetComponentInParent<IHitReceiver>();

            if (hit.collider.GetComponentInParent<EnemyHealth>() != null)
            {
                //PlayerWeaponContext context = this.GetComponentInParent<PlayerWeaponContext>();
                context?.ShowHitMarker?.ShowHit();
            }

            if (hitReceive != null)
            {
                hitReceive.ReceiveHit(hit, Damage);
            }
            else
            {
                // *** 소총과 같은 방향으로 불릿홀을 배치해 표면에서 보이도록 한다.
                _bulletMarkPooling.GetBulletMark(hit.point + hit.normal * 0.01f, Quaternion.LookRotation(-hit.normal));
            }
        }

        bool TryFire()
        {
            if (_muzzle == null || _fireDef == null) { return false; }
            if (_isReloading || _hgCurrentAmmo <= 0) { return false; }
            if (!isActiveAndEnabled) { return false; }
            if (Time.time < _nextFireTime) { return false; }

            _nextFireTime = Time.time + _fireDef.FireInterval;

            // Notify nearby enemies when a shot succeeds.
            SoundPositionGiveToEnemy sound = GetComponentInParent<SoundPositionGiveToEnemy>();
            if (sound != null)
            {
                sound.NotifyShot();
            }

            _soundPlayManager?.PlayFireSound();

            ExecuteShot();
            _hgCurrentAmmo--;
            IsShot = true;
            _weaponRecoil?.WeaponRecoilApply();

            return true;
        }

        public void TriggeredPressed()
        {
            if (_isReloading) { return; }

            if (_hgCurrentAmmo <= 0)
            {
                _hgCurrentAmmo = 0;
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
            if (_hgCurrentAmmo >= _fireDef.MagazineCapacity || _isReloading) { return; }
            _isReloading = true;

            _soundPlayManager?.PlayHGReloadSound();
            _reloadRoutine = StartCoroutine(ReloadDelayRoutine());
        }
        IEnumerator ReloadDelayRoutine()
        {
            // 주무기와 같은 모션을 권총의 그립과 탄창 설정으로 재사용한다. By Codex
            if (_reloadHandMotion != null && _reloadHandMotion.IsReady)
            {
                yield return _reloadHandMotion.Play(_reloadDelay);
            }
            else
            {
                // 모션 참조가 준비되지 않았다면 기존 시간제 재장전을 유지한다. By Codex
                yield return new WaitForSeconds(_reloadDelay);
            }

            // 모션이 끝난 뒤에만 탄약을 채운다. By Codex
            _hgCurrentAmmo = _fireDef.MagazineCapacity;

            _isReloading = false;
            _reloadRoutine = null;
        }

        public bool BindPlayer(PlayerWeaponContext weaponContext)
        {
            if (weaponContext == null || weaponContext.AimHit == null || weaponContext.BulletMarkPooling == null || weaponContext.PlayerAimController == null)
            {
                Debug.Log("Player의 사격 참조가 부족합니다.");
                return false;
            }

            if (_fireDef == null || _muzzle == null)
            {
                Debug.Log("무기 설정 또는 총구가 없습니다.");
                return false;
            }

            _aimHit = weaponContext.AimHit;
            _bulletTrailPooling = weaponContext.BulletTrailPooling;
            _bulletMarkPooling = weaponContext.BulletMarkPooling;
            _playerAimController = weaponContext.PlayerAimController;
            // *** 새로 장착한 무기도 현재 Player의 사운드 매니저를 사용한다.
            _soundPlayManager = weaponContext.GetComponent<SoundPlayManager>();

            return true;
        }
    }
}
