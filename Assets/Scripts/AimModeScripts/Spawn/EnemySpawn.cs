using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace MIssionOfMercenary
{
    public class EnemySpawn : MonoBehaviour
    {
        [Header("Spawn Area")]
        [SerializeField] BoxCollider _spawnArea;
        [SerializeField] Collider _ground;
        [SerializeField] Transform _faceTarget;
        [SerializeField, Min(0f)] float _minimumSpacing = 2f;
        [SerializeField, Min(1)] int _positionAttempts = 30;

        readonly List<Transform> _spawnedEnemies = new List<Transform>();

        // *** 영역과 바닥을 이용해 서로 겹치지 않는 적을 한 명 생성한다.
        public GameObject Spawn(GameObject enemyPrefab)
        {
            if (enemyPrefab == null || _spawnArea == null || _ground == null || !_ground.enabled)
            {
                Debug.LogWarning("적 프리팹, 스폰 영역, 활성화된 바닥 Collider를 확인해 주세요.", this);
                return null;
            }

            if (!TryGetSpawnPosition(out Vector3 position))
            {
                Debug.LogWarning("적을 배치할 수 있는 바닥 위치를 찾지 못했습니다.", this);
                return null;
            }

            Quaternion rotation = transform.rotation;
            if (_faceTarget != null)
            {
                Vector3 direction = _faceTarget.position - position;
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.0001f)
                {
                    rotation = Quaternion.LookRotation(direction);
                }
            }

            // *** 비활성 부모 아래에서 AI를 먼저 끈 뒤 활성화한다.
            GameObject staging = new GameObject("Aim Mode Spawn Setup");
            staging.SetActive(false);
            GameObject enemy = Instantiate(enemyPrefab, position, rotation, staging.transform);

            // *** 에임 모드 표적은 한 발에 처치되도록 체력을 1로 설정한다.
            EnemyBodyPart bodyParts = enemy.GetComponent<EnemyBodyPart>();
            if (bodyParts != null)
            {
                bodyParts.UseAimModeHead();
            }

            EnemyHealth enemyHealth = enemy.GetComponent<EnemyHealth>();
            if (enemyHealth != null)
            {
                enemyHealth.SetStartingHealth(1);
            }

            // *** 공격 스크립트의 Start가 실행되지 않으므로 생성 직후 화염을 끈다.
            foreach (SentryEnemyAttack attack in enemy.GetComponentsInChildren<SentryEnemyAttack>(true))
            {
                attack.HideMuzzleFlash();
            }

            DisableBehaviour<EnemyBT>(enemy);
            DisableBehaviour<EnemyChase>(enemy);
            DisableBehaviour<EnemyFindArea>(enemy);
            DisableBehaviour<EnemyCombatController>(enemy);
            DisableBehaviour<EnemyCombattest>(enemy);
            DisableBehaviour<EnemyCombatPosition>(enemy);
            DisableBehaviour<EnemyAttack>(enemy);
            DisableBehaviour<SentryEnemyAttack>(enemy);
            DisableBehaviour<AStarEnemyMover>(enemy);
            DisableBehaviour<EnemyAnimation>(enemy);

            foreach (NavMeshAgent agent in enemy.GetComponentsInChildren<NavMeshAgent>(true))
            {
                agent.enabled = false;
            }

            // *** 기존 테러리스트 Animator의 기본 상태는 Idle이다.
            // 루트 모션을 끄고 기존 애니메이션 컨트롤러와 피격 처리는 유지한다.
            foreach (Animator animator in enemy.GetComponentsInChildren<Animator>(true))
            {
                animator.applyRootMotion = false;
            }

            if (!enemy.activeSelf)
            {
                enemy.SetActive(true);
            }
            enemy.transform.SetParent(null, true);
            Destroy(staging);
            _spawnedEnemies.Add(enemy.transform);
            return enemy;
        }

        // *** 살아남은 적과 보관 중인 스폰 위치를 다음 회차 전에 비운다.
        public void ClearSpawnedEnemies()
        {
            foreach (Transform enemy in _spawnedEnemies)
            {
                if (enemy != null)
                {
                    Destroy(enemy.gameObject);
                }
            }

            _spawnedEnemies.Clear();
        }

        // *** 처치된 표적은 다음 위치 검사에서 제외하고 정리한다.
        public void RemoveSpawnedEnemy(GameObject enemy)
        {
            if (enemy == null)
            {
                return;
            }

            _spawnedEnemies.Remove(enemy.transform);
            Destroy(enemy);
        }

        void DisableBehaviour<T>(GameObject enemy) where T : Behaviour
        {
            foreach (T behaviour in enemy.GetComponentsInChildren<T>(true))
            {
                behaviour.enabled = false;
            }
        }

        bool TryGetSpawnPosition(out Vector3 position)
        {
            position = Vector3.zero;
            _spawnedEnemies.RemoveAll(enemy => enemy == null);

            for (int i = 0; i < _positionAttempts; i++)
            {
                Vector3 local = _spawnArea.center;
                local.x += Random.Range(-0.5f, 0.5f) * _spawnArea.size.x;
                local.z += Random.Range(-0.5f, 0.5f) * _spawnArea.size.z;
                Vector3 sample = _spawnArea.transform.TransformPoint(local);

                float rayStartY = Mathf.Max(_spawnArea.bounds.max.y, _ground.bounds.max.y) + 1f;
                float rayLength = rayStartY - _ground.bounds.min.y + 1f;
                Ray ray = new Ray(new Vector3(sample.x, rayStartY, sample.z), Vector3.down);
                if (!_ground.Raycast(ray, out RaycastHit hit, rayLength))
                {
                    continue;
                }

                bool tooClose = false;
                foreach (Transform enemy in _spawnedEnemies)
                {
                    Vector3 difference = enemy.position - hit.point;
                    difference.y = 0f;
                    if (difference.sqrMagnitude < _minimumSpacing * _minimumSpacing)
                    {
                        tooClose = true;
                        break;
                    }
                }

                if (!tooClose)
                {
                    position = hit.point;
                    return true;
                }
            }

            return false;
        }
    }
}
