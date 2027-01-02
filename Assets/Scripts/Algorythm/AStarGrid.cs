using UnityEngine;
using System.Collections.Generic;
using UnityEngine.AI;

namespace MIssionOfMercenary
{
    public class AStarGrid : MonoBehaviour
    {
        const float GRID_TICKNESS = 1f;
        const float WHITE_SPACE_OFFSET = 0.4f;
        const float OBSTACLES_MULTIPLY = 0.5f;

        [Header("Set Algorythm")]
        [Header("NavMesh Insert")]
        [SerializeField] NavMeshAgent _nav;

        [Header("End Position")]
        [SerializeField] Transform _end;

        [Header("Variable Option")]
        [SerializeField] int _gridWidth;
        [SerializeField] float _maxDistance;
        [SerializeField] float _cellSize;
        [SerializeField] float _moveSpeed;
        [SerializeField, Min(0f)] float _turnSpeed = 720f;
        [SerializeField] LayerMask _obstacleLayer;
        [SerializeField] Vector3 _positionOffset;

        [Header("Determine Obstacles In Algorythm")]
        [SerializeField] Vector3 _obstacleCheckSize = new Vector3(1f, 1f, 1f);
        [SerializeField] Vector3 _obstacleCheckOffset = Vector3.zero;

        [SerializeField] bool _simplifyPath = true;

        List<Vector3> _moveToCoordinate = new List<Vector3>();
        Transform _start;

        bool[,] _moveAble;
        bool _isMoving;
        int _currentIndex = 0;

        public float MoveSpeed => Mathf.Max(0f, _moveSpeed);
        public float TurnSpeed => Mathf.Max(0f, _turnSpeed);
        public float SampleDistance => Mathf.Max(0f, _maxDistance);

        private void Awake()
        {
            BuildGrid();
        }

        void Start()
        {
            if (_nav == null && _end == null)
            {
                return;
            }

            if (_nav == null || !_nav.isActiveAndEnabled || !_nav.isOnNavMesh)
            {
                return;
            }

            if (_end == null)
            {
                return;
            }

            _start = _nav.transform;
            _moveToCoordinate = FindPath(_start.position, _end.position);

            if (_moveToCoordinate == null || _moveToCoordinate.Count == 0)
            {
                return;
            }

            _currentIndex = _moveToCoordinate.Count > 1 ? 1 : 0;

            _nav.isStopped = false;
            EnemyMoveToDestination();
        }

        private void Update()
        {
            if (!_isMoving)
            {
                return;
            }

            if (! _nav.isActiveAndEnabled || !_nav.isOnNavMesh)
            {
                _isMoving = false;
                return;
            }

            ApplyMovementSettings();

            if (_nav.pathPending)
            {
                return;
            }

            if (_nav.pathStatus != NavMeshPathStatus.PathComplete)
            {
                _isMoving = false;
                _nav.isStopped = true;
                _nav.ResetPath();

                return;
            }

            float arrivalDistance = Mathf.Max(_nav.stoppingDistance, 0.1f);

            if(_nav.remainingDistance > arrivalDistance)
            {
                return;
            }

            _currentIndex++;
            EnemyMoveToDestination();
        }

        Vector2Int WorldToCell(Vector3 worldPosition)
        {
            float startX = transform.position.x + _positionOffset.x - _gridWidth * _cellSize * 0.5f;
            float startZ = transform.position.z + _positionOffset.z - _gridWidth * _cellSize * 0.5f;

            int x = Mathf.FloorToInt((worldPosition.x - startX) / _cellSize);
            int z = Mathf.FloorToInt((worldPosition.z - startZ) / _cellSize);

            return new Vector2Int(x, z);
        }

        float GetHeuristic(Vector2Int from, Vector2Int goal)
        {
            int heuristicX = Mathf.Abs(from.x - goal.x);
            int heuristicY = Mathf.Abs(from.y - goal.y) ;

            int diagonal = Mathf.Min(heuristicX, heuristicY);
            return diagonal * Mathf.Sqrt(2f) + Mathf.Abs(heuristicX - heuristicY);
        }

        Vector3 GetCellCenter(int x, int z)
        {
            float width = _gridWidth * _cellSize;
            float startX = transform.position.x + _positionOffset.x - width * 0.5f;
            float startZ = transform.position.z + _positionOffset.z - width * 0.5f;
            float firstCellX = startX + _cellSize * 0.5f;
            float firstCellZ = startZ + _cellSize * 0.5f;

            return new Vector3(firstCellX + x * _cellSize, transform.position.y + _positionOffset.y + GRID_TICKNESS, firstCellZ + z * _cellSize);
        }

        bool IsMoveAble(int x, int z)
        {
            if (x > _gridWidth - 1 || z > _gridWidth - 1 || x < 0 || z < 0)
            {
                return false;
            }

            return _moveAble[x, z];
        }

        bool CanMoveBetweenCells(Vector2Int from, Vector2Int to)
        {
            if(!IsMoveAble(to.x, to.y))
            {
                return false;
            }

            Vector3 start = GetCellCenter(from.x, from.y) + _obstacleCheckOffset;
            Vector3 end = GetCellCenter(to.x, to.y) + _obstacleCheckOffset;

            Vector3 movement = end - start;
            float distance = movement.magnitude;

            if(distance <= Mathf.Epsilon)
            {
                return true;
            }

            bool blocked = Physics.BoxCast(start, _obstacleCheckSize * OBSTACLES_MULTIPLY, movement / distance, out RaycastHit hit, Quaternion.identity, distance, _obstacleLayer, QueryTriggerInteraction.Ignore);
            return !blocked;
        }

        void BuildGrid()
        {
            _moveAble = new bool[_gridWidth, _gridWidth];

            for (int x = 0; x < _gridWidth; x++)
            {
                for (int z = 0; z < _gridWidth; z++)
                {
                    Vector3 cellSize = new Vector3(_cellSize, GRID_TICKNESS, _cellSize);
                    Vector3 checkCenter = GetCellCenter(x, z) + _obstacleCheckOffset;

                    bool blocked = Physics.CheckBox(checkCenter, _obstacleCheckSize * OBSTACLES_MULTIPLY, Quaternion.identity, _obstacleLayer, QueryTriggerInteraction.Ignore);

                    _moveAble[x, z] = !blocked;
                }
            }
        }

        List<Vector2Int> SearchGrid(Vector2Int start, Vector2Int goal)
        {
            if (!IsMoveAble(start.x, start.y) || !IsMoveAble(goal.x, goal.y))
            {
                return null;
            }

            List<Vector2Int> open = new List<Vector2Int>();
            Dictionary<Vector2Int, float> moveCount = new Dictionary<Vector2Int, float>();
            Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();

            open.Add(start);
            moveCount.Add(start, 0);

            while (open.Count > 0)
            {
                int bestIndex = 0;
                float bestF = float.PositiveInfinity;

                for (int i = 0; i < open.Count; i++)
                {
                    Vector2Int pos = open[i];
                    float f = moveCount[pos] + GetHeuristic(pos, goal);

                    if (f < bestF)
                    {
                        bestF = f;
                        bestIndex = i;
                    }
                }

                Vector2Int current = open[bestIndex];
                open.RemoveAt(bestIndex);

                if (current == goal)
                {
                    List<Vector2Int> path = new List<Vector2Int>();
                    Vector2Int step = goal;

                    path.Add(step);

                    while (step != start)
                    {
                        step = cameFrom[step];
                        path.Add(step);
                    }

                    path.Reverse();

                    return path;
                }

                foreach (Vector2Int neighbor in GetNeighborsInGrid(current.x, current.y))
                {
                    bool diagonal = neighbor.x != current.x && neighbor.y != current.y;
                    float newG = moveCount[current] + (diagonal ? Mathf.Sqrt(2f) : 1f);

                    if (moveCount.TryGetValue(neighbor, out float oldG))
                    {
                        if (oldG <= newG)
                        {
                            continue;
                        }
                    }

                    moveCount[neighbor] = newG;
                    cameFrom[neighbor] = current;

                    if (!open.Contains(neighbor))
                    {
                        open.Add(neighbor);
                    }
                }
            }

            return null;
        }

        List<Vector2Int> GetNeighborsInGrid(int x, int z)
        {
            List<Vector2Int> neighbors = new List<Vector2Int>(8);
            Vector2Int current = new Vector2Int(x, z);

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (dx == 0 && dz == 0)
                    {
                        continue;
                    }

                    Vector2Int next = new Vector2Int(x + dx, z + dz);

                    if (dx != 0 && dz != 0 &&
                        (!IsMoveAble(x + dx, z) || !IsMoveAble(x, z + dz)))
                    {
                        continue;
                    }

                    if (CanMoveBetweenCells(current, next))
                    {
                        neighbors.Add(next);
                    }
                }
            }

            return neighbors;
        }

        List<Vector2Int> SimplifyPath(List<Vector2Int> path)
        {
            if (path.Count <= 2)
            {
                return path;
            }

            List<Vector2Int> simplified = new List<Vector2Int> { path[0] };
            int anchorIndex = 0;

            while (anchorIndex < path.Count - 1)
            {
                int nextIndex = anchorIndex + 1;

                for (int candidate = path.Count - 1; candidate > anchorIndex + 1; candidate--)
                {
                    if (CanMoveBetweenCells(path[anchorIndex], path[candidate]))
                    {
                        nextIndex = candidate;
                        break;
                    }
                }

                simplified.Add(path[nextIndex]);
                anchorIndex = nextIndex;
            }

            return simplified;
        }

        public List<Vector3> FindPath(Vector3 startPosition, Vector3 goalPosition)
        {
            if (_gridWidth <= 0 || _cellSize <= 0f)
            {
                Debug.LogWarning("Grid Width와 Cell Size는 0보다 커야 합니다.", this);
                return null;
            }
            if (_moveAble == null)
            {
                BuildGrid();
            }

            List<Vector3> worldPath = new List<Vector3>();

            Vector2Int start = WorldToCell(startPosition);
            Vector2Int goal = WorldToCell(goalPosition);

            List<Vector2Int> cellPath = SearchGrid(start, goal);

            if (cellPath == null)
            {
                return null;
            }

            if (_simplifyPath)
            {
                int originalCount = cellPath.Count;
                cellPath = SimplifyPath(cellPath);
            }

            foreach(Vector2Int cell in cellPath)
            {
                Vector3 position = GetCellCenter(cell.x, cell.y);
                worldPath.Add(position);
            }

            return worldPath;
        }

        void ApplyMovementSettings()
        {
            _nav.speed = Mathf.Max(0f, _moveSpeed);
            _nav.angularSpeed = Mathf.Max(0f, _turnSpeed);
            _nav.updateRotation = true;
        }

        private void EnemyMoveToDestination()
        {
            if (_currentIndex >= _moveToCoordinate.Count)
            {
                _isMoving = false;
                _nav.isStopped = true;

                return;
            }

            Vector3 target = _moveToCoordinate[_currentIndex];

            bool found = NavMesh.SamplePosition(target, out NavMeshHit hit, _maxDistance, _nav.areaMask);

            if (!found)
            {
                _isMoving = false;
                _nav.isStopped = true;
                _nav.ResetPath();

                Debug.LogWarning("목표 지점 주변에 NavMesh가 없습니다");
                return;
            }

            ApplyMovementSettings();
            _isMoving = _nav.SetDestination(hit.position);

            if (!_isMoving)
            {
                _nav.isStopped = true;
                _nav.ResetPath();
            }
        }

        private void OnDrawGizmos()
        {
            if (_moveToCoordinate != null && _moveToCoordinate.Count > 1)
            {
                Gizmos.color = Color.black;
                
                for (int i = 1; i < _moveToCoordinate.Count; i++)
                {
                    Gizmos.DrawLine(_moveToCoordinate[i - 1], _moveToCoordinate[i]);
                }
            }

            for(int x = 0; x < _gridWidth; x++)
            {
                for(int z = 0;z < _gridWidth; z++)
                {
                    Vector3 pos = GetCellCenter(x, z);
                    Vector3 cellSize = new Vector3(_cellSize, GRID_TICKNESS, _cellSize);
                    Vector3 checkCenter = pos + _obstacleCheckOffset;

                    Gizmos.color = Color.cyan;
                    Gizmos.DrawWireCube(checkCenter, _obstacleCheckSize);

                    if(_moveAble != null && !_moveAble[x, z])
                    {
                        Gizmos.color = Color.red;
                        Gizmos.DrawCube(pos, cellSize * WHITE_SPACE_OFFSET);
                    }
                    else
                    {
                        Gizmos.color = Color.yellow;
                        Gizmos.DrawWireCube(pos, cellSize);
                    }
                }
            }
        }
    }
}
