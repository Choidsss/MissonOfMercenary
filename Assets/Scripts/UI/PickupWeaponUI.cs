using UnityEngine;

namespace MIssionOfMercenary
{
    public class PickupWeaponUI : MonoBehaviour
    {
        [SerializeField] GameObject _pickupPanel;
        [SerializeField] KeyPromptText _prompt;

        WeaponPickup _player;

        void Start()
        {
            _player = FindFirstObjectByType<WeaponPickup>();
            _pickupPanel.SetActive(false);
        }

        void Update()
        {
            DroppedWeapons weapon = _player != null && _player.isActiveAndEnabled ? _player.TargetWeapon : null;
            if (weapon != null)
            {
                _prompt.SetDetail(GetWeaponName(weapon));
            }

            bool isVisible = weapon != null;
            if (_pickupPanel.activeSelf != isVisible)
            {
                _pickupPanel.SetActive(isVisible);
            }
        }

        static string GetWeaponName(DroppedWeapons weapon)
        {
            IFirearm firearm = weapon.GetComponent<IFirearm>();
            if (firearm != null && firearm.Definition != null)
            {
                return firearm.Definition.GunName;
            }

            return weapon.DisplayName;
        }
    }
}