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

        [SerializeField] TextMeshProUGUI _reserveAmmo;
        Text _legacyReserve;
        int _shownReserve = int.MinValue;
        IWeapons _currentWeapon;

        private void Awake()
        {
            // *** The main scene adds ReserveAmmo alongside AmmoTMP on the shared HUD.
            Transform panel = _ammo.transform.parent;
            if (_reserveAmmo == null)
            {
                _reserveAmmo = panel.Find("ReserveAmmo")?.GetComponent<TextMeshProUGUI>();
            }
            _legacyReserve = panel.Find("Reserve")?.GetComponent<Text>();
            if (_reserveAmmo != null && _legacyReserve != null)
            {
                _legacyReserve.enabled = false;
            }
        }

        private void ShowReserve(int rounds)
        {
            if (rounds == _shownReserve)
            {
                return;
            }
            _shownReserve = rounds;
            string label = rounds >= 0 ? "/" + rounds : string.Empty;
            if (_reserveAmmo != null)
            {
                _reserveAmmo.text = label;
            }
            else if (_legacyReserve != null)
            {
                _legacyReserve.text = label;
            }
        }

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
                ShowReserve(-1);
                _ammo.text = "--";
                _weaponType.text = "None";
                return;
            }
            _weaponType.text = _currentWeapon.WeaponType.ToString();
            if(_currentWeapon is IFirearm firearm)
            {
                ShowReserve(firearm.Ammo.Reserve);
                _ammo.text = firearm.CurrentAmmo.ToString();
            }
            else
            {
                ShowReserve(-1);
                _ammo.text = "-- / --";
            }
        }
    }
}
