using UnityEngine;
using UnityEngine.AI;

namespace MIssionOfMercenary
{
    public class ChaseSoundPositionNode : BTNode
    {
        readonly float _speed;
        readonly NavMeshAgent _nav;
        EnemyChase _enemyChase;
        readonly AStarRouteFollower _route;

        Vector3 _lastSoundPosition;
        bool _hasDestinaiton;

        public ChaseSoundPositionNode(float speed, NavMeshAgent nav, EnemyChase enemyChase, AStarRouteFollower route = null)
        {
            _speed = speed;
            _nav = nav;
            _enemyChase = enemyChase;
            _route = route;
        }

        public override State Evaluate()
        {
            if(_nav == null) { return State.Failure; }
            if(_nav.enabled == false || !_nav.isOnNavMesh) { return State.Failure; }
            if (_enemyChase == null) { return State.Failure; }
            if (!_enemyChase.HasSoundTarget) { return State.Failure; }

            Vector3 newTarget = _enemyChase.SoundTargetPosition;
            if (_route != null)
            {
                AStarRouteState state = _route.Tick("investigate", newTarget, _speed);
                if (state != AStarRouteState.Moving)
                {
                    _enemyChase.ClearSoundTarget();
                    return state == AStarRouteState.Arrived ? State.Success : State.Failure;
                }
                return State.Running;
            }
            _nav.isStopped = false;
            _nav.updateRotation = true;
            _nav.speed = _speed;
            
            if(!_hasDestinaiton || _lastSoundPosition != newTarget)
            {
                _lastSoundPosition = newTarget;
                _hasDestinaiton = true;

                if (!_nav.SetDestination(newTarget))
                {
                    _hasDestinaiton = false;
                    _enemyChase.ClearSoundTarget();
                    return State.Failure;
                }
                return State.Running;
            }

            if(_nav.pathPending) { return State.Running; }

            if (_nav.pathStatus != NavMeshPathStatus.PathComplete)
            {
                _hasDestinaiton = false;
                _enemyChase.ClearSoundTarget();
                _nav.ResetPath();
                return State.Failure;
            }

            float arriveDistance = Mathf.Max(_nav.stoppingDistance, 0.2f);

            if(_nav.remainingDistance <= arriveDistance && (!_nav.hasPath || _nav.velocity.sqrMagnitude < 0.01f))
            {
                _hasDestinaiton = false;
                _enemyChase.ClearSoundTarget();

                return State.Success;
            }

            return State.Running;
        }
    }
}
