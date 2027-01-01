using UnityEngine;
using System.Collections;

namespace MIssionOfMercenary
{
    // *** 현재 장착 중인 무기의 사운드를 플레이어에서 재생한다.
    public class SoundPlayManager : MonoBehaviour
    {
        // *** 각 단계의 대기 시간은 바로 이전 소리에서 지난 시간이다.
        [System.Serializable]
        private class ReloadSoundStep
        {
            [SerializeField] AudioClip _clip;
            [SerializeField, Min(0f)] float _delay;

            public AudioClip Clip => _clip;
            public float Delay => _delay;
        }

        [SerializeField] WeaponManager _weaponManager;
        [SerializeField] AudioSource _audioSource;
        [Header("Background Sound")]
        [SerializeField] AudioClip _backgroundClip;
        [SerializeField, Range(0f, 1f)] float _backgroundVolume = 0.2f;
        AudioSource _backgroundSource;
        [Header("Footstep")]
        [SerializeField] AudioClip _footStepClip;
        [SerializeField, Range(0f, 1f)] float _footStepVolume = 0.5f;
        [Header("Player Hit Sound")]
        [SerializeField] AudioClip _hitClip;
        [SerializeField, Range(0f, 1f)] float _minHitVolume = 0.35f;
        [SerializeField, Range(0f, 1f)] float _maxHitVolume = 1f;
        MissionOfMercenary.PlayerMove _playerMove;
        Rigidbody _body;
        Vector3 _previousPosition;
        float _stepDistance;
        bool _grounded;
        const float WALK_STEP_DISTANCE = 2.2f;
        const float RUN_STEP_DISTANCE = 3f;
        [Header("Reload Sounds")]
        [SerializeField] ReloadSoundStep[] _arReloadSounds;
        [SerializeField] ReloadSoundStep[] _handgunReloadSounds;

        Coroutine _reloadSoundRoutine;

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _playerMove = GetComponent<MissionOfMercenary.PlayerMove>();
            if (_weaponManager == null)
            {
                _weaponManager = GetComponent<WeaponManager>();
            }

            // *** 연결된 AudioSource가 없으면 플레이어용 2D 소스를 만든다.
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.playOnAwake = false;
                _audioSource.spatialBlend = 0f;
            }
        }

        private void OnEnable()
        {
            _previousPosition = transform.position;
            _stepDistance = 0f;
            _grounded = false;
            PlayBackgroundSound();
        }

        // 지면 위에서 실제로 걸은 거리마다 한 번 재생한다. By_Codex
        private void FixedUpdate()
        {
            if (_body == null || _playerMove == null || _footStepClip == null)
            {
                return;
            }

            Vector3 offset = _body.position - _previousPosition;
            _previousPosition = _body.position;
            offset.y = 0f;
            float stride = _playerMove.DoRun ? RUN_STEP_DISTANCE : WALK_STEP_DISTANCE;
            bool walking = _grounded && _playerMove.isActiveAndEnabled && _playerMove.walkSpeed > 0f;
            _grounded = false;
            if (!walking || offset.sqrMagnitude >= stride * stride)
            {
                _stepDistance = 0f;
                return;
            }

            _stepDistance += offset.magnitude;
            if (_stepDistance >= stride)
            {
                _stepDistance -= stride;
                PlayFootStep();
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            CheckGroundContact(collision);
        }

        private void OnCollisionStay(Collision collision)
        {
            CheckGroundContact(collision);
        }

        private void CheckGroundContact(Collision collision)
        {
            for (int i = 0; i < collision.contactCount && !_grounded; i++)
            {
                _grounded = collision.GetContact(i).normal.y > 0.5f;
            }
        }

        // 피해 적용 후 남은 체력으로 이번 피격음의 크기를 정한다. By_Codex
        public void PlayHitSound(int currentHealth, int maxHealth)
        {
            if (!isActiveAndEnabled || _hitClip == null || maxHealth <= 0)
            {
                return;
            }

            float lostHealthRatio = 1f - (float)currentHealth / maxHealth;
            float volume = Mathf.Lerp(Mathf.Min(_minHitVolume, _maxHitVolume), _maxHitVolume, lostHealthRatio);
            _audioSource.PlayOneShot(_hitClip, volume * SoundSettings.GetVolume(SoundCategory.Effect));
        }

        public void PlayFootStep()
        {
            if (isActiveAndEnabled && _footStepClip != null)
            {
                _audioSource.PlayOneShot(_footStepClip, _footStepVolume * SoundSettings.GetVolume(SoundCategory.Footstep));
            }
        }

        // 플레이어의 효과음 소스로 재생해 거리 감쇠를 피한다. By_Codex
        // public void PlayNearMiss(AudioClip clip, float volume)
        // {
        // if (isActiveAndEnabled && clip != null)
        // {
        // _audioSource.PlayOneShot(clip, volume);
        // }
        // }

        // 무기 효과음과 독립적으로 배경음을 반복 재생한다. By_Codex
        public void PlayBackgroundSound()
        {
            if (_backgroundClip == null || !isActiveAndEnabled)
            {
                return;
            }

            if (_backgroundSource == null)
            {
                _backgroundSource = gameObject.AddComponent<AudioSource>();
                _backgroundSource.playOnAwake = false;
                _backgroundSource.loop = true;
                _backgroundSource.spatialBlend = 0f;
            }

            ApplyBackgroundVolume();
            if (_backgroundSource.clip != _backgroundClip || !_backgroundSource.isPlaying)
            {
                _backgroundSource.clip = _backgroundClip;
                _backgroundSource.Play();
            }
        }

        // 설정창이나 인스펙터에서 음량을 바꾸면 바로 반영한다.
        private void Update()
        {
            ApplyBackgroundVolume();
        }

        private void ApplyBackgroundVolume()
        {
            if (_backgroundSource != null)
            {
                _backgroundSource.volume = _backgroundVolume * SoundSettings.GetVolume(SoundCategory.Background);
            }
        }

        // *** 공격이 실제로 성공한 시점에 호출한다.
        public void PlayFireSound()
        {
            if (_weaponManager == null || _weaponManager.Weapon == null)
            {
                return;
            }

            FirearmDefinition definition = _weaponManager.Weapon.Definition;
            if (definition == null || definition.FireSound == null || _audioSource == null)
            {
                return;
            }

            _audioSource.PlayOneShot(definition.FireSound, SoundSettings.GetVolume(SoundCategory.Gun));
        }

        // *** 재장전 시작 시 해당 무기에 맞는 함수를 한 번 호출한다.
        public void PlayARReloadSound()
        {
            StartReloadSound(_arReloadSounds, WeaponType.AR);
        }

        public void PlayHGReloadSound()
        {
            StartReloadSound(_handgunReloadSounds, WeaponType.HG);
        }

        // *** 재장전이 취소되는 곳에서 호출하면 남은 단계가 재생되지 않는다.
        public void StopReloadSound()
        {
            if (_reloadSoundRoutine != null)
            {
                StopCoroutine(_reloadSoundRoutine);
                _reloadSoundRoutine = null;
            }
        }

        private void OnDisable()
        {
            StopReloadSound();
            if (_backgroundSource != null)
            {
                _backgroundSource.Stop();
            }
        }

        private void StartReloadSound(ReloadSoundStep[] steps, WeaponType weaponType)
        {
            StopReloadSound();
            if (_weaponManager == null || _weaponManager.Weapon == null || _audioSource == null || steps == null)
            {
                return;
            }

            IFirearm weapon = _weaponManager.Weapon;
            if (weapon.Definition == null || weapon.Definition.GunWeaponType != weaponType)
            {
                return;
            }

            _reloadSoundRoutine = StartCoroutine(PlayReloadSequence(steps, weapon));
        }

        private IEnumerator PlayReloadSequence(ReloadSoundStep[] steps, IFirearm weapon)
        {
            foreach (ReloadSoundStep step in steps)
            {
                if (step == null)
                {
                    continue;
                }

                float elapsed = 0f;
                while (elapsed < step.Delay)
                {
                    if (_weaponManager.Weapon != weapon)
                    {
                        _reloadSoundRoutine = null;
                        yield break;
                    }

                    elapsed += Time.deltaTime;
                    yield return null;
                }

                if (_weaponManager.Weapon != weapon)
                {
                    _reloadSoundRoutine = null;
                    yield break;
                }

                if (step.Clip != null)
                {
                    _audioSource.PlayOneShot(step.Clip, SoundSettings.GetVolume(SoundCategory.Gun));
                }
            }

            _reloadSoundRoutine = null;
        }
    }
}
