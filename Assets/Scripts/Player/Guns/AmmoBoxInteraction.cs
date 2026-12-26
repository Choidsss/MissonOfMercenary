using UnityEngine;
using TMPro;
using MissionOfMercenary;

namespace MIssionOfMercenary
{
    public class AmmoBoxInteraction : MonoBehaviour
    {
        [SerializeField] Transform _player;
        [SerializeField] InputReader _inputReader;
        [SerializeField] TMP_Text _chargeAmmoPrompt;
        [SerializeField, Min(0f)] float _interactionRange = 3f;

        private void OnEnable()
        {
            if (_inputReader != null) { _inputReader.OnInteraction += Interact; }
            SetPromptVisible(CanInteract());
        }

        private void OnDisable()
        {
            if (_inputReader != null) { _inputReader.OnInteraction -= Interact; }
            SetPromptVisible(false);
        }

        private void Update()
        {
            SetPromptVisible(CanInteract());
        }

        private bool CanInteract()
        {
            return isActiveAndEnabled && Time.timeScale > 0f && _player != null &&
                (_player.position - transform.position).sqrMagnitude <= _interactionRange * _interactionRange;
        }

        private void SetPromptVisible(bool visible)
        {
            if (_chargeAmmoPrompt != null && _chargeAmmoPrompt.gameObject.activeSelf != visible)
            {
                _chargeAmmoPrompt.gameObject.SetActive(visible);
            }
        }

        // 입력 액션에서 호출할 탄약 보급 함수. By_Codex
        public void Interact()
        {
            if (!CanInteract())
            {
                return;
            }

            if (_player.TryGetComponent(out WeaponManager weaponManager))
            {
                weaponManager.RefillAllAmmo();
            }
        }
    }
}
