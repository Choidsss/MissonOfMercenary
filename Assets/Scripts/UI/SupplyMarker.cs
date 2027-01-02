using UnityEngine;

namespace MIssionOfMercenary
{
    public class SupplyMarker : MonoBehaviour
    {
        [SerializeField] SpriteRenderer[] _renderers;

        [Header("Area")]
        [SerializeField, Min(0f)] float _areaRadius = 5f;
        [SerializeField, Min(0f)] float _visibleDistance = 60f;

        [Header("Icon")]
        [SerializeField, Min(0f)] float _sizePerDistance = 0.05f;
        [SerializeField, Min(0f)] float _minSize = 0.5f;
        [SerializeField, Min(0.01f)] float _fadeTime = 0.3f;

        Transform _player;
        Color[] _colors;
        float _alpha;

        private void Awake()
        {
            _colors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                _colors[i] = _renderers[i].color;
            }

            ApplyAlpha();
        }

        private void Start()
        {
            MissionOfMercenary.PlayerMove player = FindFirstObjectByType<MissionOfMercenary.PlayerMove>();
            if (player != null)
            {
                _player = player.transform;
            }
        }

        private void LateUpdate()
        {
            Camera viewCamera = Camera.main;
            float target = viewCamera != null && IsPlayerInRange() ? 1f : 0f;
            _alpha = Mathf.MoveTowards(_alpha, target, Time.deltaTime / _fadeTime);
            ApplyAlpha();

            if (_alpha <= 0f || viewCamera == null)
            {
                return;
            }

            Transform icon = _renderers[0].transform.parent;
            float distance = Vector3.Distance(viewCamera.transform.position, icon.position);
            icon.rotation = viewCamera.transform.rotation;
            icon.localScale = Vector3.one * Mathf.Max(_minSize, distance * _sizePerDistance);
        }

        private bool IsPlayerInRange()
        {
            if (_player == null)
            {
                return false;
            }

            Vector3 offset = _player.position - transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            return distance > _areaRadius && distance < _visibleDistance;
        }

        private void ApplyAlpha()
        {
            for (int i = 0; i < _renderers.Length; i++)
            {
                Color color = _colors[i];
                color.a *= _alpha;
                _renderers[i].color = color;
                _renderers[i].enabled = _alpha > 0f;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, _areaRadius);
        }
    }
}