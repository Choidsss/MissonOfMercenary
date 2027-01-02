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
        [SerializeField, Min(0.01f)] float _roundDuration = 30f;
        [SerializeField] AimModeStartTarget _startTarget;

        public event System.Action RoundEnded;

        TextMeshProUGUI _roundTimerText;

        bool _hasStarted;
        bool _resultsOpen;

        void Awake()
        {
            if (_countdownText == null)
            {
                CreateCountdownUI();
            }

            _countdownText.gameObject.SetActive(false);
            CreateRoundTimerUI();
        }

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

            _countdownText.gameObject.SetActive(false);
            _roundTimerText.gameObject.SetActive(false);
            _spawnManager.ClearSpawnedEnemies();
            _hasStarted = false;
            _startTarget.gameObject.SetActive(true);
            RoundEnded?.Invoke();
        }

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
