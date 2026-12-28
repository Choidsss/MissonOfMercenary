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
        [SerializeField] float _lowerMovement = 90f; //양수가 얼만큼 아래로 내려도 되는가

        Vector2 _lookAngle; //이번 프레임에 얼마나 움직였는가
        float _currentPitch; //상하 각도 누적
        float _yRotation;

        public Transform ViewPivot => _cameraTransform;
        public Vector3 LookDirection { get; set; }

        private void Awake()
        {
            // Added: use the settings on the same player unless explicitly assigned.
            if (_mouseSensitivity == null)
            {
                _mouseSensitivity = GetComponent<PlayerMouseSensitivity>();
            }
        }

        private void Start()
        {
            _rigidBody = GetComponent<Rigidbody>();
        }

        // Update is called once per frame
        void Update()
        {
            Look();
        }

        void FixedUpdate()
        {
            // 리지드바디 회전만 FixedUpdate에서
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

        //회전 로직을 부르는 함수
        void Look()
        {
            DoLook();
            LookDirection = this.transform.forward;
            _lookAngle = Vector2.zero;
        }

        void DoLook()
        {
            // Added: apply the user multiplier to input, not the accumulated pitch.
            float sensitivity = _mouseSensitivity != null ? _mouseSensitivity.Sensitivity : 1f;
            float pitchDelta = _lookAngle.y * sensitivity;
            _currentPitch += IsInverty ? pitchDelta : -pitchDelta;

            _currentPitch = Mathf.Clamp(_currentPitch, _upperMovement, _lowerMovement); //상하 회전의 누적 움직임 값

            _yRotation = _lookAngle.x * _cameraSpeed * sensitivity;

            _cameraTransform.localEulerAngles = new Vector3(_currentPitch * _cameraPitchSpeed, 0, 0);
        }


        void HandledLook(Vector2 value)
        {
            _lookAngle = value;
        }
    }
}
