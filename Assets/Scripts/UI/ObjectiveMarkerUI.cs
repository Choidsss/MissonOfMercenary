using TMPro;
using UnityEngine;

namespace MIssionOfMercenary
{
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public class ObjectiveMarkerUI : MonoBehaviour
    {
        [SerializeField] Camera _playerCamera;
        [SerializeField] DialogueTrigger[] _objectives;
        [SerializeField] TMP_Text _distanceText;
        [SerializeField, Min(0f)] float _edgePadding = 16f;

        int _firstObjectiveIndex;
        RectTransform _marker;
        RectTransform _parent;
        CanvasGroup _group;
        Canvas _canvas;

        void Awake()
        {
            _marker = (RectTransform)transform;
            _parent = transform.parent as RectTransform;
            _group = GetComponent<CanvasGroup>();
            _canvas = GetComponentInParent<Canvas>()?.rootCanvas;
            _group.blocksRaycasts = false;
            _group.interactable = false;
            _group.alpha = 0f;
        }

        void LateUpdate()
        {
            RefreshMarker(GetCurrentObjective());
        }

        void RefreshMarker(DialogueTrigger objective)
        {
            if (objective == null || _playerCamera == null || !_playerCamera.isActiveAndEnabled ||
                _parent == null || _canvas == null)
            {
                _group.alpha = 0f;
                return;
            }

            Vector3 target = objective.transform.position;
            Camera uiCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_parent, GetScreenPoint(target), uiCamera, out Vector2 point))
            {
                _group.alpha = 0f;
                return;
            }

            _marker.position = _parent.TransformPoint(ClampToBounds(point));
            _group.alpha = 1f;
            UpdateDistanceText(target);
        }

        Vector2 GetScreenPoint(Vector3 target)
        {
            Vector3 screen = _playerCamera.WorldToScreenPoint(target);
            if (screen.z > 0f)
            {
                return screen;
            }

            Rect view = _playerCamera.pixelRect;
            Vector2 direction = (Vector2)screen - view.center;
            direction = direction.sqrMagnitude < 0.01f ? Vector2.down : -direction.normalized;
            return view.center + direction * (view.width + view.height);
        }

        Vector2 ClampToBounds(Vector2 point)
        {
            Rect bounds = _parent.rect;
            Vector2 margin = _marker.rect.size * 0.5f + Vector2.one * _edgePadding;
            Vector2 limit = Vector2.Max(Vector2.zero, bounds.size * 0.5f - margin);
            Vector2 offset = point - bounds.center;
            float ratio = Mathf.Max(Mathf.Abs(offset.x) / Mathf.Max(limit.x, 0.01f),
                Mathf.Abs(offset.y) / Mathf.Max(limit.y, 0.01f));
            return bounds.center + offset / Mathf.Max(1f, ratio);
        }

        void UpdateDistanceText(Vector3 target)
        {
            if (_distanceText != null)
            {
                float distance = Vector3.Distance(_playerCamera.transform.position, target);
                _distanceText.SetText("{0} m", Mathf.Round(distance));
            }
        }

        public void AdvanceTo(DialogueTrigger objective)
        {
            if (_objectives == null || objective == null) return;
            int index = System.Array.IndexOf(_objectives, objective);
            if (index > _firstObjectiveIndex) _firstObjectiveIndex = index;
        }

        DialogueTrigger GetCurrentObjective()
        {
            if (_objectives != null)
            {
                for (int index = _firstObjectiveIndex; index < _objectives.Length; index++)
                {
                    DialogueTrigger objective = _objectives[index];
                    if (objective != null && !objective.HasTriggered)
                    {
                        return objective.isActiveAndEnabled ? objective : null;
                    }
                }
            }

            return null;
        }
    }
}
