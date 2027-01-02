using MIssionOfMercenary;
using UnityEngine;
using UnityEngine.ProBuilder.Shapes;

namespace MissionOfMercenary
{
    public class PlayerMove : MonoBehaviour
    {
        Rigidbody _rigidBody;

        [SerializeField] InputReader _inputReader;
        [SerializeField] GameObject _camera;

        [Header("Movement Options")]
        [SerializeField] float _speed = 1.0f;
        [SerializeField] int _runMultiply = 2;

        public bool DoRun { get; private set; } = false;
        public float walkSpeed { get; private set; } = 0.0f;

        Vector2 _move;

        void Awake()
        {
            _rigidBody = GetComponent<Rigidbody>();
        }

        void FixedUpdate()
        {
            Move();
        }

        private void OnEnable()
        {
            _inputReader.OnMoveEvent += HandledMove;
            _inputReader.OnRunToggleEvent += HandledRunToggle;
        }

        private void OnDisable()
        {
            _move = Vector2.zero;
            walkSpeed = 0f;
            DoRun = false;
            _inputReader.OnMoveEvent -= HandledMove;
            _inputReader.OnRunToggleEvent -= HandledRunToggle;
        }

        void Move()
        {
            DoMove();
        }

        void DoMove()
        {
            float moveAnim = _move.magnitude;
            float accel = _speed * Time.fixedDeltaTime;

            walkSpeed = Mathf.MoveTowards(walkSpeed, moveAnim, accel);

            float currentSpeed = DoRun ? _speed * _runMultiply : _speed;

            if (DoRun && walkSpeed < 0.1) { DoRun = false; }

            Vector3 forward = _camera.transform.forward;
            Vector3 right = _camera.transform.right;

            forward.y = 0;
            right.y = 0;
            forward.Normalize();
            right.Normalize();

            Vector3 movement = (forward * _move.y + right * _move.x);
            Vector3 velocity = _rigidBody.linearVelocity;
            velocity.x = movement.x * currentSpeed;
            velocity.z = movement.z * currentSpeed;
            _rigidBody.linearVelocity = velocity;
        }

        void HandledMove(Vector2 value)
        {
            _move = value;
        }

        void HandledRunToggle()
        {
            DoRun = !DoRun;
        }
    }
}

