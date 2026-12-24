using UnityEngine;

namespace MIssionOfMercenary
{
    public class CrossHairUI : MonoBehaviour
    {
        [SerializeField] RectTransform _top;
        [SerializeField] RectTransform _bottom;
        [SerializeField] RectTransform _left;
        [SerializeField] RectTransform _right;

        [Header("Shot Spread")]
        [SerializeField, Min(0f)] float _spreadPerShot = 8f;
        [SerializeField, Min(0f)] float _maxSpread = 30f;
        [SerializeField, Min(0f)] float _returnSpeed = 40f;

        [Header("Movement Spread")]
        [SerializeField] MissionOfMercenary.PlayerMove _playerMove;
        // *** 추가: 실제 조준 상태를 확인해 크로스헤어 표시를 관리한다.
        [SerializeField] PlayerAimController _playerAimController;
        [SerializeField, Min(0f)] float _walkSpread = 12f;
        [SerializeField, Min(0f)] float _moveSpreadSpeed = 40f;

        Vector2 _topOrigin;
        Vector2 _bottomOrigin;
        Vector2 _leftOrigin;
        Vector2 _rightOrigin;
        float _spread;
        float _movementSpread;
        bool _isMoving;
        CanvasGroup _visibilityGroup;
        float _originalAlpha;
        bool _isSettingsOpen;

        void Awake()
        {
            // *** 추가: UI 자체는 활성 상태로 두어 조준 해제도 계속 감지한다.
            _visibilityGroup = GetComponent<CanvasGroup>();
            if (_visibilityGroup == null)
            {
                _visibilityGroup = gameObject.AddComponent<CanvasGroup>();
            }
            _originalAlpha = _visibilityGroup.alpha;
            if (_playerAimController == null && _playerMove != null)
            {
                _playerAimController = _playerMove.GetComponent<PlayerAimController>();
            }

            if (_top != null)
            {
                _topOrigin = _top.anchoredPosition;
            }

            if (_bottom != null)
            {
                _bottomOrigin = _bottom.anchoredPosition;
            }

            if (_left != null)
            {
                _leftOrigin = _left.anchoredPosition;
            }

            if (_right != null)
            {
                _rightOrigin = _right.anchoredPosition;
            }
        }

        void Update()
        {
            // *** 추가: 무기 교체 등으로 조준이 해제된 경우도 함께 반영한다.
            bool isAiming = _playerAimController != null &&
                _playerAimController.isActiveAndEnabled && _playerAimController.IsAiming;
            _visibilityGroup.alpha = isAiming || _isSettingsOpen ? 0f : _originalAlpha;

            // 추가: 기존 이동 상태를 연결한 경우 걷기/정지를 자동 반영.
            if (_playerMove != null)
            {
                SetMoving(_playerMove.isActiveAndEnabled && _playerMove.walkSpeed > 0.1f);
            }

            // 추가: 이동 퍼짐은 초당 일정 속도로 변화하고 사격 퍼짐은 별도로 복귀.
            float targetSpread = _isMoving ? _walkSpread : 0f;
            _movementSpread = Mathf.MoveTowards(
                _movementSpread, targetSpread, _moveSpreadSpeed * Time.deltaTime);
            _spread = Mathf.MoveTowards(_spread, 0f, _returnSpeed * Time.deltaTime);
            ApplySpread();
        }

        // *** 설정창이 열리면 조준 상태와 관계없이 크로스헤어를 숨긴다.
        public void SetSettingsOpen(bool isOpen)
        {
            _isSettingsOpen = isOpen;
            if (_visibilityGroup != null)
            {
                bool isAiming = _playerAimController != null &&
                    _playerAimController.isActiveAndEnabled && _playerAimController.IsAiming;
                _visibilityGroup.alpha = isAiming || _isSettingsOpen ? 0f : _originalAlpha;
            }
        }

        private void OnDisable()
        {
            if (_visibilityGroup != null)
            {
                _visibilityGroup.alpha = _originalAlpha;
            }
            _spread = 0f;
            _movementSpread = 0f;
            _isMoving = false;
            ApplySpread();
        }

        // 추가: 이동 중 반복 호출해도 누적되지 않는 걷기 상태 설정 함수.
        public void SetMoving(bool isMoving)
        {
            _isMoving = isMoving;
        }

        public void OnShot()
        {
            _spread = Mathf.Clamp(_spread + _spreadPerShot, 0f, _maxSpread);
            ApplySpread();
        }

        void ApplySpread()
        {
            float totalSpread = Mathf.Clamp(_movementSpread + _spread, 0f, _maxSpread);
            if (_top != null)
            {
                _top.anchoredPosition = _topOrigin + Vector2.up * totalSpread;
            }

            if (_bottom != null)
            {
                _bottom.anchoredPosition = _bottomOrigin + Vector2.down * totalSpread;
            }

            if (_left != null)
            {
                _left.anchoredPosition = _leftOrigin + Vector2.left * totalSpread;
            }

            if (_right != null)
            {
                _right.anchoredPosition = _rightOrigin + Vector2.right * totalSpread;
            }
        }
    }
}
