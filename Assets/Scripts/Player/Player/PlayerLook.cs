using MissionOfMercenary;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class PlayerLook : MonoBehaviour
    {
        Rigidbody _rigidBody;

        [SerializeField] PlayerMouseSensitivity _mouseSensitivity;

        [SerializeField] InputReader _inputReader;

        [Header("Camera Component")]
        [SerializeField] Transform _cameraTransform;

        [Header("Camera Options")]
        [SerializeField] float _cameraSpeed = 1.0f;
        [SerializeField] float _cameraPitchSpeed = 1.0f;

        [Header("Mouse Inverty")]
        [SerializeField] public bool IsInverty { get; set; } = false;

        [Header("Set Moving Area")]
        [SerializeField] float _upperMovement = -80f;
        [SerializeField] float _lowerMovement = 90f;

        Vector2 _lookAngle;
        float _currentPitch;
        float _yRotation;

        public Transform ViewPivot => _cameraTransform;
        public Vector3 LookDirection { get; set; }

        private void Awake()
        {
            if (_mouseSensitivity == null)
            {
                _mouseSensitivity = GetComponent<PlayerMouseSensitivity>();
            }
        }

        private void Start()
        {
            _rigidBody = GetComponent<Rigidbody>();
        }

        void Update()
        {
            Look();
        }

        void FixedUpdate()
        {
            Quaternion rotationY = Quaternion.Euler(0, _yRotation, 0);
            _rigidBody.MoveRotation(_rigidBody.rotation * rotationY);
        }

        private void OnEnable()
        {
            _inputReader.OnLookEvent += HandledLook;
        }

        private void OnDisable()
        {
            _inputReader.OnLookEvent -= HandledLook;
        }

        void Look()
        {
            DoLook();
            LookDirection = this.transform.forward;
            _lookAngle = Vector2.zero;
        }

        void DoLook()
        {
            float sensitivity = _mouseSensitivity != null ? _mouseSensitivity.Sensitivity : 1f;
            float pitchDelta = _lookAngle.y * sensitivity;
            _currentPitch += IsInverty ? pitchDelta : -pitchDelta;

            _currentPitch = Mathf.Clamp(_currentPitch, _upperMovement, _lowerMovement);

            _yRotation = _lookAngle.x * _cameraSpeed * sensitivity;

            _cameraTransform.localEulerAngles = new Vector3(_currentPitch * _cameraPitchSpeed, 0, 0);
        }

        void HandledLook(Vector2 value)
        {
            _lookAngle = value;
        }
    }
}
