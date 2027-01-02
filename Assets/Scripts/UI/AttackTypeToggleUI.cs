using TMPro;
using UnityEngine;
using System.Collections;
using MissionOfMercenary;

namespace MIssionOfMercenary
{
    public class AttackTypeToggleUI : MonoBehaviour
    {
        [SerializeField] AssultRifle _assultRifle;
        [SerializeField] WeaponManager _weaponManager;

        [SerializeField] GameObject _singleTMP;
        [SerializeField] GameObject _autoTMP;

        float _textDuration = 1.5f;

        private void OnEnable()
        {
            if (_weaponManager == null && _assultRifle != null)
            {
                _weaponManager = _assultRifle.GetComponentInParent<WeaponManager>();
            }

            if (_weaponManager == null)
            {
                _weaponManager = FindFirstObjectByType<WeaponManager>();
            }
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
