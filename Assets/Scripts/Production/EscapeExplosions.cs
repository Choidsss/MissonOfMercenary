using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MIssionOfMercenary
{
    // 컨테이너가 무너질 때 폭발시키고, 연출이 끝나면 지정한 위치에서 차례대로 폭발을 일으킨다.
    public class EscapeExplosions : MonoBehaviour
    {
        [Header("Explosion")]
        [SerializeField] List<GameObject> _explosionPrefabs = new List<GameObject>();
        [SerializeField, Min(0.1f)] float _explosionScale = 1f;
        [SerializeField, Min(0.1f)] float _lifeTime = 8f;

        [Header("Explosion Sound")]
        [SerializeField] AudioClip _explosionSound;
        [SerializeField, Range(0f, 1f)] float _volume = 1f;
        [SerializeField, Min(1f)] float _soundDistance = 150f;

        // 폭발 중심에서 최대 피해를 주고, 반경 끝으로 갈수록 줄어든다.
        [Header("Player Damage")]
        [SerializeField, Min(0f)] float _damageRadius = 6f;
        [SerializeField, Min(0)] int _maxDamage = 40;

        // 폭발 위치에서 멀수록 약하게 흔들고, 거리 밖에서도 최소 세기만큼은 흔든다.
        [Header("Main Camera Shake")]
        [SerializeField] CameraShakerEditor _shakeProfile;
        [SerializeField, Min(0.1f)] float _shakeDistance = 40f;
        [SerializeField, Range(0f, 1f)] float _minShakeStrength = 0.3f;

        [Header("Container Collapse")]
        [SerializeField] List<Transform> _collapsePoints = new List<Transform>();
        [SerializeField, Min(0f)] float _collapseDelay = 28f / 60f;

        // 리스트의 위에서부터 순서대로 하나씩 터진다.
        [Header("Escape")]
        [SerializeField] List<Transform> _escapePoints = new List<Transform>();
        [SerializeField, Min(0f)] float _firstDelay = 0.5f;
        [SerializeField, Min(0.1f)] float _interval = 2f;
        [SerializeField] bool _isLooping = true;
        [SerializeField] DialogueTrigger _stopTrigger;

        Coroutine _routine;
        PlayerHealth _playerHealth;

        private void OnEnable()
        {
            if (_stopTrigger != null)
            {
                _stopTrigger.DialogueStarted += StopExplosions;
            }
        }

        private void OnDisable()
        {
            if (_stopTrigger != null)
            {
                _stopTrigger.DialogueStarted -= StopExplosions;
            }

            StopExplosions();
        }

        public void PlayCollapse()
        {
            StopExplosions();
            _routine = StartCoroutine(CollapseRoutine());
        }

        public void BeginEscape()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            StopExplosions();
            _routine = StartCoroutine(EscapeRoutine());
        }

        public void StopExplosions()
        {
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }
        }

        private IEnumerator CollapseRoutine()
        {
            yield return new WaitForSeconds(_collapseDelay);

            foreach (Transform point in _collapsePoints)
            {
                Explode(point);
            }

            _routine = null;
        }

        private IEnumerator EscapeRoutine()
        {
            yield return new WaitForSeconds(_firstDelay);

            int index = 0;
            while (index < _escapePoints.Count)
            {
                if (Explode(_escapePoints[index]))
                {
                    AffectPlayer(_escapePoints[index].position);
                }

                index++;

                if (_isLooping && index >= _escapePoints.Count)
                {
                    index = 0;
                }

                yield return new WaitForSeconds(_interval);
            }

            _routine = null;
        }

        private bool Explode(Transform point)
        {
            if (point == null || _explosionPrefabs.Count == 0)
            {
                return false;
            }

            GameObject prefab = _explosionPrefabs[Random.Range(0, _explosionPrefabs.Count)];
            if (prefab == null)
            {
                return false;
            }

            GameObject explosion = Instantiate(prefab, point.position, point.rotation);
            explosion.transform.localScale *= _explosionScale;
            PlaySound(explosion);
            Destroy(explosion, _lifeTime);
            return true;
        }

        private void AffectPlayer(Vector3 explosionPosition)
        {
            if (_playerHealth == null)
            {
                _playerHealth = FindFirstObjectByType<PlayerHealth>();
            }

            if (_playerHealth == null || _playerHealth.CurrentHealth <= 0)
            {
                return;
            }

            float distance = Vector3.Distance(_playerHealth.transform.position, explosionPosition);

            if (_playerHealth.TryGetComponent(out CameraShaker cameraShaker))
            {
                float strength = Mathf.Lerp(1f, _minShakeStrength, distance / _shakeDistance);
                cameraShaker.StartShake(_shakeProfile, strength);
            }

            if (distance < _damageRadius)
            {
                _playerHealth.PlayerChangeHealth(Mathf.CeilToInt(_maxDamage * (1f - distance / _damageRadius)));
            }
        }

        private void PlaySound(GameObject explosion)
        {
            if (_explosionSound == null)
            {
                return;
            }

            AudioSource source = explosion.AddComponent<AudioSource>();
            source.clip = _explosionSound;
            source.volume = _volume;
            source.spatialBlend = 1f;
            source.minDistance = _soundDistance * 0.1f;
            source.maxDistance = _soundDistance;
            source.Play();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            foreach (Transform point in _collapsePoints)
            {
                if (point != null) Gizmos.DrawWireSphere(point.position, 1.5f);
            }

            // 터지는 순서를 선으로 이어서 보여준다.
            Gizmos.color = Color.yellow;
            Transform previous = null;
            foreach (Transform point in _escapePoints)
            {
                if (point == null) continue;
                Gizmos.DrawWireSphere(point.position, _damageRadius);
                if (previous != null) Gizmos.DrawLine(previous.position, point.position);
                previous = point;
            }
        }

#if UNITY_EDITOR
        const string PREFAB_FOLDER = "Assets/Mirza Beig/Cinematic Explosions FREE/Prefabs/Explosions/";
        const string SOUND_PATH = "Assets/Plugins_DS/FreeWeaponSFX_v1.1/GrenadeLauncher/sfx_wpn_gl_explosion.wav";

        const string SHAKE_PROFILE_PATH = "Assets/SO/CameraShakerEscape.asset";

        // 컴포넌트를 처음 추가할 때 기본 프리팹, 소리, 컨테이너 위치를 채운다.
        private void Reset()
        {
            _explosionPrefabs.Clear();
            for (int i = 1; i <= 4; i++)
            {
                GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFAB_FOLDER}Explosion FREE {i} Variant.prefab");
                if (prefab != null) _explosionPrefabs.Add(prefab);
            }

            _explosionSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(SOUND_PATH);
            _shakeProfile = UnityEditor.AssetDatabase.LoadAssetAtPath<CameraShakerEditor>(SHAKE_PROFILE_PATH);

            foreach (DialogueTrigger trigger in FindObjectsByType<DialogueTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (trigger.name == "End") _stopTrigger = trigger;
            }

            _collapsePoints.Clear();
            foreach (Transform item in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                // 연출 화면의 좌우에 쌓인 컨테이너 더미의 아래쪽 컨테이너.
                if (item.name == "Container2 (17)_Drop" || item.name == "Container3 (27)_Drop") _collapsePoints.Add(item);
            }
        }
#endif
    }
}