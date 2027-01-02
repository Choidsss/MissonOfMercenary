using UnityEngine;
using UnityEngine.AI;

namespace MIssionOfMercenary
{
    public class ChaseToPlayerNode : BTNode
    {
        EnemyAttack _enemyAttack;
        EnemyAnimation _enemyAnimation;
        EnemyFindArea _findArea;
        NavMeshAgent _nav;
        readonly AStarRouteFollower _route;
        readonly float _speed;

        public ChaseToPlayerNode(EnemyAttack enemyAttack,EnemyAnimation enemyAnimation, EnemyFindArea findArea, NavMeshAgent nav, AStarRouteFollower route = null, float chaseSpeed = 6f)
        {
            _enemyAttack = enemyAttack;
            _enemyAnimation = enemyAnimation;
            _findArea = findArea;
            _nav = nav;
            _route = route;
            _speed = Mathf.Max(0f, chaseSpeed);
        }

        public override State Evaluate()
        {
            if (_enemyAnimation == null || _findArea == null || _nav == null) { return State.Failure; }

            _nav.isStopped = false;
            _nav.updateRotation = true;
            _nav.speed = _speed;

            _enemyAnimation.StopRobotEnemyShotAnim();

            if (_route != null)
            {
                AStarRouteState state = _route.Tick("chase", _findArea.DetectedTarget, _nav.speed);
                return state == AStarRouteState.Failed ? State.Failure : State.Running;
            }
            if (!_nav.SetDestination(_findArea.DetectedTarget))
            {
                return State.Failure;
            }

            float remainDistance = Vector3.Distance(_findArea.DetectedTarget, _findArea.transform.position);

            return State.Running;
        }
    }
}
