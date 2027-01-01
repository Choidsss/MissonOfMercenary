using System.Collections.Generic;
using UnityEngine;

namespace MIssionOfMercenary
{
    // 자식으로 있는 불에 플레이어가 가까이 가면 일정 간격으로 피해를 준다.
    public class FireDamageArea : MonoBehaviour
    {
        const int CIRCLE_SEGMENT_COUNT = 32;

        [Header("Damage")]
        [SerializeField, Min(0)] int _damage = 10;
        [SerializeField, Min(0.1f)] float _interval = 2f;

        // 불 오브젝트의 이름에 있는 크기(Big, Medium, Small)에 따라 정해진다.
        [Header("Radius")]
        [SerializeField, Min(0f)] float _bigRadius = 2.5f;
        [SerializeField, Min(0f)] float _mediumRadius = 1.8f;
        [SerializeField, Min(0f)] float _smallRadius = 1.2f;
        [SerializeField, Min(0f)] float _heightRange = 3f;

        readonly List<Transform> _fires = new List<Transform>();
        PlayerHealth _playerHealth;
        float _nextDamageTime;

        private void Start()
        {
            // 불타는 소리는 설정창의 효과음 크기를 따른다.
            gameObject.AddComponent<SoundCategoryGroup>();
            _playerHealth = FindFirstObjectByType<PlayerHealth>();
            foreach (Transform fire in transform)
            {
                if (IsFire(fire)) _fires.Add(fire);
            }
        }

        private void Update()
        {
            // 불이 겹친 곳에서도 간격마다 한 번만 피해를 준다.
            if (_playerHealth == null || _playerHealth.CurrentHealth <= 0 || Time.time < _nextDamageTime)
            {
                return;
            }

            if (IsNearFire(_playerHealth.transform.position))
            {
                _nextDamageTime = Time.time + _interval;
                _playerHealth.PlayerChangeHealth(_damage);
            }
        }

        private bool IsNearFire(Vector3 playerPosition)
        {
            foreach (Transform fire in _fires)
            {
                if (fire == null || !fire.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Vector3 offset = playerPosition - fire.position;
                if (Mathf.Abs(offset.y) > _heightRange)
                {
                    continue;
                }

                offset.y = 0f;
                float radius = GetRadius(fire);
                if (offset.sqrMagnitude <= radius * radius)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsFire(Transform target)
        {
            return target.name.Contains("Fire");
        }

        private float GetRadius(Transform fire)
        {
            if (fire.name.Contains("Small")) return _smallRadius;
            if (fire.name.Contains("Medium")) return _mediumRadius;
            return _bigRadius;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            foreach (Transform fire in transform)
            {
                if (IsFire(fire)) DrawCircle(fire.position, GetRadius(fire));
            }
        }

        private void DrawCircle(Vector3 center, float radius)
        {
            Vector3 previous = center + Vector3.forward * radius;
            for (int i = 1; i <= CIRCLE_SEGMENT_COUNT; i++)
            {
                Vector3 next = center + Quaternion.Euler(0f, 360f * i / CIRCLE_SEGMENT_COUNT, 0f) * Vector3.forward * radius;
                Gizmos.DrawLine(previous, next);
                previous = next;
            }
        }
    }
}