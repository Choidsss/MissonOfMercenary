using UnityEngine;
using System.Collections;

namespace MIssionOfMercenary
{
    public class SoundPlayManager : MonoBehaviour
    {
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

        public void PlayARReloadSound()
        {
            StartReloadSound(_arReloadSounds, WeaponType.AR);
        }

        public void PlayHGReloadSound()
        {
            StartReloadSound(_handgunReloadSounds, WeaponType.HG);
        }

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
