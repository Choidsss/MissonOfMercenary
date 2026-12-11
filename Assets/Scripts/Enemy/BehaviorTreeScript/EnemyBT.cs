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
        // *** 추가: 이번 프레임에 순찰 노드가 선택됐는지 구분한다.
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

        // 변경: 씬에서 순찰 지점 Transform을 로봇마다 직접 연결.
        [Header("Patrol Points")]
        [SerializeField] private List<Transform> _patrolPoints = new List<Transform>();

        [Header("Enemy Turn Speed Amount")]
        [SerializeField] float _turnSpeed = 1.0f;
        //[SerializeField] float _lookAngleOffset = 1.0f;
        //[SerializeField] float _lookVerticalOffset = 1.0f; //양수면 아래, 음수면 위

        [Header("Nav Mesh Agent")]
        [SerializeField] NavMeshAgent _nav;

        [Header("Patrol Node Options")]
        [SerializeField] string _routeID;
        [SerializeField] float _patrolSpeed;

        // *** 추가: 추적 속도를 순찰·조사 속도와 독립적으로 설정한다.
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
            _sentryAttack = GetComponent<SentryEnemyAttack>(); // Sentry 전용 공격 컴포넌트를 현재 구조에서 가져옵니다. By Codex
            // 추가: WarBot 순찰·조사·추적이 하나의 A* 경로 진행기를 공유.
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
                    // 직접 연결한 지점이 없는 기존 로봇은 기존 경로를 사용.
                    GetRouteFromDictionary();
                    if (_wayPoint == null || _wayPoint.Length == 0)
                    {
                        Debug.LogWarning($"{name}: 순찰 지점 또는 기존 경로를 연결해 주세요.", this);
                        return;
                    }
                }
            }

            //GetRouteFromDictionary();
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

            // *** 추가: 행동을 결정한 뒤 실제 이동과 공격 상태에 맞춰 애니메이션을 통일한다.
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
                    // *** 변경: 순찰은 Walk, 조사와 추적은 Run.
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
            //typeSelector.AddChild(new EnemySelectType())

            //공격 시퀀스 => 공격범위 안쪽인지 확인하는 노드, 공격하는 노드
            Sequence attackSeq = new Sequence();
            attackSeq.AddChild(new IsPlayerInEnemyAttackRange(_enemyAttack, _enemyAnimation, _findArea, _nav, _routeFollower));
            attackSeq.AddChild(new EnemyFireNode(_enemyBT, _enemyHealth, _enemyAnimation, _enemyAttack, _findArea, _nav));

            //셀렉터 생성
            BehaviorSelector combatSelector = new BehaviorSelector();
            combatSelector.AddChild(attackSeq);//공격 시퀀스 실행
            combatSelector.AddChild(new ChaseToPlayerNode(_enemyAttack, _enemyAnimation, _findArea, _nav, _routeFollower, _chaseSpeed));//위 시퀀스가 실패했을 경우 Player를 쫓음

            Sequence combatSeq = new Sequence();
            combatSeq.AddChild(new IsDetectedPlayerNode(_findArea)); //먼저 플레이어의 위치를 아는지 확인하는 노드
            combatSeq.AddChild(combatSelector);//시퀀스 조립

            Sequence moveToSoundPositionSeq = new Sequence();
            moveToSoundPositionSeq.AddChild(new HasSoundTargetNode(_enemyChase));
            moveToSoundPositionSeq.AddChild(new ChaseSoundPositionNode(_moveSoundPositionSpeed, _nav, _enemyChase, _routeFollower));

            selectorTree.AddChild(combatSeq);
            selectorTree.AddChild(moveToSoundPositionSeq);
            selectorTree.AddChild(new EnemyPatrolNode(_nav, _patrolSpeed, _patrolPoints, _wayPoint, _routeFollower, MarkPatrolling));

            return selectorTree;
        }

        /*
         * 고정형 적 BTTree 구조
         * 방향은 전방 고정, 일정 범위 내로 들어오면 무조건 공격 -> 일단 쏘는건 계속 하되, 똑같이 30발 제한, 30발 다쏘면 일종의 일레이 시키고, 플레이어가 엄폐물에 숨으면 잠시 사격 정지,
         */
        // *** 추가: 순찰 노드가 이동을 처리할 때 호출한다.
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

            //SpawnAndChasePlayerNode()
            //selectorTree.AddChild(new SpawnAndChasePlayerNode())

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
            Debug.Log(_wayPoint);
        }

        public void LookAtPlayer()
        {
            Vector3 direction = _findArea.DetectedTarget - transform.position;
            direction.y = 0;

            Quaternion targetRotation = Quaternion.LookRotation(direction);
            //targetRotation = targetRotation * Quaternion.Euler(_lookVerticalOffset, _lookAngleOffset, 0);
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
    // 추가: BT가 선택한 목적지의 A* 경유점을 NavMeshAgent로 순서대로 이동.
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
            // 추가: 순찰/조사 목표 변경은 즉시, 움직이는 추적 목표는 일정 간격으로 재탐색.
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
            // 추가: 재추적 시 새 경로를 계산하도록 목적지를 초기화.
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
