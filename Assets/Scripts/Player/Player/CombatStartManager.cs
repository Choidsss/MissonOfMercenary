using UnityEngine;

namespace MIssionOfMercenary
{
    [RequireComponent(typeof(BoxCollider))]
    public class CombatStartManager : MonoBehaviour
    {
        [SerializeField] AStarEnemySpawner _spawner;
        // 이 구역에서 전투가 시작되면 활성화할 스폰 지점.
        [SerializeField] Transform[] _spawnPositions;
        // 실제 플레이어의 최상위 Transform을 연결.
        [SerializeField] Transform _playerRoot;

        public bool HasStarted { get; private set; }

        // 이미 끝낸 전투는 다시 시작하지 않는다.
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
            // 수정: 기존 씬 오브젝트에도 적용되도록 EnterZone만 트리거로 설정.
            GetComponent<BoxCollider>().isTrigger = true;

            if (_spawner == null)
                Debug.LogWarning("[CombatStart] Spawner가 연결되지 않았습니다.", this);
            if (_playerRoot == null)
                Debug.LogWarning("[CombatStart] Player Root가 연결되지 않았습니다.", this);
        }

        // 수정: 기존 물리 충돌 진입은 사용하지 않고 트리거 진입으로 전환.
        // private void OnCollisionEnter(Collision collision)
        // Transform entered = collision.transform;
        private void OnTriggerEnter(Collider other)
        {
            // 수정: 조건 검사 전 로그로 물리 진입 감지와 참조/플레이어 판정 실패를 구분.
            Debug.Log($"[CombatStart] 트리거 진입: {other.name}, 레이어: {LayerMask.LayerToName(other.gameObject.layer)}", this);

            if (HasStarted)
            {
                Debug.Log("[CombatStart] 무시: 이미 시작한 전투 구역입니다.", this);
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
                Debug.Log($"[CombatStart] 무시: '{other.name}'은 지정한 플레이어 '{_playerRoot.name}' 또는 그 자식이 아닙니다.", this);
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
            // 기존 한 명 생성 호출 대신 스포너의 반복 생성 시작.
            // _spawner.EnemySpawnOne();
            Debug.Log("[CombatStart] 플레이어 진입 확인: 전투 스폰을 시작합니다.", this);
            _spawner.StartSpawning();
        }
    }
}
