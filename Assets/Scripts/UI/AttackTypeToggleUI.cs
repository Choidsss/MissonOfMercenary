using TMPro;
using UnityEngine;
using System.Collections;
using MissionOfMercenary;

namespace MIssionOfMercenary
{
    public class AttackTypeToggleUI : MonoBehaviour
    {
        [SerializeField] AssultRifle _assultRifle;
        // *** 총 교체 후에도 현재 장착한 소총의 조정간을 사용한다.
        [SerializeField] WeaponManager _weaponManager;

        [SerializeField] GameObject _singleTMP;
        [SerializeField] GameObject _autoTMP;

        float _textDuration = 1.5f;

        private void OnEnable()
        {
            // *** 기존 씬에서 연결한 소총을 통해 Player의 무기 관리자를 찾는다.
            if (_weaponManager == null && _assultRifle != null)
            {
                _weaponManager = _assultRifle.GetComponentInParent<WeaponManager>();
            }

            if (_weaponManager == null)
            {
                _weaponManager = FindFirstObjectByType<WeaponManager>();
            }
            // *** 발사 방식은 무기 관리자에서 바꾸고 UI는 결과만 표시한다.
            if (_weaponManager != null)
            {
                _weaponManager.OnFireModeChanged += ShowFireMode;
            }
            _singleTMP.SetActive(false);
            _autoTMP.SetActive(false);
        }

        private void OnDisable()
        {
            if (_weaponManager != null)
            {
                _weaponManager.OnFireModeChanged -= ShowFireMode;
            }
        }

        // *** 전환 결과에 맞는 안내만 잠시 보여준다.
        void ShowFireMode(AssultRifle.SingleOrAuto fireMode)
        {
            StopAllCoroutines();
            _singleTMP.SetActive(fireMode == AssultRifle.SingleOrAuto.single);
            _autoTMP.SetActive(fireMode == AssultRifle.SingleOrAuto.auto);
            StartCoroutine(OnTextDissapearRoutine());
        }

        IEnumerator OnTextDissapearRoutine()
        {
            yield return new WaitForSeconds(_textDuration);
            _singleTMP.SetActive(false);
            _autoTMP.SetActive(false);
        }
    }
}
