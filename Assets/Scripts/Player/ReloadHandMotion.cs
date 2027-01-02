using System.Collections;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class ReloadHandMotion : MonoBehaviour, IPlayerWeaponBindable
    {
        [Header("Default Reload Motion")]
        [SerializeField] bool _useDefaultReloadMotion;
        [SerializeField] Vector3 _defaultLowerOffset = new Vector3(0f, -0.3f, 0f);
        [SerializeField, Min(0.01f)] float _defaultTransitionDuration = 0.2f;

        [Header("Reload Phase Time Weights")]
        [SerializeField, Min(0.01f)] float _reachMagazineTimeWeight = 1f;
        [SerializeField, Min(0.01f)] float _pullOutTimeWeight = 1f;
        [SerializeField, Min(0.01f)] float _insertTimeWeight = 1f;
        [SerializeField, Min(0.01f)] float _returnHandTimeWeight = 1f;

        [SerializeField] WeaponIKController _weaponIKController;

        [SerializeField] Transform _normalGripPoint;
        [SerializeField] Transform _magazineGrapPoint;
        [SerializeField] Transform _reloadHandTarget;

        [Header("Magazine")]
        [SerializeField] Transform _magazine;
        [SerializeField] Transform _magazinePullOutPoint;

        public bool IsReady => _useDefaultReloadMotion
            ? _defaultMotionRoot != null && _defaultMotionRoot.parent != null
            : _weaponIKController != null && _normalGripPoint != null && _magazineGrapPoint != null && _reloadHandTarget != null && _magazine != null
              && _magazinePullOutPoint != null;

        Transform _weaponPivot;
        Transform _defaultMotionRoot;
        PlayerAimController _playerAimController;
        Transform _originalMotionParent;
        Transform _defaultMotionParent;
        int _originalMotionSiblingIndex;

        Transform _magazineOriginalParent;
        Vector3 _magazineOriginalPosition;
        Quaternion _magazineOriginalRotation;
        Vector3 _magazineOriginalScale;

        bool _isMagazineAttached;

        private void Awake()
        {
            PlayerWeaponContext weaponContext = GetComponentInParent<PlayerWeaponContext>();
            if (weaponContext != null)
            {
                _weaponPivot = weaponContext.WeaponPivot;
                _playerAimController = weaponContext.PlayerAimController;
                ResolveDefaultMotionRoot(weaponContext);
            }

            if(_weaponIKController == null)
            {
                _weaponIKController = GetComponentInParent<WeaponIKController>();
            }
        }

        private void OnDisable()
        {
            Cancel();
        }

        public IEnumerator Play(float duration)
        {
            if (!IsReady) { yield break; }

            duration = Mathf.Max(0.1f, duration);

            if (_useDefaultReloadMotion)
            {
                yield return PlayDefaultReload(duration);
                yield break;
            }

            float reachWeight = Mathf.Max(0.01f, _reachMagazineTimeWeight);
            float pullWeight = Mathf.Max(0.01f, _pullOutTimeWeight);
            float insertWeight = Mathf.Max(0.01f, _insertTimeWeight);
            float returnWeight = Mathf.Max(0.01f, _returnHandTimeWeight);
            float timePerWeight = duration / (reachWeight + pullWeight + insertWeight + returnWeight);

            _reloadHandTarget.SetPositionAndRotation(_normalGripPoint.position, _normalGripPoint.rotation);

            _weaponIKController.SetLeftHandOverride(_reloadHandTarget);

            yield return MoveTarget(
                _normalGripPoint,
                _magazineGrapPoint,
                timePerWeight * reachWeight);

            AttachMagazine();

            yield return MoveTarget(
                _magazineGrapPoint,
                _magazinePullOutPoint,
                timePerWeight * pullWeight);

            yield return MoveTarget(
                _magazinePullOutPoint,
                _magazineGrapPoint,
                timePerWeight * insertWeight);

            RestoreMagazine();

            yield return MoveTarget(
                _magazineGrapPoint,
                _normalGripPoint,
                timePerWeight * returnWeight);

            Cancel();
        }

        IEnumerator PlayDefaultReload(float duration)
        {
            _originalMotionParent = _defaultMotionRoot.parent;
            _originalMotionSiblingIndex = _defaultMotionRoot.GetSiblingIndex();
            GameObject motionObject = new GameObject("Default Reload Motion");
            _defaultMotionParent = motionObject.transform;
            _defaultMotionParent.SetParent(_originalMotionParent, false);
            _defaultMotionParent.SetSiblingIndex(_originalMotionSiblingIndex);
            _defaultMotionRoot.SetParent(_defaultMotionParent, false);
            _playerAimController?.SetReloadMotionActive(true);

            float transitionDuration = Mathf.Min(Mathf.Max(0.01f, _defaultTransitionDuration), duration * 0.5f);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float lowerProgress = Mathf.Clamp01(elapsed / transitionDuration);
                float raiseProgress = Mathf.Clamp01((duration - elapsed) / transitionDuration);
                float progress = Mathf.SmoothStep(0f, 1f, Mathf.Min(lowerProgress, raiseProgress));
                _defaultMotionParent.localPosition = _defaultLowerOffset * progress;
                yield return null;
                elapsed += Time.deltaTime;
            }

            Cancel();
        }

        IEnumerator MoveTarget(Transform from, Transform to, float duration)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));

                _reloadHandTarget.SetPositionAndRotation(Vector3.Lerp(from.position, to.position, t), Quaternion.Slerp(from.rotation, to.rotation, t));

                yield return null;
            }

            _reloadHandTarget.SetPositionAndRotation(to.position, to.rotation);
        }

        void AttachMagazine()
        {
            if (_isMagazineAttached || _magazine == null) { return; }
            
            _magazineOriginalPosition = _magazine.localPosition;
            _magazineOriginalRotation = _magazine.localRotation;
            _magazineOriginalParent = _magazine.parent;
            _magazineOriginalScale = _magazine.localScale;

            _magazine.SetParent(_reloadHandTarget);
            _isMagazineAttached = true;
        }

        void RestoreMagazine()
        {
            if (!_isMagazineAttached) { return; }
                
            if(_magazine != null)
            {
                _magazine.SetParent(_magazineOriginalParent, false);
                _magazine.SetLocalPositionAndRotation(_magazineOriginalPosition, _magazineOriginalRotation);
                _magazine.localScale = _magazineOriginalScale;
            }

            _isMagazineAttached = false;
        }

        public bool BindPlayer(PlayerWeaponContext weaponContext)
        {
            if (weaponContext == null || weaponContext.WeaponIKController == null)
            {
                return false;
            }

            RefreshMagazineReference();
            _weaponIKController = weaponContext.WeaponIKController;
            _weaponPivot = weaponContext.WeaponPivot;
            _playerAimController = weaponContext.PlayerAimController;
            ResolveDefaultMotionRoot(weaponContext);

            if (!IsReady)
            {
                Debug.LogWarning($"{name}: 재장전 포인트가 완성되지 않아 재장전 손 모션을 생략합니다.", this);
            }

            return true;
        }

        public void RefreshMagazineReference()
        {
            if (_magazine != null && _magazine.IsChildOf(transform))
            {
                return;
            }

            Transform foundMagazine = null;
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
            {
                if (!child.name.EndsWith("_Mag", System.StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (foundMagazine != null)
                {
                    Debug.LogWarning($"{name}: 탄창 후보가 여러 개라 Magazine을 직접 연결해야 합니다.", this);
                    _magazine = null;
                    return;
                }

                foundMagazine = child;
            }

            _magazine = foundMagazine;
        }

        void ResolveDefaultMotionRoot(PlayerWeaponContext weaponContext)
        {
            _defaultMotionRoot = null;
            if (_weaponPivot == null || weaponContext == null)
            {
                return;
            }

            Animator animator = _weaponPivot.GetComponentInParent<Animator>();
            if (animator != null && animator.transform != weaponContext.transform && animator.transform.IsChildOf(weaponContext.transform))
            {
                _defaultMotionRoot = animator.transform;
            }
        }

        public void Cancel()
        {
            RestoreMagazine();

            if (_defaultMotionParent != null)
            {
                if (_defaultMotionRoot != null && _defaultMotionRoot.parent == _defaultMotionParent && _originalMotionParent != null)
                {
                    _defaultMotionRoot.SetParent(_originalMotionParent, false);
                    _defaultMotionRoot.SetSiblingIndex(_originalMotionSiblingIndex);
                }

                Destroy(_defaultMotionParent.gameObject);
                _defaultMotionParent = null;
                _originalMotionParent = null;
                _playerAimController?.SetReloadMotionActive(false);
            }

            if (_weaponIKController != null)
            {
                _weaponIKController.ClearLeftHandOverride(_reloadHandTarget);
            }
        }
    }
}
