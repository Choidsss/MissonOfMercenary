using UnityEngine;

namespace MIssionOfMercenary
{
    // 주울 수 있는 총기가 앞에 있으면 교체 안내를 보여준다.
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

        // 총기 UI에 나오는 이름과 같은 이름을 사용한다.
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