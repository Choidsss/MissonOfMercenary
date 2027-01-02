using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MIssionOfMercenary
{
    public class WeaponUI : MonoBehaviour
    {
        [SerializeField] Image _weaponImage;
        [SerializeField] Text _weaponName;
        [SerializeField] TextMeshProUGUI _ammo;
        [SerializeField] TextMeshProUGUI _weaponType;

        [SerializeField] TextMeshProUGUI _reserveAmmo;
        Text _legacyReserve;
        int _shownReserve = int.MinValue;
        int _shownAmmo = int.MinValue;
        IWeapons _currentWeapon;

        private void Awake()
        {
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

        private void ShowLoadedAmmo(int rounds)
        {
            if (rounds == _shownAmmo)
            {
                return;
            }

            _shownAmmo = rounds;
            _ammo.text = rounds.ToString();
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

            if (_currentWeapon != null)
            {
                _weaponType.text = _currentWeapon.WeaponType.ToString();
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
                _shownAmmo = int.MinValue;
                _ammo.text = "--";
                _weaponType.text = "None";
                return;
            }

            if(_currentWeapon is IFirearm firearm)
            {
                ShowReserve(firearm.Ammo.Reserve);
                ShowLoadedAmmo(firearm.CurrentAmmo);
            }
            else
            {
                ShowReserve(-1);
                _shownAmmo = int.MinValue;
                _ammo.text = "-- / --";
            }
        }
    }
}
