using System.Collections;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class ReloadHandMotion : MonoBehaviour, IPlayerWeaponBindable
    {
        // *** 기본 모션은 탄창 포인트 없이 총과 손을 함께 내렸다가 올린다.
        [Header("Default Reload Motion")]
        [SerializeField] bool _useDefaultReloadMotion;
        [SerializeField] Vector3 _defaultLowerOffset = new Vector3(0f, -0.3f, 0f);
        [SerializeField, Min(0.01f)] float _defaultTransitionDuration = 0.2f;

        // 값이 클수록 해당 구간에 더 많은 시간을 배분한다. By Codex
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

        // *** 기본 모션은 손 모델과 무기가 함께 속한 Animator 계층이 필요하다.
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
            // *** 기존 Player에 이미 장착된 총도 공유 참조를 자동으로 찾는다.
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

            // *** 기본 방식은 상세 탄창 모션과 별도로 처리한다.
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

            // 1. 왼손이 탄창을 잡는 위치로 이동.
            yield return MoveTarget(
                _normalGripPoint,
                _magazineGrapPoint,
                timePerWeight * reachWeight);

            AttachMagazine();

            // 2. 손과 탄창을 함께 아래로 이동.
            yield return MoveTarget(
                _magazineGrapPoint,
                _magazinePullOutPoint,
                timePerWeight * pullWeight);

            // 3. 손과 탄창을 다시 삽입 위치로 이동.
            yield return MoveTarget(
                _magazinePullOutPoint,
                _magazineGrapPoint,
                timePerWeight * insertWeight);

            RestoreMagazine();

            // 4. 탄창은 총에 남기고 왼손만 기본 자세로 복귀. 
            yield return MoveTarget(
                _magazineGrapPoint,
                _normalGripPoint,
                timePerWeight * returnWeight);

            Cancel();
        }

        // *** 손 모델과 무기의 Animator 계층 전체를 내려 양손이 함께 이동한다.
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
                Debug.Log("weaponContext is null");
                return false;
            }

            // *** 다른 무기에서 복사된 탄창 참조가 있다면 이 무기의 탄창으로 복구한다.
            RefreshMagazineReference();
            _weaponIKController = weaponContext.WeaponIKController;
            _weaponPivot = weaponContext.WeaponPivot;
            _playerAimController = weaponContext.PlayerAimController;
            ResolveDefaultMotionRoot(weaponContext);

            if (!IsReady)
            {
                // *** 탄창 포인트가 아직 미완성이어도 무기 장착은 허용한다.
                // 재장전 모션은 기존 IsReady 검사에 따라 설정 전까지 재생하지 않는다.
                Debug.LogWarning($"{name}: 재장전 포인트가 완성되지 않아 재장전 손 모션을 생략합니다.", this);
            }

            return true;
        }

        // *** 원본 무기가 삭제돼도 참조가 사라지지 않도록 자기 자식 탄창을 사용한다.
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

        // *** Player 본체 대신 총과 팔을 포함하는 자식 Animator만 이동 대상으로 사용한다.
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

            // *** 재장전 중 무기 교체나 비활성화가 일어나도 부모와 조준을 복원한다.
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
