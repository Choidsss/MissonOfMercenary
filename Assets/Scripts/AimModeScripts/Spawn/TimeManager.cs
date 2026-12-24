using System.Collections;
using TMPro;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class TimeManager : MonoBehaviour
    {
        [SerializeField] EnemySpawneManager _spawnManager;
        [SerializeField] TextMeshProUGUI _countdownText;
        [SerializeField, Min(0.01f)] float _stepDuration = 1f;
        // *** 한 회차의 제한 시간과 종료 후 다시 표시할 시작 표적이다.
        [SerializeField, Min(0.01f)] float _roundDuration = 30f;
        [SerializeField] AimModeStartTarget _startTarget;

        // *** 회차가 끝나면 결과 UI가 집계된 값을 읽을 수 있다.
        public event System.Action RoundEnded;

        TextMeshProUGUI _roundTimerText;

        bool _hasStarted;
        bool _resultsOpen;

        void Awake()
        {
            // *** 별도로 연결한 TMP가 없으면 화면 중앙에 기본 카운트다운을 만든다.
            if (_countdownText == null)
            {
                CreateCountdownUI();
            }

            _countdownText.gameObject.SetActive(false);
            // *** 남은 시간은 준비 카운트다운과 별도로 화면 위에 표시한다.
            CreateRoundTimerUI();
        }

        // *** 시작 표적은 이 함수의 성공 여부로 중복 타격을 막는다.
        public bool StartCountdown()
        {
            if (_hasStarted || _resultsOpen || !isActiveAndEnabled || _spawnManager == null || !_spawnManager.isActiveAndEnabled || _startTarget == null)
            {
                return false;
            }

            _hasStarted = true;
            StartCoroutine(CountdownRoutine());
            return true;
        }

        // *** 결과창이 열려 있는 동안 새 회차를 시작하지 않는다.
        public void SetResultsOpen(bool isOpen)
        {
            _resultsOpen = isOpen;
        }

        IEnumerator CountdownRoutine()
        {
            _countdownText.gameObject.SetActive(true);
            for (int count = 3; count > 0; count--)
            {
                _countdownText.text = count.ToString();
                yield return new WaitForSeconds(_stepDuration);
            }

            _countdownText.text = "GO!";
            // *** GO와 동시에 회차를 시작하고 제한 시간을 센다.
            _spawnManager.SpawnInitialEnemies();
            _roundTimerText.gameObject.SetActive(true);
            float remainingTime = _roundDuration;
            float goRemainingTime = _stepDuration;
            while (remainingTime > 0f)
            {
                _roundTimerText.text = Mathf.CeilToInt(remainingTime).ToString();
                yield return null;
                remainingTime -= Time.deltaTime;
                goRemainingTime -= Time.deltaTime;
                if (goRemainingTime <= 0f && _countdownText.gameObject.activeSelf)
                {
                    _countdownText.gameObject.SetActive(false);
                }
            }

            // *** 남은 적을 정리하고 시작 표적을 다시 켜 다음 회차를 준비한다.
            _countdownText.gameObject.SetActive(false);
            _roundTimerText.gameObject.SetActive(false);
            _spawnManager.ClearSpawnedEnemies();
            _hasStarted = false;
            _startTarget.gameObject.SetActive(true);
            RoundEnded?.Invoke();
        }

        // *** 별도 설정 없이도 제한 시간이 보이도록 상단 타이머를 생성한다.
        void CreateRoundTimerUI()
        {
            GameObject canvasObject = new GameObject("Aim Mode Timer Canvas", typeof(Canvas));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            GameObject textObject = new GameObject("Round Timer", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(canvasObject.transform, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -70f);
            rect.sizeDelta = new Vector2(240f, 100f);

            _roundTimerText = textObject.GetComponent<TextMeshProUGUI>();
            _roundTimerText.fontSize = 60f;
            _roundTimerText.alignment = TextAlignmentOptions.Center;
            _roundTimerText.raycastTarget = false;
            textObject.SetActive(false);
        }

        void CreateCountdownUI()
        {
            GameObject canvasObject = new GameObject("Aim Mode Countdown Canvas", typeof(Canvas));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            GameObject textObject = new GameObject("Countdown", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(canvasObject.transform, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(400f, 200f);

            _countdownText = textObject.GetComponent<TextMeshProUGUI>();
            _countdownText.fontSize = 90f;
            _countdownText.alignment = TextAlignmentOptions.Center;
            _countdownText.raycastTarget = false;
        }
    }
}
