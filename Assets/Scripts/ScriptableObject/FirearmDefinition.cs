using UnityEngine;

namespace MIssionOfMercenary
{
    [CreateAssetMenu(menuName = "Weapons/Firearm Definition")]
    public class FirearmDefinition : ScriptableObject
    {
        [Header("Weapon Prefab and UI")]
        [SerializeField] GameObject _weaponPrefab;
        [SerializeField] Sprite _weaponIcon;

        // *** 총기별 발사 소리를 인스펙터에서 설정한다.
        [Header("Weapon Sound")]
        [SerializeField] AudioClip _fireSound;

        [Header("Gun Type Definition")]
        [SerializeField] WeaponType _weaponType;
        [SerializeField] AimType _aimType;

        [Header("Gun Name")]
        [SerializeField] string _gunName;

        [Header("Attack Damage Definition")]
        [SerializeField] int _damage;

        [Header("Magazine Capacity")]
        [SerializeField] int _magazineCapacity;

        // *** Starting total includes the rounds loaded in the magazine.
        [SerializeField, Min(0)] int _totalAmmo = 210;
        public int TotalAmmo => Mathf.Max(0, _totalAmmo);

        [Header("Attack Range Definition")]
        [SerializeField] float _range;

        [Header("FireInterval Definition")]
        [SerializeField] float _fireInterval;

        [Header("SpreadAngle")]
        [SerializeField] float _defaultSpreadAngle;
        [SerializeField] float _aimSpreadAngle;

        public GameObject WeaponPrefab => _weaponPrefab;
        public Sprite WeaponIcon => _weaponIcon;
        public AudioClip FireSound => _fireSound;
        public WeaponType GunWeaponType => _weaponType;
        public AimType GunAimType => _aimType;
        public string GunName => _gunName;
        public float Range => _range;
        public float FireInterval => _fireInterval;
        public float DefaultSpreadAngle => _defaultSpreadAngle;
        public float AimSpreadAngle => _aimSpreadAngle;
        public int Damage => _damage;
        public int MagazineCapacity => _magazineCapacity;

    }
}
