using UnityEngine;
using UnityEngine.AI;

namespace MIssionOfMercenary
{
    public class EnemyCombatController : MonoBehaviour
    {
        Transform _player;
        AStarEnemyMover _mover;
        NavMeshAgent _agent;

        [SerializeField] SentryEnemyAttack _attack;

        //초당 회전하는 각도
        [SerializeField] float _turnSpeed = 180f;
        // 플레이어 방향과 이 각도 이내로 맞춰졌을 때 사격
        [SerializeField] float _fireAngle = 10f;

        bool _isInitialized;

        [Header("Engage While Moving")]
        [SerializeField, Min(0f)] float _engageDistance = 15f;
        [SerializeField, Range(0f, 180f)] float _engageHalfAngle = 70f;
        [SerializeField] Vector3 _sightOffset = new Vector3(0f, 1.5f, 0f);
        [SerializeField] Vector3 _playerSightOffset = Vector3.up;
        [SerializeField] LayerMask _sightObstacleMask = Physics.DefaultRaycastLayers;

        // 추가: 엄폐 도착과 구분되는 교전 상태. 한 번 교전하면 이 자리에서 유지.
        public bool IsEngaging { get; private set; }


        private void Awake()
        {
            _mover = GetComponent<AStarEnemyMover>();
            _agent = GetComponent<NavMeshAgent>();
        }

        public bool Initialize(Transform player)
        {
            _player = player;
            IsEngaging = false;

            _isInitialized = _player != null && _mover != null && _agent != null;

            return _isInitialized;
        }

        //UPdate에서 함수 돌리는거 낭비잖아---나중에 고쳐야지.
        void Update()
        {
            if (!_isInitialized || _player == null)
            {
                return;
            }

            if (!_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
            {
                return;
            }

            // 추가: 이동 중 거리/시야각/장애물 조건을 만족하면 정지하고 교전으로 전환.
            if (!IsEngaging)
            {
                if (_mover.HasArrived)
                    IsEngaging = true;
                else if (_mover.IsMoving && CanEngageWhileMoving() && _mover.PauseMovement())
                    IsEngaging = true;
                else
                    return;
            }
            _agent.updateRotation = false;

            FacePlayer(); //Player를 바라봄
            TryAttackPlayer(); //그 상태에서 공격요청
        }

        bool CanEngageWhileMoving()
        {
            Vector3 origin = transform.position + _sightOffset;
            Vector3 sight = _player.position + _playerSightOffset - origin;
            float distance = sight.magnitude;
            if (distance > _engageDistance) return false;

            Vector3 horizontal = _player.position - transform.position;
            horizontal.y = 0f;
            if (horizontal.sqrMagnitude > 0.001f &&
                Vector3.Angle(transform.forward, horizontal) > _engageHalfAngle)
                return false;
            if (distance < 0.001f) return true;

            // 추가: 자기 몸/플레이어/트리거/탄환/무기는 시야 장애물에서 제외.
            int mask = _sightObstacleMask.value &
                ~LayerMask.GetMask("Ignore Raycast", "EnemyAmmo", "Weapons", "Effects");
            foreach (RaycastHit hit in Physics.RaycastAll(origin, sight / distance,
                distance, mask, QueryTriggerInteraction.Ignore))
            {
                Transform obstacle = hit.collider.transform;
                if (obstacle == transform || obstacle.IsChildOf(transform)) continue;
                if (obstacle == _player || obstacle.IsChildOf(_player)) continue;
                return false;
            }
            return true;
        }

        void FacePlayer()
        {
            Vector3 direction = _player.position - transform.position;
            direction.y = 0;

            if(direction.sqrMagnitude < 0.001f)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(direction);

            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation.normalized, _turnSpeed * Time.deltaTime);

        }

        void TryAttackPlayer()
        {
            if (_attack == null || !_attack.isActiveAndEnabled)
            {
                return;
            }

            Vector3 direction = _player.position - transform.position;
            // ?섏젙: 洹쇨굅由??믪씠 李⑥씠濡?諛쒖궗媛 李⑤떒?섏? ?딅룄濡??뚯쟾怨?媛숈? ?섑룊 媛곷룄濡??먯젙.
            direction.y = 0f;

            if (direction.sqrMagnitude < 0.001f)
            {
                return;
            }

            float angle = Vector3.Angle(transform.forward, direction);

            if (angle > _fireAngle)
            {
                return;
            }

        // _attack.Attack(_player.position, _player);
            _attack.Attack(_player.position);
        }
    }
}
