using UnityEngine;

namespace MIssionOfMercenary
{
    [RequireComponent(typeof(BoxCollider))]
    public class CombatStartManager : MonoBehaviour
    {
        [SerializeField] AStarEnemySpawner _spawner;
        [SerializeField] Transform[] _spawnPositions;
        [SerializeField] Transform _playerRoot;

        public bool HasStarted { get; private set; }

        public void RestoreCompleted()
        {
            HasStarted = true;
        }

        void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        void Awake()
        {
            GetComponent<BoxCollider>().isTrigger = true;

            if (_spawner == null)
                Debug.LogWarning("[CombatStart] Spawner가 연결되지 않았습니다.", this);
            if (_playerRoot == null)
                Debug.LogWarning("[CombatStart] Player Root가 연결되지 않았습니다.", this);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (HasStarted)
            {
                return;
            }

            if (_spawner == null || _playerRoot == null)
            {
                Debug.LogWarning("[CombatStart] 시작 중단: Spawner 또는 Player Root 연결을 확인하세요.", this);
                return;
            }

            Transform entered = other.transform;
            if (entered != _playerRoot && !entered.IsChildOf(_playerRoot))
            {
                return;
            }

            if (_spawnPositions == null || _spawnPositions.Length == 0)
            {
                Debug.LogWarning("[CombatStart] 시작 중단: 활성화할 스폰 지점이 없습니다.", this);
                return;
            }

            _spawner.DisableAllSpawnPositions();

            bool activated = false;
            foreach (Transform position in _spawnPositions)
            {
                if (_spawner.SetSpawnPositionEnabled(position, true))
                    activated = true;
            }

            if (!activated)
            {
                Debug.LogWarning("[CombatStart] 시작 중단: 스포너에 등록된 유효한 지점이 없습니다.", this);
                return;
            }

            HasStarted = true;
            _spawner.StartSpawning();
        }
    }
}
