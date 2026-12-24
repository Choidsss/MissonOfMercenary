using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MIssionOfMercenary
{
    // *** 결과 패널 바깥 오브젝트에 붙이고 각 UI를 인스펙터에서 연결한다.
    public class AimModeResultUI : MonoBehaviour
    {
        [SerializeField] TimeManager _timeManager;
        [SerializeField] EnemySpawneManager _spawnManager;
        [SerializeField] GameObject _resultPanel;
        [SerializeField] TextMeshProUGUI _killText;
        [SerializeField] TextMeshProUGUI _headText;
        [SerializeField] TextMeshProUGUI _bodyText;
        [SerializeField] TextMeshProUGUI _armText;
        [SerializeField] TextMeshProUGUI _legText;
        [SerializeField] TextMeshProUGUI _totalHitText;
        [SerializeField] PlayerLook _playerLook;
        CursorLockMode _previousCursorLock;
        bool _previousCursorVisible;
        bool _playerLookWasEnabled;
        bool _isShowing;
        // *** 결과창과 설정창이 같은 Esc 입력을 동시에 처리하지 않는다.
        public bool IsShowing => _isShowing;
        public int LastClosedFrame { get; private set; } = -1;

        private void Awake()
        {
            if (_playerLook == null)
            {
                _playerLook = FindFirstObjectByType<PlayerLook>();
            }

            if (_resultPanel != null)
            {
                _resultPanel.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (_timeManager != null)
            {
                _timeManager.RoundEnded += ShowResults;
            }
        }

        // *** 닫기 버튼을 배치하기 전에도 결과창에서 돌아갈 수 있다.
        private void Update()
        {
            if (_isShowing && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseResults();
            }
        }

        private void OnDisable()
        {
            CloseResults();
            if (_timeManager != null)
            {
                _timeManager.RoundEnded -= ShowResults;
            }
        }

        private void ShowResults()
        {
            if (_spawnManager == null)
            {
                return;
            }

            SetText(_killText, _spawnManager.KillCount);
            SetText(_headText, _spawnManager.HeadHits);
            SetText(_bodyText, _spawnManager.BodyHits);
            SetText(_armText, _spawnManager.ArmHits);
            SetText(_legText, _spawnManager.LegHits);
            SetText(_totalHitText, _spawnManager.TotalHits);
            if (_resultPanel != null && !_isShowing)
            {
                _isShowing = true;
                _previousCursorLock = Cursor.lockState;
                _previousCursorVisible = Cursor.visible;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                if (_playerLook != null)
                {
                    _playerLookWasEnabled = _playerLook.enabled;
                    _playerLook.enabled = false;
                }
                _timeManager.SetResultsOpen(true);
                _resultPanel.SetActive(true);
            }
        }

        // *** 결과창 닫기 버튼의 OnClick에 연결한다.
        public void CloseResults()
        {
            if (!_isShowing)
            {
                return;
            }

            _isShowing = false;
            LastClosedFrame = Time.frameCount;
            if (_resultPanel != null)
            {
                _resultPanel.SetActive(false);
            }

            if (_timeManager != null)
            {
                _timeManager.SetResultsOpen(false);
            }

            Cursor.lockState = _previousCursorLock;
            Cursor.visible = _previousCursorVisible;
            if (_playerLook != null)
            {
                _playerLook.enabled = _playerLookWasEnabled;
            }
        }

        private void SetText(TextMeshProUGUI text, int value)
        {
            if (text != null)
            {
                text.text = value.ToString();
            }
        }
    }
}
