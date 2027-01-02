using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class AStarGridTest : MonoBehaviour
    {
        [Header("To Play")]
        [SerializeField] Transform _character;

        [Header("Target Point")]
        [SerializeField] Transform _targetPoint;

        [Header("Obstacle Layer")]
        [SerializeField] LayerMask _obstacleLayer;

        [Header("Move Speed")]
        [SerializeField] float _speed;

        bool[,] _walkable = new bool[10, 10];
        List<Vector2Int> _path;
        int _pathIndex = 1;

        Vector2Int _move;
        Vector3 _moveTo;
        Vector3 _movement;

        bool _isMoving = true;

        void Awake()
        {
            BuildGrid();
        }

        private void Start()
        {
            Vector2Int cell = WorldToCell(_character.position);
            Vector2Int goal = WorldToCell(_targetPoint.position);

            Vector2Int bestCell = cell;

            List<Vector2Int> open = new List<Vector2Int>() { cell };
            Dictionary<Vector2Int, int> gCost = new Dictionary<Vector2Int, int>();
            gCost[cell] = 0;

            Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();

            if (!IsWalkable(cell.x, cell.y))
            {
                return;
            }

            if (!IsWalkable(goal.x, goal.y))
            {
                return;
            }

            if (!IsWalkable(cell.x, cell.y))
            {
                return;
            }

            while (open.Count > 0)
            {
                int bestIndex = 0;
                int bestF = int.MaxValue;

                for (int i = 0;i < open.Count;i++)
                {
                    Vector2Int candidate = open[i];
                    int f = gCost[candidate] + GetHeuristic(candidate, goal);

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

                    while (step != cell)
                    {
                        step = cameFrom[step];
                        path.Add(step);
                    }

                    path.Reverse();
                    _path = path;

                    if (path.Count > 1)
                    {
                        _move = _path[_pathIndex];

                        _moveTo = GetCellCenter(_move.x, _move.y, transform.position);
                    }

                    return;
                }

                foreach (Vector2Int neighbor in GetNeighbors(current.x, current.y))
                {
                    int newG = gCost[current] + 1;

                    if (gCost.TryGetValue(neighbor, out int oldG) && oldG <= newG)
                    {
                        continue;
                    }

                    gCost[neighbor] = newG;
                    cameFrom[neighbor] = current;

                    if (!open.Contains(neighbor))
                    {
                        open.Add(neighbor);
                    }
                }
            }
        }

        private void Update()
        {
            if (!_isMoving)
            {
                return;
            }

            _movement = Vector3.MoveTowards(_character.position, _moveTo, _speed * Time.deltaTime);
            
            _character.position = _movement;

            if(_character.position == _moveTo)
            {
                _pathIndex++;

                if(_pathIndex >= _path.Count)
                {
                    _isMoving = false;
                    return;
                }

                _move = _path[_pathIndex];
                _moveTo = GetCellCenter(_move.x, _move.y, transform.position); 
            }
        }

        Vector3 GetCellCenter(int x, int z, Vector3 center)
        {
            return center + new Vector3(-15f + x * 3f + 1.5f, 0.5f, -15f + z * 3f + 1.5f);
        }

        void BuildGrid()
        {
            Vector3 center = transform.position;

            for (int x = 0; x < 10; x++)
            {
                for (int z = 0; z < 10; z++)
                {
                    Vector3 cellCenter = GetCellCenter(x, z, center);
                    bool blocked = Physics.CheckBox(cellCenter, new Vector3(1.45f, 0.5f, 1.45f), Quaternion.identity, _obstacleLayer);

                    _walkable[x, z] = !blocked;
                }
            }
        }

        public bool IsWalkable(int x, int z)
        {
            if (x < 0 || x >= _walkable.GetLength(0) || z < 0 || z >= _walkable.GetLength(1)) 
            {
                return false;
            }

            return _walkable[x, z];
        }

        public List<Vector2Int> GetNeighbors(int x, int z)
        {
            List<Vector2Int> neighbors = new List<Vector2Int>();

            if(IsWalkable(x - 1, z))
            {
                neighbors.Add(new Vector2Int(x - 1, z));
            }

            if (IsWalkable(x + 1, z))
            {
                neighbors.Add(new Vector2Int(x + 1, z));
            }

            if (IsWalkable(x, z - 1))
            {
                neighbors.Add(new Vector2Int(x, z - 1));
            }

            if (IsWalkable(x, z + 1))
            {
                neighbors.Add(new Vector2Int(x, z + 1));
            }

            return neighbors;
        }

        Vector2Int WorldToCell(Vector3 worldPosition)
        {
            Vector3 corner = transform.position - new Vector3(15f, 0f, 15);

            int x = Mathf.FloorToInt((worldPosition.x - corner.x) / 3f);
            int z = Mathf.FloorToInt((worldPosition.z - corner.z) / 3f);

            return new Vector2Int(x, z);
        }
        
        int GetHeuristic(Vector2Int from,  Vector2Int to)
        {
            return Mathf.Abs(from.x - to.x) + Mathf.Abs(from.y - to.y);
        }
        
        private void OnDrawGizmos()
        {
            if (!Application.isPlaying)
            {
                BuildGrid();
            }

            Vector3 center = transform.position;
            Vector3 size = new Vector3(30f, 1f, 30f);

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(transform.position, size);

            for (int i = 0; i < 10; i++)
            {
                float offset = -15f + i * 3f;

                Gizmos.DrawLine(center + new Vector3(-15f, 0.5f, offset), center + new Vector3(15f, 0.5f, offset));
                Gizmos.DrawLine(center + new Vector3(offset, 0.5f, -15f), center + new Vector3(offset, 0.5f, 15f));
            }

            Gizmos.color = Color.red;

            for (int x = 0; x < 10; x++)
            {
                for (int z = 0; z < 10; z++)
                {
                    if(!_walkable[x, z])
                    {
                        Vector3 cellCenter = GetCellCenter(x, z, center);
                        Gizmos.DrawCube(cellCenter, new Vector3(2.8f, 0.05f, 2.8f));
                    }
                }
            }

            Gizmos.color = Color.cyan;

            if (_path == null)
            {
                return;
            }

            for (int i = 1;i < _path.Count;i++)
            {
                Vector2Int prev = _path[i - 1];
                Vector2Int next = _path[i];

                Vector3 from = GetCellCenter(prev.x, prev.y, center);
                Vector3 to = GetCellCenter(next.x, next.y, center);

                Gizmos.DrawLine(from, to);
            }
        }
    }
}
