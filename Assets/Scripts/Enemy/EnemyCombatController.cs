using UnityEngine;
using UnityEngine.AI;

namespace MIssionOfMercenary
{
    public class EnemyCombatController : MonoBehaviour
    {
        const int SIGHT_HIT_CAPACITY = 32;

        readonly RaycastHit[] _sightHits = new RaycastHit[SIGHT_HIT_CAPACITY];
        int _sightMask;

        Transform _player;
        AStarEnemyMover _mover;
        NavMeshAgent _agent;

        [SerializeField] SentryEnemyAttack _attack;

        [SerializeField] float _turnSpeed = 180f;
        [SerializeField] float _fireAngle = 10f;

        bool _isInitialized;

        [Header("Engage While Moving")]
        [SerializeField, Min(0f)] float _engageDistance = 15f;
        [SerializeField, Range(0f, 180f)] float _engageHalfAngle = 70f;
        [SerializeField] Vector3 _sightOffset = new Vector3(0f, 1.5f, 0f);
        [SerializeField] Vector3 _playerSightOffset = Vector3.up;
        [SerializeField] LayerMask _sightObstacleMask = Physics.DefaultRaycastLayers;

        public bool IsEngaging { get; private set; }

        private void Awake()
        {
            _mover = GetComponent<AStarEnemyMover>();
            _agent = GetComponent<NavMeshAgent>();
            _sightMask = _sightObstacleMask.value &
                ~LayerMask.GetMask("Ignore Raycast", "EnemyAmmo", "Weapons", "Effects");
        }

        public bool Initialize(Transform player)
        {
            _player = player;
            IsEngaging = false;

            _isInitialized = _player != null && _mover != null && _agent != null;

            return _isInitialized;
        }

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

            FacePlayer();
            TryAttackPlayer();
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

            int hitCount = Physics.RaycastNonAlloc(origin, sight / distance, _sightHits,
                distance, _sightMask, QueryTriggerInteraction.Ignore);
            if (hitCount == SIGHT_HIT_CAPACITY) return false;

            for (int i = 0; i < hitCount; i++)
            {
                Transform obstacle = _sightHits[i].collider.transform;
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

            _attack.Attack(_player.position);
        }
    }
}
