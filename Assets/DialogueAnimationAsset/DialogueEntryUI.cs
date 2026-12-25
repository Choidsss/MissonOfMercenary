using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;

namespace MIssionOfMercenary
{
    [RequireComponent(typeof(CanvasGroup))]
    public class DialogueEntryUI : MonoBehaviour
    {
        [Header("Dialogue Text")]
        [SerializeField] TextMeshProUGUI _speakerText;
        [SerializeField] TextMeshProUGUI _messageText;
        // *** 추가: 화자 이름에 따라 표시 색상을 조회한다.
        [SerializeField] DialogueSpeakerColors _speakerColors;

        CanvasGroup _canvasGroup;
        RectTransform _rectTransform;
        Coroutine _animationRoutine;
        LocalizedString _localizedMassage;

        void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            _rectTransform = GetComponent<RectTransform>();
        }

        private void OnDestroy()
        {
            if (_localizedMassage != null)
            {
                _localizedMassage.StringChanged -= UpdateMessageText;
            }
        }

        public void Initialize(DialogueLine line, float fadeDuration)
        {
            if (line == null)
            {
                return;
            }

            _speakerText.text = line.Speaker;
            // *** 추가: 색상 목록이 연결된 경우에만 이름 색을 변경한다.
            if (_speakerColors != null)
            {
                _speakerText.color = _speakerColors.GetColor(line.Speaker);
            }
            _messageText.text = line.Message;
            _localizedMassage = line.LocalizedMessage;

            if (_localizedMassage != null && !_localizedMassage.IsEmpty)
            {
                _localizedMassage.StringChanged += UpdateMessageText;
            }

            _canvasGroup.alpha = 0f;

            if(_animationRoutine != null)
            {
                StopCoroutine( _animationRoutine );
            }

            _animationRoutine = StartCoroutine(FadeInRoutine(fadeDuration));
        }

        public void MoveUpAndFadeOut(float moveDistance, float duration)
        {
            if(_animationRoutine != null)
            {
                StopCoroutine(_animationRoutine);
            }

            _animationRoutine = StartCoroutine(MoveUpAndFadeOutRoutine(moveDistance, duration));
        }

        IEnumerator FadeInRoutine(float duration)
        {
            duration = Mathf.Max(0.01f, duration);
            float elapsedTime = 0f;

            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;

                float ratio = Mathf.Clamp01(elapsedTime / duration);
                ratio = Mathf.SmoothStep(0f, 1f, ratio);

                yield return null;
            }

            _canvasGroup.alpha = 1f;
            _animationRoutine = null;
        }

        IEnumerator MoveUpAndFadeOutRoutine(float moveDistance, float duration)
        {
            duration = Mathf.Max(0.01f, duration);
            float elapsedTime = 0f;

            Vector2 startPosition = _rectTransform.anchoredPosition;
            Vector2 endPosition = startPosition + Vector2.up * moveDistance;
            float startAlpha = _canvasGroup.alpha;

            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;

                float ratio = Mathf.Clamp01(elapsedTime / duration);
                ratio = Mathf.SmoothStep(0f, 1f, ratio);

                _rectTransform.anchoredPosition = Vector2.Lerp(startPosition, endPosition, ratio);
                _canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, ratio);

                yield return null;
            }

            _rectTransform.anchoredPosition = endPosition;
            _canvasGroup.alpha = 0f;
            _animationRoutine = null;

            Destroy(gameObject);
        }

        void UpdateMessageText(string message)
        {
            _messageText.text = message;
        }
    }
}
