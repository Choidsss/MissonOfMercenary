using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class EnemySpawneManager : MonoBehaviour
    {
        [SerializeField] EnemySpawn _enemySpawn;
        [SerializeField] List<GameObject> _enemyPrefabs = new List<GameObject>();
        [SerializeField] bool _spawnOnStart = true;

        EnemyHealth _currentEnemyHealth;
        EnemyBodyPart _currentEnemyBodyPart;
        bool _roundActive;

        public int KillCount { get; private set; }
        public int HeadHits { get; private set; }
        public int BodyHits { get; private set; }
        public int ArmHits { get; private set; }
        public int LegHits { get; private set; }
        public int TotalHits => HeadHits + BodyHits + ArmHits + LegHits;

        void Start()
        {
            if (_spawnOnStart)
            {
                SpawnInitialEnemies();
            }
        }

        // *** 회차마다 결과를 초기화하고 첫 표적 한 명만 생성한다.
        public void SpawnInitialEnemies()
        {
            ClearSpawnedEnemies();
            KillCount = 0;
            HeadHits = 0;
            BodyHits = 0;
            ArmHits = 0;
            LegHits = 0;
            _roundActive = true;
            SpawnNextEnemy();
        }

        public void ClearSpawnedEnemies()
        {
            _roundActive = false;
            StopAllCoroutines();
            UnsubscribeFromEnemy();
            if (_enemySpawn != null)
            {
                _enemySpawn.ClearSpawnedEnemies();
            }
        }

        private void OnDisable()
        {
            ClearSpawnedEnemies();
        }

        private void SpawnNextEnemy()
        {
            if (!_roundActive || _enemySpawn == null)
            {
                return;
            }

            List<GameObject> availablePrefabs = new List<GameObject>();
            foreach (GameObject enemyPrefab in _enemyPrefabs)
            {
                if (enemyPrefab != null)
                {
                    availablePrefabs.Add(enemyPrefab);
                }
            }

            if (availablePrefabs.Count == 0)
            {
                Debug.LogWarning("테러리스트 프리팹을 등록해 주세요.", this);
                return;
            }

            GameObject enemy = _enemySpawn.Spawn(availablePrefabs[Random.Range(0, availablePrefabs.Count)]);
            if (enemy == null)
            {
                return;
            }

            _currentEnemyHealth = enemy.GetComponent<EnemyHealth>();
            _currentEnemyBodyPart = enemy.GetComponent<EnemyBodyPart>();
            if (_currentEnemyHealth == null || _currentEnemyBodyPart == null)
            {
                Debug.LogWarning("에임 모드 적에게 EnemyHealth와 EnemyBodyPart가 필요합니다.", enemy);
                _enemySpawn.RemoveSpawnedEnemy(enemy);
                UnsubscribeFromEnemy();
                return;
            }

            _currentEnemyHealth.Died += HandleEnemyDied;
            _currentEnemyBodyPart.HitRegistered += HandleHit;
        }

        // *** 살아 있는 현재 표적의 부위별 명중만 집계한다.
        private void HandleHit(BodyPart part)
        {
            if (!_roundActive || _currentEnemyHealth == null || _currentEnemyHealth.IsDeath)
            {
                return;
            }

            switch (part)
            {
                case BodyPart.Head:
                    HeadHits++;
                    break;
                case BodyPart.Body:
                    BodyHits++;
                    break;
                case BodyPart.Arms:
                    ArmHits++;
                    break;
                case BodyPart.Legs:
                    LegHits++;
                    break;
            }
        }

        private void HandleEnemyDied(EnemyHealth enemyHealth)
        {
            if (!_roundActive || enemyHealth != _currentEnemyHealth)
            {
                return;
            }

            KillCount++;
            GameObject enemy = enemyHealth.gameObject;
            UnsubscribeFromEnemy();
            _enemySpawn.RemoveSpawnedEnemy(enemy);
            // *** 사망 처리가 끝난 다음 프레임에 다음 표적을 생성한다.
            StartCoroutine(SpawnNextFrame());
        }

        private IEnumerator SpawnNextFrame()
        {
            yield return null;
            SpawnNextEnemy();
        }

        private void UnsubscribeFromEnemy()
        {
            if (_currentEnemyHealth != null)
            {
                _currentEnemyHealth.Died -= HandleEnemyDied;
            }

            if (_currentEnemyBodyPart != null)
            {
                _currentEnemyBodyPart.HitRegistered -= HandleHit;
            }

            _currentEnemyHealth = null;
            _currentEnemyBodyPart = null;
        }
    }
}
