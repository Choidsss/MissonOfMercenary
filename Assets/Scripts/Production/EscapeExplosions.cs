using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MIssionOfMercenary
{
    // 컨테이너 주변을 폭발시켜 길을 막는 연출을 만들고, 연출이 끝나면 지정한 위치 중 무작위로 폭발을 일으킨다.
    public class EscapeExplosions : MonoBehaviour
    {
        [Header("Explosion")]
        [SerializeField] List<GameObject> _explosionPrefabs = new List<GameObject>();
        [SerializeField, Min(0.1f)] float _explosionScale = 1f;
        [SerializeField, Min(0.1f)] float _lifeTime = 8f;

        [Header("Explosion Sound")]
        [SerializeField] AudioClip _explosionSound;
        // 1이 원본 크기이고, 2면 근처에서 총소리의 약 1.5배로 들린다.
        [SerializeField, Range(0f, 4f)] float _loudness = 2f;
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

        // 컨테이너 주변의 폭발 위치. 이 폭발에 밀려 컨테이너가 떨어지며 길을 막는다.
        [Header("Container Collapse")]
        [SerializeField] List<Transform> _collapsePoints = new List<Transform>();
        [SerializeField, Min(0f)] float _collapseDelay = 28f / 60f;

        // 플레이어 근처의 지점 중 하나를 무작위로 골라 계속 터트린다.
        [Header("Escape")]
        [SerializeField] List<Transform> _escapePoints = new List<Transform>();
        [SerializeField, Min(0f)] float _firstDelay = 0.5f;
        [SerializeField, Min(0.1f)] float _interval = 2f;
        [SerializeField, Min(1f)] float _nearDistance = 45f;
        [SerializeField] DialogueTrigger _stopTrigger;

        const int MIN_CANDIDATE_COUNT = 2;

        readonly List<Transform> _candidates = new List<Transform>();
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

        // 탈출 도중의 저장에서 이어 하면 컨테이너 연출이 다시 나오지 않으므로 여기서 폭발을 이어간다.
        private IEnumerator Start()
        {
            // 저장된 진행 상태가 모두 복원될 때까지 기다린다.
            yield return null;

            bool isEscaping = TryGetComponent(out DialogueTrigger startTrigger) && startTrigger.HasTriggered;
            bool isEnding = _stopTrigger != null && _stopTrigger.HasTriggered;
            if (isEscaping && !isEnding && _routine == null)
            {
                BeginEscape();
            }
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
                // 여러 곳이 동시에 터지므로 소리 크기를 나눈다.
                Explode(point, _loudness / _collapsePoints.Count);
            }

            _routine = null;
        }

        private IEnumerator EscapeRoutine()
        {
            yield return new WaitForSeconds(_firstDelay);

            Transform point = null;
            while (true)
            {
                point = GetNearbyPoint(point);
                if (Explode(point, _loudness))
                {
                    AffectPlayer(point.position);
                }

                yield return new WaitForSeconds(_interval);
            }
        }

        // 플레이어 근처 지점 중 바로 전에 터진 곳을 빼고 무작위로 고른다.
        private Transform GetNearbyPoint(Transform previousPoint)
        {
            _candidates.Clear();
            foreach (Transform point in _escapePoints)
            {
                if (point != null) _candidates.Add(point);
            }

            PlayerHealth player = FindPlayer();
            if (player != null)
            {
                Vector3 center = player.transform.position;
                _candidates.Sort((a, b) => (a.position - center).sqrMagnitude.CompareTo((b.position - center).sqrMagnitude));

                // 근처에 지점이 부족하면 가장 가까운 지점들을 사용해 폭발이 끊기지 않게 한다.
                int count = Mathf.Min(MIN_CANDIDATE_COUNT, _candidates.Count);
                while (count < _candidates.Count && Vector3.Distance(_candidates[count].position, center) <= _nearDistance)
                {
                    count++;
                }

                _candidates.RemoveRange(count, _candidates.Count - count);
            }

            if (_candidates.Count > 1)
            {
                _candidates.Remove(previousPoint);
            }

            return _candidates.Count > 0 ? _candidates[Random.Range(0, _candidates.Count)] : null;
        }

        private PlayerHealth FindPlayer()
        {
            if (_playerHealth == null)
            {
                _playerHealth = FindFirstObjectByType<PlayerHealth>();
            }

            return _playerHealth;
        }

        private bool Explode(Transform point, float loudness)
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
            PlaySound(explosion, loudness);
            Destroy(explosion, _lifeTime);
            return true;
        }

        private void AffectPlayer(Vector3 explosionPosition)
        {
            PlayerHealth player = FindPlayer();
            if (player == null || player.CurrentHealth <= 0)
            {
                return;
            }

            float distance = Vector3.Distance(player.transform.position, explosionPosition);
            if (distance < _damageRadius)
            {
                player.PlayerChangeHealth(Mathf.CeilToInt(_maxDamage * (1f - distance / _damageRadius)));
            }

            // 피격 흔들림이 폭발 흔들림을 덮어쓰지 않도록 피해를 준 다음에 흔든다.
            if (player.CurrentHealth > 0 && player.TryGetComponent(out CameraShaker cameraShaker))
            {
                float strength = Mathf.Lerp(1f, _minShakeStrength, distance / _shakeDistance);
                cameraShaker.StartShake(_shakeProfile, strength);
            }
        }

        // AudioSource 하나의 음량은 1을 넘을 수 없으므로, 더 크게 낼 때는 여러 개를 겹쳐 재생한다.
        private void PlaySound(GameObject explosion, float loudness)
        {
            if (_explosionSound == null || loudness <= 0f)
            {
                return;
            }

            int count = Mathf.CeilToInt(loudness);
            for (int i = 0; i < count; i++)
            {
                AudioSource source = explosion.AddComponent<AudioSource>();
                source.clip = _explosionSound;
                source.volume = loudness / count * SoundSettings.GetVolume(SoundCategory.Effect);
                source.priority = 0;
                source.dopplerLevel = 0f;
                source.spatialBlend = 1f;
                // 근처 폭발은 거리로 작아지지 않게 한다.
                source.minDistance = _nearDistance;
                source.maxDistance = Mathf.Max(_soundDistance, _nearDistance + 1f);
                source.Play();
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            foreach (Transform point in _collapsePoints)
            {
                if (point != null) Gizmos.DrawWireSphere(point.position, 1.5f);
            }

            // 탈출 폭발의 피해 반경을 보여준다.
            Gizmos.color = Color.yellow;
            foreach (Transform point in _escapePoints)
            {
                if (point == null) continue;
                Gizmos.DrawWireSphere(point.position, _damageRadius);
            }
        }

#if UNITY_EDITOR
        const string PREFAB_FOLDER = "Assets/Mirza Beig/Cinematic Explosions FREE/Prefabs/Explosions/";
        const string SOUND_PATH = "Assets/Plugins_DS/FreeWeaponSFX_v1.1/GrenadeLauncher/sfx_wpn_gl_explosion.wav";

        const string SHAKE_PROFILE_PATH = "Assets/SO/CameraShakerEscape.asset";

        // 컴포넌트를 처음 추가할 때 기본 프리팹, 소리, 흔들림 SO, 멈추는 지점을 채운다.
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
        }
#endif
    }
}