using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MIssionOfMercenary
{
    public class WeaponUI : MonoBehaviour
    {
        //[SerializeField] IWeapons _currentWeapon;
        //[SerializeField] TextMeshProUGUI _tmp;

        [SerializeField] Image _weaponImage;
        // *** Display the equipped weapon name.
        [SerializeField] Text _weaponName;
        [SerializeField] TextMeshProUGUI _ammo;
        [SerializeField] TextMeshProUGUI _weaponType;

        IWeapons _currentWeapon;

        void Update()
        {
            ShowAmmoAndType();
        }

        public void GetCurrentWeaponType(IWeapons weapon)
        {
            _currentWeapon = weapon;
            UpdateWeaponInfo();
            ShowAmmoAndType();
        }

        // *** Read the name and icon from the equipped weapon definition.
        void UpdateWeaponInfo()
        {
            FirearmDefinition definition = null;
            if (_currentWeapon is IFirearm firearm)
            {
                definition = firearm.Definition;
            }
            else if (_currentWeapon is Knife knife)
            {
                definition = knife.Definition;
            }

            if (_weaponName != null)
            {
                _weaponName.text = definition != null ? definition.GunName : "None";
            }

            if (_weaponImage != null)
            {
                _weaponImage.sprite = definition != null ? definition.WeaponIcon : null;
                _weaponImage.enabled = _weaponImage.sprite != null;
            }
        }

        void ShowAmmoAndType()
        {
            if (_currentWeapon == null)
            {
                _ammo.text = "--";
                _weaponType.text = "None";
                return;
            }
            _weaponType.text = _currentWeapon.WeaponType.ToString();
            if(_currentWeapon is IFirearm firearm)
            {
                _ammo.text = firearm.CurrentAmmo.ToString();
            }
            else
            {
                _ammo.text = "-- / --";
            }
        }
    }
}
