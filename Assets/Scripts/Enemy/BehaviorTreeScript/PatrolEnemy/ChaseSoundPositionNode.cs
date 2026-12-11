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
            // SetDestination 호출 전 _nav.enabled와 _nav.isOnNavMesh도 함께 검사해야 예외를 방지할 수 있다. By Codex
            if(_nav == null) { Debug.Log("NavMesh Agent Component Does Not Exist"); return State.Failure; }
            if(_nav.enabled == false || !_nav.isOnNavMesh) { Debug.Log("NavMesh Agent Component is wrong option I guess"); return State.Failure; }
            if (_enemyChase == null) { Debug.Log("Can't Find Component EnemyChase"); return State.Failure; }
            if (!_enemyChase.HasSoundTarget) { Debug.Log("Can't heard the gunSound"); return State.Failure; }

            Vector3 newTarget = _enemyChase.SoundTargetPosition;
            // 추가: 조사 위치를 A*로 탐색하고 도착 또는 실패 시 조사를 끝냄.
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
            // 수정: 전투 이후 조사 이동 시 Agent가 이동 방향으로 다시 회전.
            _nav.updateRotation = true;
            _nav.speed = _speed;
            
            if(!_hasDestinaiton || _lastSoundPosition != newTarget)
            {
                _lastSoundPosition = newTarget;
                _hasDestinaiton = true;

                // 수정: 도달 불가능한 조사 지점은 비우고 순찰로 복귀.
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
