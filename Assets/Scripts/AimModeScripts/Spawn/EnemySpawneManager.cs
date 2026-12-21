using System.Collections.Generic;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class EnemySpawneManager : MonoBehaviour
    {
        [SerializeField] EnemySpawn _enemySpawn;
        [SerializeField] List<GameObject> _enemyPrefabs = new List<GameObject>();
        [SerializeField, Min(0)] int _initialCount = 3;
        [SerializeField] bool _spawnOnStart = true;

        // *** 매니저는 몇 명을 만들지 결정하고, 실제 배치는 EnemySpawn에 맡긴다.
        void Start()
        {
            if (_spawnOnStart)
            {
                SpawnInitialEnemies();
            }
        }

        // *** 회차 종료 시 이 스포너가 만든 적만 정리한다.
        public void ClearSpawnedEnemies()
        {
            if (_enemySpawn != null)
            {
                _enemySpawn.ClearSpawnedEnemies();
            }
        }

        public void SpawnInitialEnemies()
        {
            if (_enemySpawn == null)
            {
                Debug.LogWarning("Enemy Spawn을 연결해 주세요.", this);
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

            for (int i = 0; i < _initialCount; i++)
            {
                int index = Random.Range(0, availablePrefabs.Count);
                if (_enemySpawn.Spawn(availablePrefabs[index]) == null)
                {
                    break;
                }
            }
        }
    }
}
