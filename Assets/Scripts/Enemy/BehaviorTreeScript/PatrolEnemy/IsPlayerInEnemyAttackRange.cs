using UnityEngine;
using UnityEngine.AI;

namespace MIssionOfMercenary
{
    public class IsPlayerInEnemyAttackRange : BTNode
    {
        EnemyAttack _enemyAttack;
        EnemyAnimation _enemyAnimation;
        EnemyFindArea _findArea;
        NavMeshAgent _nav;
        readonly AStarRouteFollower _route;

        public IsPlayerInEnemyAttackRange(EnemyAttack enemyAttackScript, EnemyAnimation enemyAnimation,EnemyFindArea findArea, NavMeshAgent nav, AStarRouteFollower route = null)
        {
            _enemyAttack = enemyAttackScript;
            _enemyAnimation = enemyAnimation;
            _findArea = findArea;
            _nav = nav;
            _route = route;
        }

        public override State Evaluate()
        {
            if (_findArea != null && !_findArea.IsDetectedPlayer) { Debug.Log("Can't Find A PlayerPosition!"); return State.Failure; }

            float attackRange = _enemyAttack.AttackRange;
            float distanceToPlayer = Vector3.Distance(_enemyAttack.transform.position, _findArea.DetectedTarget);

            if(distanceToPlayer <= attackRange)
            {
                // 추가: 사격 중 이동 경로를 중단.
                _route?.Stop();
                _nav.isStopped = true;
                _nav.updateRotation = true;
                _enemyAnimation.StopRobotEnemyChaseAnimationReset();

                return State.Success;
            }
            else
            {
                _enemyAnimation.StopRobotEnemyShotAnim();
                return State.Failure;
            }
        }
    }
}
