using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace MIssionOfMercenary
{
    public class EnemyPatrolNode : BTNode
    {
        private readonly IReadOnlyList<Transform> _patrolPoints;
        private readonly Transform[] _wayPoints;
        private readonly NavMeshAgent _nav;
        private readonly float _speed;
        private readonly AStarRouteFollower _route;
        private readonly System.Action _onPatrol;
        private int _wayPointIndex;
        private bool _isForward = true;

        public EnemyPatrolNode(NavMeshAgent nav, float patrolSpeed, IReadOnlyList<Transform> patrolPoints,
            Transform[] wayPoints, AStarRouteFollower route = null, System.Action onPatrol = null)
        {
            _nav = nav;
            _speed = patrolSpeed;
            _patrolPoints = patrolPoints;
            _wayPoints = wayPoints;
            _route = route;
            _onPatrol = onPatrol;
        }

        public override State Evaluate()
        {
            if (_nav == null || !_nav.isActiveAndEnabled || !_nav.isOnNavMesh)
            {
                return State.Failure;
            }

            IReadOnlyList<Transform> points = _patrolPoints != null && _patrolPoints.Count > 0
                ? _patrolPoints : _wayPoints;
            int count = points != null ? points.Count : 0;
            if (count == 0 || _wayPointIndex >= count)
            {
                return State.Failure;
            }

            if (points[_wayPointIndex] == null)
            {
                return State.Failure;
            }
            Vector3 target = points[_wayPointIndex].position;

            bool arrived;
            if (_route != null)
            {
                AStarRouteState state = _route.Tick("patrol", target, _speed);
                if (state == AStarRouteState.Failed)
                {
                    return State.Failure;
                }
                arrived = state == AStarRouteState.Arrived;
            }
            else
            {
                _nav.isStopped = false;
                _nav.updateRotation = true;
                _nav.speed = _speed;
                if (!_nav.SetDestination(target))
                {
                    return State.Failure;
                }
                arrived = !_nav.pathPending && _nav.pathStatus == NavMeshPathStatus.PathComplete &&
                    _nav.remainingDistance <= Mathf.Max(_nav.stoppingDistance, 0.2f);
            }

            _onPatrol?.Invoke();

            if (arrived && count > 1)
            {
                if (_wayPointIndex == count - 1)
                {
                    _isForward = false;
                }
                else if (_wayPointIndex == 0)
                {
                    _isForward = true;
                }
                _wayPointIndex += _isForward ? 1 : -1;
            }
            return State.Running;
        }
    }
}
