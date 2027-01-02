using UnityEngine;

namespace MIssionOfMercenary
{
    public class WeaponIKData : MonoBehaviour
    {
        [Header("Hand Grip Points")]
        [SerializeField] Transform _leftGripPoint;
        [SerializeField] Transform _rightGripPoint;

        [SerializeField] bool _useLeftHandIK = false;

        [Header("AimPoint")]
        [SerializeField] Transform _weaponAimPoint;

        public Transform LeftGripPoint => _leftGripPoint;
        public Transform RightGripPoint => _rightGripPoint;
        public Transform WeaponAimPoint => _weaponAimPoint;
        public bool UseLeftHandIK => _useLeftHandIK;

        void Awake()
        {
            RefreshGripPoints();
        }

        void OnValidate()
        {
            RefreshGripPoints();
        }

        public void RefreshGripPoints()
        {
            if(_leftGripPoint != null && !_leftGripPoint.IsChildOf(transform))
            {
                _leftGripPoint = null;
            }

            if(_rightGripPoint != null && !_rightGripPoint.IsChildOf(transform))
            {
                _rightGripPoint = null;
            }

            Transform[] children = GetComponentsInChildren<Transform>(true);

            foreach(Transform child in children)
            {
                if (_weaponAimPoint == null && child.name == "WeaponAimPoint")
                {
                    _weaponAimPoint = child;
                }

                if (_leftGripPoint == null && child.name == "LeftGripPoint")
                {
                    _leftGripPoint = child;
                }

                if(_rightGripPoint == null && child.name == "RightGripPoint")
                {
                    _rightGripPoint = child;
                }

                if(_leftGripPoint != null && _rightGripPoint != null)
                {
                    break;
                }
            }

            if(_rightGripPoint == null)
            {
                Debug.LogWarning($"{name}: RightGripPoint를 찾지 못했습니다.", this);
            }
        }
    }
}
