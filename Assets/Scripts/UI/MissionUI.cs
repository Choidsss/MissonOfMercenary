using TMPro;
using UnityEngine;
using DG.Tweening;

namespace MIssionOfMercenary
{
    public class MissionUI : MonoBehaviour
    {
        [Header("MissionUI")]
        [SerializeField] GameObject _missionPanel;
        [SerializeField] TextMeshProUGUI _descriptionText;
        [SerializeField] TextMeshProUGUI _progressText;

        [Header("Animation")]
        [SerializeField, Min(0f)] float _slideDistance = 300f; 
        [SerializeField, Min(0.01f)] float _animationDuration = 0.4f; 
        [SerializeField, Min(0f)] float _completionDisplayTime = 2f; 

        IMission _mission;

        RectTransform _panelRect;
        CanvasGroup _canvasGroup;
        Vector2 _originalPosition;

        //Sequence _animationSequence;
        DG.Tweening.Sequence _animationSequence;
        bool _completionAnimationStarted;

        private void Awake()
        {
            _panelRect = _missionPanel.GetComponent<RectTransform>();
            _canvasGroup = _missionPanel.GetComponent<CanvasGroup>();

            if (_canvasGroup == null)
            {
                _canvasGroup = _missionPanel.AddComponent<CanvasGroup>();
            }

            _originalPosition = _panelRect.anchoredPosition;
        }

        public void SetMission(IMission mission)
        {
            ClearMission();

            _mission = mission;

            if (_mission == null)
            {
                return;
            }

            _completionAnimationStarted = false;
            _mission.Changed += Refresh;
            _missionPanel.SetActive(true);

            PlayEnterAnimation();
            Refresh();
        }

        private void OnDestroy()
        {
            ClearMission();
        }

        public void ClearMission()
        {
            if (_mission != null)
            {
                _mission.Changed -= Refresh;
                _mission = null;
            }

            if (_animationSequence != null)
            {
                _animationSequence.Kill();
                _animationSequence = null;
            }

            if (_missionPanel != null)
            {
                _missionPanel.SetActive(false);
            }
        }

        void Refresh()
        {
            if(_mission == null)
            {
                return;
            }

            _descriptionText.text = _mission.Description;
            _progressText.text = _mission.IsComplete ? "미션 완료" : _mission.ProgressText;

            if (_mission.IsComplete && !_completionAnimationStarted)
            {
                _completionAnimationStarted = true;
                PlayCompletionAnimation();
            }
        }

        void PlayEnterAnimation()
        {
            if (_animationSequence != null)
            {
                _animationSequence.Kill();
            }

            Vector2 startPosition = _originalPosition + Vector2.left * _slideDistance;

            _panelRect.anchoredPosition = startPosition;
            _canvasGroup.alpha = 0f;

            _animationSequence = DOTween.Sequence();
            _animationSequence.Append(_panelRect.DOAnchorPos(_originalPosition, _animationDuration).SetEase(Ease.OutCubic));
            _animationSequence.Join(_canvasGroup.DOFade(1f, _animationDuration));
        }

        void PlayCompletionAnimation()
        {
            if (_animationSequence != null)
            {
                _animationSequence.Kill();
            }

            _animationSequence = DOTween.Sequence();
            _animationSequence.AppendInterval(_completionDisplayTime);

            Vector2 exitPosition = _originalPosition + Vector2.left * _slideDistance;

            _animationSequence.Append(_panelRect.DOAnchorPos(exitPosition, _animationDuration).SetEase(Ease.InCubic));
            _animationSequence.Join(_canvasGroup.DOFade(0f, _animationDuration));

            _animationSequence.OnComplete(() => _missionPanel.SetActive(false));
        }
    }
}
