using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

namespace MIssionOfMercenary
{
    public enum EnemyBehaviorType
    {
        Patrol,
        Sentry,
        Chaser
    }

    public class EnemyBT : MonoBehaviour
    {
        BTNode _root;

        [Header("Behavior Tree Execution")]
        [SerializeField] bool _runBehaviorTree = false;

        [Header("WarBot A Star")]
        [SerializeField] AStarGrid _patrolGrid;
        [SerializeField, Min(0.1f)] float _repathDistance = 1f;
        [SerializeField, Min(0.1f)] float _repathInterval = 0.5f;

        AStarRouteFollower _routeFollower;
        bool _isPatrolling;

        EnemyBT _enemyBT;
        EnemyChase _enemyChase;
        EnemyAttack _enemyAttack;
        EnemyAnimation _enemyAnimation;
        EnemyFindArea _findArea;
        EnemyHealth _enemyHealth;

        SentrySensor _sensor;
        SentryEnemyAttack _sentryAttack;

        [Header("Enemy Aim Correction")]
        [SerializeField] float _aimYaw;

        [Header("BehaviorType")]
        [SerializeField] EnemyBehaviorType _behaviorType;

        [Header("WayPointManager")]
        [SerializeField] WayPointManager _wayPointManager;

        [Header("Patrol Points")]
        [SerializeField] private List<Transform> _patrolPoints = new List<Transform>();

        [Header("Enemy Turn Speed Amount")]
        [SerializeField] float _turnSpeed = 1.0f;

        [Header("Nav Mesh Agent")]
        [SerializeField] NavMeshAgent _nav;

        [Header("Patrol Node Options")]
        [SerializeField] string _routeID;
        [SerializeField] float _patrolSpeed;

        [SerializeField, Min(0f)] float _chaseSpeed = 6f;

        [Header("MoveToSoundPosition Options")]
        [SerializeField] float _moveSoundPositionSpeed;

        Transform[] _wayPoint;

        public bool IsBlocked { get; set; } = false;

        void Awake()
        {
            _enemyBT = GetComponent<EnemyBT>();
            _enemyAnimation = GetComponent<EnemyAnimation>();
            _enemyHealth = GetComponent<EnemyHealth>();
            _findArea = GetComponent<EnemyFindArea>();
            _nav = GetComponent<NavMeshAgent>();
            _enemyAttack = GetComponent<EnemyAttack>();

            _sensor = GetComponent<SentrySensor>();
            _sentryAttack = GetComponent<SentryEnemyAttack>();
            if (_patrolGrid != null && _nav != null)
            {
                _routeFollower = new AStarRouteFollower(_patrolGrid, _nav, _repathDistance, _repathInterval);
            }
        }

        void Start()
        {
            if (!_runBehaviorTree)
            {
                return;
            }

            _enemyChase = GetComponent<EnemyChase>();

            if (_behaviorType == EnemyBehaviorType.Patrol)
            {
                if (_patrolPoints != null && _patrolPoints.Count > 0)
                {
                    for (int i = 0; i < _patrolPoints.Count; i++)
                    {
                        if (_patrolPoints[i] == null)
                        {
                            Debug.LogWarning($"{name}: 순찰 지점 {i}번이 비어 있습니다.", this);
                            return;
                        }
                    }
                }
                else
                {
                    GetRouteFromDictionary();
                    if (_wayPoint == null || _wayPoint.Length == 0)
                    {
                        Debug.LogWarning($"{name}: 순찰 지점 또는 기존 경로를 연결해 주세요.", this);
                        return;
                    }
                }
            }

            _root = SetupTree();
        }

        void Update()
        {
            if (!_runBehaviorTree)
            {
                return;
            }

            if (_enemyHealth != null && _enemyHealth.IsDeath)
            {
                return;
            }

            _isPatrolling = false;
            _root?.Evaluate();

            if (_behaviorType == EnemyBehaviorType.Patrol && _enemyAnimation != null &&
                _nav != null && _nav.isActiveAndEnabled && _nav.isOnNavMesh)
            {
                bool attacking = _findArea != null && _findArea.IsDetectedPlayer &&
                    _enemyAttack != null &&
                    Vector3.Distance(transform.position, _findArea.DetectedTarget) <= _enemyAttack.AttackRange;

                if (attacking)
                {
                    _enemyAnimation.StopRobotEnemyChaseAnimationReset();
                    _enemyAnimation.PlayRobotEnemyShotAnim();
                }
                else
                {
                    _enemyAnimation.StopRobotEnemyShotAnim();
                    if (!_isPatrolling && !_nav.isStopped && _nav.velocity.sqrMagnitude > 0.01f)
                    {
                        _enemyAnimation.PlayRobotEnemyChaseAnimation();
                    }
                    else
                    {
                        _enemyAnimation.StopRobotEnemyChaseAnimationReset();
                    }
                }
            }
        }

        BTNode SetupTree()
        {
            switch (_behaviorType)
            {
                case EnemyBehaviorType.Patrol:
                    return SetupPatrolEnemyTree();

                case EnemyBehaviorType.Sentry:
                    return SetupSentryEnemyTree();

                case EnemyBehaviorType.Chaser:
                    return SetupChaserEnemyTree();

                default:
                    return SetupPatrolEnemyTree();
            }
        }

        BTNode SetupPatrolEnemyTree()
        {
            BehaviorSelector selectorTree = new BehaviorSelector();

            BehaviorSelector typeSelector = new BehaviorSelector();

            Sequence attackSeq = new Sequence();
            attackSeq.AddChild(new IsPlayerInEnemyAttackRange(_enemyAttack, _enemyAnimation, _findArea, _nav, _routeFollower));
            attackSeq.AddChild(new EnemyFireNode(_enemyBT, _enemyHealth, _enemyAnimation, _enemyAttack, _findArea, _nav));

            BehaviorSelector combatSelector = new BehaviorSelector();
            combatSelector.AddChild(attackSeq);
            combatSelector.AddChild(new ChaseToPlayerNode(_enemyAttack, _enemyAnimation, _findArea, _nav, _routeFollower, _chaseSpeed));

            Sequence combatSeq = new Sequence();
            combatSeq.AddChild(new IsDetectedPlayerNode(_findArea));
            combatSeq.AddChild(combatSelector);

            Sequence moveToSoundPositionSeq = new Sequence();
            moveToSoundPositionSeq.AddChild(new HasSoundTargetNode(_enemyChase));
            moveToSoundPositionSeq.AddChild(new ChaseSoundPositionNode(_moveSoundPositionSpeed, _nav, _enemyChase, _routeFollower));

            selectorTree.AddChild(combatSeq);
            selectorTree.AddChild(moveToSoundPositionSeq);
            selectorTree.AddChild(new EnemyPatrolNode(_nav, _patrolSpeed, _patrolPoints, _wayPoint, _routeFollower, MarkPatrolling));

            return selectorTree;
        }

        void MarkPatrolling()
        {
            _isPatrolling = true;
        }

        BTNode SetupSentryEnemyTree()
        {
            BehaviorSelector selectorTree = new BehaviorSelector();

            Sequence combatSeq = new Sequence();
            combatSeq.AddChild(new EnemySightNode(_sensor, _findArea));
            combatSeq.AddChild(new SentryEnemyAttackNode(_enemyBT, _sentryAttack, _sensor, _enemyAnimation));  
            selectorTree.AddChild(combatSeq); 

            return selectorTree;
        }

        BTNode SetupChaserEnemyTree()
        {
            BehaviorSelector selectorTree = new BehaviorSelector();

            Sequence attackSequence = new Sequence();
            attackSequence.AddChild(new IsPlayerInEnemyAttackRange(_enemyAttack, _enemyAnimation, _findArea, _nav));
            attackSequence.AddChild(new SentryEnemyAttackNode(_enemyBT, _sentryAttack, _sensor, _enemyAnimation));

            selectorTree.AddChild(attackSequence);

            return selectorTree;
        }

        void GetRouteFromDictionary()
        {
            if (_wayPointManager == null)
            {
                Debug.LogError($"{name}: WayPointManager가 없습니다.");
                return;
            }

            bool Right = _wayPointManager.TryGetRoutePoint(_routeID, out _wayPoint);
        }

        public void LookAtPlayer()
        {
            Vector3 direction = _findArea.DetectedTarget - transform.position;
            direction.y = 0;

            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, _turnSpeed * Time.deltaTime);
        }

        public void LookAtTarget(Vector3 targetPosition)
        {
            Vector3 direction = targetPosition - transform.position;
            direction.y = 0f; 

            if (direction.sqrMagnitude <= 0.001f) { return; } 

            Quaternion targetRotation = Quaternion.LookRotation(direction) * Quaternion.Euler(0,_aimYaw,0);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, _turnSpeed * Time.deltaTime);
        }
    }
}

namespace MIssionOfMercenary
{
    public enum AStarRouteState
    {
        Moving,
        Arrived,
        Failed
    }

    public sealed class AStarRouteFollower
    {
        private readonly AStarGrid _grid;
        private readonly NavMeshAgent _agent;
        private readonly float _repathDistance;
        private readonly float _repathInterval;
        private List<Vector3> _path;
        private string _mode;
        private Vector3 _goal;
        private int _index;
        private float _nextRepathTime;
        private AStarRouteState _state = AStarRouteState.Failed;

        public AStarRouteFollower(AStarGrid grid, NavMeshAgent agent, float repathDistance, float repathInterval)
        {
            _grid = grid;
            _agent = agent;
            _repathDistance = Mathf.Max(0.1f, repathDistance);
            _repathInterval = Mathf.Max(0.1f, repathInterval);
        }

        public AStarRouteState Tick(string mode, Vector3 goal, float speed)
        {
            if (_grid == null || _agent == null || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
            {
                return AStarRouteState.Failed;
            }

            _agent.speed = Mathf.Max(0f, speed);
            _agent.updateRotation = true;
            bool changed = _mode != mode;
            float distanceThreshold = mode == "chase" ? _repathDistance : 0.01f;
            bool moved = (goal - _goal).sqrMagnitude >= distanceThreshold * distanceThreshold;
            bool needsPath = changed || (moved && (mode != "chase" || Time.time >= _nextRepathTime));
            if (needsPath)
            {
                _mode = mode;
                _goal = goal;
                _nextRepathTime = Time.time + _repathInterval;
                _agent.isStopped = true;
                _agent.ResetPath();
                _path = _grid.FindPath(_agent.transform.position, goal);
                _index = 0;
                if (_path == null || _path.Count == 0)
                {
                    _state = AStarRouteState.Failed;
                    Debug.LogWarning($"[WarBot A*] 경로를 찾지 못했습니다: {goal}", _agent);
                    return _state;
                }
                return SetNextDestination();
            }

            if (_state != AStarRouteState.Moving || _agent.pathPending)
            {
                return _state;
            }
            if (_agent.pathStatus != NavMeshPathStatus.PathComplete)
            {
                _agent.isStopped = true;
                _agent.ResetPath();
                _state = AStarRouteState.Failed;
                Debug.LogWarning("[WarBot A*] 경유점에 도달할 수 없습니다.", _agent);
                return _state;
            }
            if (_agent.remainingDistance > Mathf.Max(_agent.stoppingDistance, 0.1f))
            {
                return _state;
            }

            _index++;
            if (_index >= _path.Count)
            {
                _agent.isStopped = true;
                _state = AStarRouteState.Arrived;
                return _state;
            }
            return SetNextDestination();
        }

        public void Stop()
        {
            if (_mode == null)
            {
                return;
            }
            _mode = null;
            _state = AStarRouteState.Failed;
            if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = true;
                _agent.ResetPath();
            }
        }

        private AStarRouteState SetNextDestination()
        {
            NavMeshQueryFilter filter = new NavMeshQueryFilter
            {
                agentTypeID = _agent.agentTypeID,
                areaMask = _agent.areaMask
            };
            if (!NavMesh.SamplePosition(_path[_index], out NavMeshHit hit, _grid.SampleDistance, filter))
            {
                _state = AStarRouteState.Failed;
                Debug.LogWarning("[WarBot A*] 경유점 주변에 맞는 NavMesh가 없습니다.", _agent);
                return _state;
            }
            _agent.isStopped = false;
            _state = _agent.SetDestination(hit.position) ? AStarRouteState.Moving : AStarRouteState.Failed;
            return _state;
        }
    }
}
