using System.Linq;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class EnemyFindArea : MonoBehaviour
    {
        [SerializeField] GameObject _player;

        [Header("Enemy Field Of Vision Options")]
        [SerializeField] float _degree;
        [SerializeField] float _eyeSightDistance;
        [SerializeField] float _backsideDegree;
        [SerializeField] float _backsideDistance;
        
        [Header("Eye Offset")]
        [SerializeField] Vector3 _eyeHeight;
        [SerializeField] Vector3 _targetHeight;

        [Header("Layer Classify")]
        [SerializeField] LayerMask _obstaclesLayer;
        [SerializeField] LayerMask _playerLayer;

        [Header("Value Options")]
        [SerializeField] float _enemyTurnAmount;
        [SerializeField] float _lookAngleOffset;

        Vector3 _playerPosition;
        bool _isDetected = false;
        bool _canAssasin = false;
        EnemyAttack _enemyAttack;
        EnemyChase _enemyChase;

        public bool CanAssasin => _canAssasin;
        public bool IsDetectedPlayer => _isDetected;
        public Vector3 DetectedTarget => _playerPosition;

        void Awake()
        {
            _enemyAttack = GetComponent<EnemyAttack>();
            _enemyChase = GetComponent<EnemyChase>();
        }

        void Update()
        {
            if (_player == null)
            {
                _isDetected = false;
                _canAssasin = false;
                return;
            }
            DetectPlayer();
            AssasinBackside();
        }

        void DetectPlayer()
        {
            bool wasDetected = _isDetected;
            Vector3 playerPosition = _player.transform.position;
            Vector3 direction = playerPosition - transform.position;
            direction.y = 0;

            float fov = Vector3.Angle(transform.forward, direction);

            bool isInSight = fov <= _degree && direction.sqrMagnitude <= _eyeSightDistance * _eyeSightDistance ? true : false;
            bool isInsideWeaponRange = Vector3.Distance(transform.position, playerPosition) <= _enemyAttack.AttackRange;

            bool isWeaponRangeDetected = isInsideWeaponRange && (wasDetected || fov <= _degree);

            if (isWeaponRangeDetected || isInSight && !IsBlockedByObtacles(playerPosition))
            {
                _isDetected = true;
                _playerPosition = playerPosition;
                return;
            }

            _isDetected = false;
            if (wasDetected && _enemyChase != null)
            {
                _enemyChase.SetSoundTarget(_playerPosition);
            }
            return;
        }

        public bool IsBlockedByObtacles(Vector3 playerPosition)
        {
            Vector3 start = _eyeHeight + transform.position;
            Vector3 end = _targetHeight + playerPosition;

            Vector3 direction = end - start;

            bool hitWall = Physics.Raycast(start, direction.normalized, direction.magnitude, _obstaclesLayer, QueryTriggerInteraction.Ignore);

            return hitWall;
        }

        void AssasinBackside()
        {
            Vector3 directionToPlayer = _player.transform.position - transform.position;

            float sqrDistance = directionToPlayer.sqrMagnitude;

            if(sqrDistance > _backsideDistance * _backsideDistance)
            {
                _canAssasin = false;
                return;
            }

            float backAngle = Vector3.Angle(-transform.forward, directionToPlayer);

            _canAssasin = backAngle <= _backsideDegree;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(transform.position, _eyeSightDistance);

            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;

            if (forward != Vector3.zero && _eyeSightDistance > 0f)
            {
                const int arcSegments = 30;
                Vector3 center = transform.position;
                Vector3 leftBoundary = Quaternion.AngleAxis(-_degree, Vector3.up) * forward;
                Vector3 rightBoundary = Quaternion.AngleAxis(_degree, Vector3.up) * forward;

                Gizmos.color = new Color(1f, 0.75f, 0f, 0.9f);
                Gizmos.DrawLine(center, center + leftBoundary * _eyeSightDistance);
                Gizmos.DrawLine(center, center + rightBoundary * _eyeSightDistance);

                Vector3 previousPoint = center + leftBoundary * _eyeSightDistance;

                for (int i = 1; i <= arcSegments; i++)
                {
                    float angle = Mathf.Lerp(-_degree, _degree, i / (float)arcSegments);
                    Vector3 arcDirection = Quaternion.AngleAxis(angle, Vector3.up) * forward;
                    Vector3 currentPoint = center + arcDirection * _eyeSightDistance;

                    Gizmos.DrawLine(previousPoint, currentPoint);
                    previousPoint = currentPoint;
                }
            }

            if (forward != Vector3.zero && _backsideDistance > 0f)
            {
                const int arcSegments = 30;
                Vector3 center = transform.position;
                Vector3 backward = -forward;
                Vector3 leftBoundary = Quaternion.AngleAxis(-_backsideDegree, Vector3.up) * backward;
                Vector3 rightBoundary = Quaternion.AngleAxis(_backsideDegree, Vector3.up) * backward;

                Gizmos.color = new Color(0.7f, 0.2f, 1f, 0.9f);
                Gizmos.DrawLine(center, center + leftBoundary * _backsideDistance);
                Gizmos.DrawLine(center, center + rightBoundary * _backsideDistance);

                Vector3 previousPoint = center + leftBoundary * _backsideDistance;

                for (int i = 1; i <= arcSegments; i++)
                {
                    float angle = Mathf.Lerp(-_backsideDegree, _backsideDegree, i / (float)arcSegments);
                    Vector3 arcDirection = Quaternion.AngleAxis(angle, Vector3.up) * backward;
                    Vector3 currentPoint = center + arcDirection * _backsideDistance;

                    Gizmos.DrawLine(previousPoint, currentPoint);
                    previousPoint = currentPoint;
                }
            }

            if (_playerPosition == Vector3.zero)
            {
                return;
            }

            Vector3 start = transform.position + _eyeHeight;
            Vector3 end = _playerPosition + _targetHeight;

            Gizmos.color = _isDetected ? Color.green : Color.red;
            Gizmos.DrawLine(start, end);
        }
    }
}
