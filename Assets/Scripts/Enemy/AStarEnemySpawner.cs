using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine;
using UnityEngine.AI;
using System;

namespace MIssionOfMercenary
{
    public enum EnemyType
    {
        Terrorrist1,
        Terrorrist2,
        Terrorrist3
    }

    public class SpawnedEnemy
    {
        EnemyType _enemyType;
        AStarEnemyMover _mover;
        int _coveredIndex;

        public EnemyType TypeOfEnemy { get { return _enemyType; } }
        public AStarEnemyMover Mover { get { return _mover; } }
        public int CoveredIndex { get { return _coveredIndex; } }

        public SpawnedEnemy(EnemyType type, AStarEnemyMover mover, int coveredIndex)
        {
            _enemyType = type;
            _mover = mover;
            _coveredIndex = coveredIndex;
        }
    }

    public class AStarEnemySpawner : MonoBehaviour
    {
        public event Action SpawningStarted;
        public Action<EnemyHealth> EnemySpawned;

        public int TotalCount { get {return _totalCount; } }

        private List<SpawnedEnemy> _spawnedEnemies = new List<SpawnedEnemy>();
        private Dictionary<Transform, bool> _spawnPositionDic = new Dictionary<Transform, bool>();

        [Header("For Find Player")]
        [SerializeField]
        private Transform _player;

        [Header("Enemy Move To Cover Position")]
        [SerializeField]
        private List<Transform> EnemyCoverPosition = new List<Transform>();

        [SerializeField] NavMeshAgent[] _enemyPrefabs;
        [SerializeField] AStarGrid _grid;
        [SerializeField, Min(1)] int _totalCount = 1;
        [SerializeField, Min(0.1f)] float _spawnInterval = 2f;
        [SerializeField, Min(0.01f)] float _spawnSampleDistance = 1f;
        [SerializeField] bool _spawnOnStart = true;

        [Header("Dialogue After Clear")]
        [SerializeField] DialoguePlayer _clearDialoguePlayer;
        [SerializeField] DialogueSequence _clearDialogue;

        [Header("Spawn Position List")]
        [SerializeField] Transform[] _spawnPositionList;

        bool[] _didCovered;

        int _currentSpawnCount;
        bool _isSpawning;
        bool _isCleared;
        bool _clearDialoguePlayedByMission;

        public void NotifyMissionDialoguePlayed()
        {
            _clearDialoguePlayedByMission = true;
        }

        private void Awake()
        {
            _didCovered = new bool[EnemyCoverPosition != null ? EnemyCoverPosition.Count : 0];
            AddSpawnPositionToDictionary();
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            _isSpawning = false;
        }

        private void Update()
        {
            if (_isCleared || _currentSpawnCount < _totalCount)
            {
                return;
            }

            ReleaseDeadEnemies();
            if (_spawnedEnemies.Count != 0)
            {
                return;
            }

            _isCleared = true;
            TryPlayClearDialogue(null);
        }

        public bool TryPlayClearDialogue(Action onCompleted)
        {
            if (_clearDialoguePlayedByMission || _clearDialoguePlayer == null || !_clearDialoguePlayer.isActiveAndEnabled ||
                _clearDialogue == null || _clearDialogue.Lines.Count == 0)
            {
                return false;
            }

            _clearDialoguePlayedByMission = true;
            _clearDialoguePlayer.Play(_clearDialogue, onCompleted);
            return true;
        }

        public void StartSpawning()
        {
            if(_isSpawning || _currentSpawnCount >= _totalCount)
            {
                return;
            }

            SpawningStarted?.Invoke();
            StartCoroutine(SpawnOneRoutine());
        }

        void AddSpawnPositionToDictionary()
        {
            if (_spawnPositionList == null) return;
            for(int i = 0;i < _spawnPositionList.Length;i++)
            {
                Transform point = _spawnPositionList[i];
                if (point != null) _spawnPositionDic[point] = false;
            }
        }

        int FindEmptySpawnIndex()
        {
            if (EnemyCoverPosition == null || _didCovered == null) return -1;
            for (int i = 0;i < EnemyCoverPosition.Count; i++)
            {
                if (i >= _didCovered.Length) return -1;
                if (!_didCovered[i] && EnemyCoverPosition[i] != null)
                {
                    return i;
                }
            }

            return -1;
        }

        public void EnemySpawnOne()
        {
            if (_grid == null)
            {
                Debug.LogWarning("[Spawner] 스폰 중단: AStarGrid가 연결되지 않았습니다.", this);
                return;
            }
            if (EnemyCoverPosition == null || EnemyCoverPosition.Count == 0)
            {
                Debug.LogWarning("[Spawner] 스폰 중단: 엄폐 위치가 등록되지 않았습니다.", this);
                return;
            }
            if (_didCovered == null || _didCovered.Length != EnemyCoverPosition.Count)
            {
                Debug.LogWarning("[Spawner] 스폰 중단: 엄폐 예약 배열이 초기화되지 않았거나 실행 중 엄폐 목록 크기가 변경됐습니다.", this);
                return;
            }
            int reserve = FindEmptySpawnIndex();

            if(reserve < 0)
            {
                Debug.LogWarning("[Spawner] 스폰 중단: 비어 있는 유효한 엄폐 위치가 없습니다.", this);
                return;
            }

            if (!TryGetSpawnPosition(out Vector3 spawnPosition))
            {
                return;
            }

            if (_enemyPrefabs == null || _enemyPrefabs.Length == 0)
            {
                Debug.LogWarning("[Spawner] 스폰 중단: 적 프리팹 배열이 비어 있습니다.", this);
                return;
            }
            int index = UnityEngine.Random.Range(0, _enemyPrefabs.Length);

            if(_enemyPrefabs[index] == null)
            {
                Debug.LogWarning($"[Spawner] 스폰 중단: 프리팹 배열의 {index}번 항목이 비어 있습니다.", this);
                return;
            }

            if (_currentSpawnCount >= _totalCount)
            {
                Debug.LogWarning("이미 설정했던 만큼 적을 생성하였습니다");
                return;
            }

            NavMeshQueryFilter filter = new NavMeshQueryFilter
            {
                agentTypeID = _enemyPrefabs[index].agentTypeID,
                areaMask = _enemyPrefabs[index].areaMask
            };
            if (!NavMesh.SamplePosition(spawnPosition, out NavMeshHit hit,
                Mathf.Max(0.01f, _spawnSampleDistance), filter))
            {
                Debug.LogWarning($"[Spawner] 스폰 중단: {spawnPosition} 주변에 '{_enemyPrefabs[index].name}'의 Agent 타입/영역에 맞는 NavMesh가 없습니다.", this);
                return;
            }
            spawnPosition = hit.position;
            _didCovered[reserve] = true;

            NavMeshAgent enemy = Instantiate(_enemyPrefabs[index], spawnPosition, Quaternion.identity);
            EnemyCombatController combat = enemy.GetComponent<EnemyCombatController>();

            if (combat != null)
            {
                combat.Initialize(_player);
            }

            AStarEnemyMover mover = enemy.GetComponent<AStarEnemyMover>();

            if (mover == null)
            {
                Debug.LogWarning($"[Spawner] 생성 취소: '{enemy.name}'에 AStarEnemyMover가 없습니다. 엄폐 {reserve}번 예약을 해제합니다.", this);
                _didCovered[reserve] = false;
                Destroy(enemy.gameObject);
                return;
            }
            if(!mover.MoveTo(_grid, EnemyCoverPosition[reserve].position))
            {
                Debug.LogWarning($"[Spawner] 생성 취소: '{enemy.name}'의 엄폐 {reserve}번 이동 요청에 실패했습니다. Mover 로그를 확인하세요. 예약을 해제합니다.", this);
                _didCovered[reserve] = false;
                Destroy(enemy.gameObject);
                return;
            }

            EnemyType type = (EnemyType)index;

            SpawnedEnemy spawnedEnemy = new SpawnedEnemy(type, mover, reserve);
            
            _spawnedEnemies.Add(spawnedEnemy);

            _currentSpawnCount++;

            EnemyHealth health = enemy.GetComponent<EnemyHealth>();

            if(health != null)
            {
                EnemySpawned?.Invoke(health);
            }
            else
            {
                Debug.LogWarning($"{enemy.name} 에 EnemyHelath가 없습니다", enemy);
            }
        }

        bool TryGetSpawnPosition(out Vector3 position)
        {
            position = Vector3.zero;

            if (_spawnPositionList == null || _spawnPositionList.Length == 0)
            {
                Debug.LogWarning("[Spawner] 스폰 중단: 스폰 지점 배열이 비어 있습니다.", this);
                return false;
            }

            foreach (Transform point in _spawnPositionList)
            {
                if (point == null)
                {
                    continue;
                }

                if (_spawnPositionDic.TryGetValue(point, out bool enable) && enable)
                {
                    position = point.position;
                    position.y = 38f;
                    return true;
                }
            }

            Debug.LogWarning("[Spawner] 스폰 중단: 등록된 유효한 스폰 지점 중 활성화(true)된 곳이 없습니다.", this);
            return false;
        }

        public void DisableAllSpawnPositions()
        {
            var positions = new List<Transform>(_spawnPositionDic.Keys);
            foreach (Transform position in positions)
                _spawnPositionDic[position] = false;
        }

        public bool SetSpawnPositionEnabled(Transform position, bool enabled)
        {
            if (position == null || !_spawnPositionDic.ContainsKey(position))
            {
                Debug.LogWarning("스포너에 등록되지 않은 스폰 지점입니다.", this);
                return false;
            }

            _spawnPositionDic[position] = enabled;
            return true;
        }

        void ReleaseDeadEnemies()
        {
            for (int i = _spawnedEnemies.Count - 1;i >= 0;i--)
            {
                SpawnedEnemy enemy = _spawnedEnemies[i];

                bool shouldRelease = enemy.Mover == null;

                if (!shouldRelease)
                {
                    EnemyHealth health = enemy.Mover.GetComponent<EnemyHealth>();
                    shouldRelease = health != null && health.IsDeath;
                }

                if (!shouldRelease)
                {
                    continue;
                }

                _didCovered[enemy.CoveredIndex] = false;
                _spawnedEnemies.RemoveAt(i);
            }
        }

        IEnumerator SpawnOneRoutine()
        {
            _isSpawning = true;

            while (_currentSpawnCount < _totalCount)
            {
                ReleaseDeadEnemies();

                if(FindEmptySpawnIndex() >= 0)
                {
                    int previousCount = _currentSpawnCount;

                    EnemySpawnOne();

                    if (previousCount == _currentSpawnCount)
                    {
                        Debug.LogWarning(
                    "[Spawner] 생성에 실패했습니다. 원인을 수정한 뒤 다시 시작하세요.",
                    this);
                        break;
                    }
                }

                yield return new WaitForSeconds(Mathf.Max(0.1f, _spawnInterval));
            }

            _isSpawning = false;
        }
    }
}
