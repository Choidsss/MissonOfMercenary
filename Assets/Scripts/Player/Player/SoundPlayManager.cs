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
        [Header("Reload Sounds")]
        [SerializeField] ReloadSoundStep[] _arReloadSounds;
        [SerializeField] ReloadSoundStep[] _handgunReloadSounds;

        Coroutine _reloadSoundRoutine;

        private void Awake()
        {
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

            _audioSource.PlayOneShot(definition.FireSound);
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
                    _audioSource.PlayOneShot(step.Clip);
                }
            }

            _reloadSoundRoutine = null;
        }
    }
}
