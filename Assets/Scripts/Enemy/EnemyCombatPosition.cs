using UnityEngine;
using UnityEngine.AI;

namespace MIssionOfMercenary
{
    public class EnemyCombatPosition : MonoBehaviour
    {
        [SerializeField] NavMeshAgent _agent;
        [SerializeField] Transform _firePoint;

        public bool HasArrived { get; private set; }

        bool _isMoveing = false;

        private void Update()
        {
            TestEnemyMoveInUpdate();
        }

        public bool MoveToFirePoint()
        {
            HasArrived = false;
            _isMoveing = false;

            if(_agent == null || _firePoint == null)
            {
                return false;
            }

            if(!_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
            {
                return false;
            }

            _agent.isStopped = false;
            _agent.updateRotation = true;

            _isMoveing = _agent.SetDestination(_firePoint.position);

            if (!_isMoveing)
            {
                _agent.isStopped = true;
            }

            return _isMoveing;
        }

        void TestEnemyMoveInUpdate()
        {
            if (!_isMoveing) { return; }

            if(_agent == null || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
            {
                _isMoveing = false;
                return;
            }

            if (_agent.pathPending)
            {
                return;
            }

            if (_agent.pathStatus != NavMeshPathStatus.PathComplete)
            {
                _agent.isStopped = true;
                _agent.ResetPath();
                _isMoveing = false;

                Debug.LogWarning("FirePoint까지 도달 가능한 경로가 없습니다.", this);
                return;
            }

            float arrivalDistance = Mathf.Max(_agent.stoppingDistance, 0.1f);

            if (_agent.remainingDistance > arrivalDistance)
            {
                return;
            }

            _agent.isStopped = true;
            _agent.ResetPath();

            _isMoveing = false;
            HasArrived = true;
        }

        public void SetFirePosition(Transform firePoint)
        {
            _firePoint = firePoint;
        }
    }
}
