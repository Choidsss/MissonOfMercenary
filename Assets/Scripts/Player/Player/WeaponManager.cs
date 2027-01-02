using MissionOfMercenary;
using UnityEngine;
using UnityEngine.Animations;
using System.Collections.Generic;

namespace MIssionOfMercenary
{
    public enum WeaponSlot
    {
        Primary = 0,
        Secondary = 1,
        Melee = 2
    }

    public class WeaponManager : MonoBehaviour
    {
        IFirearm _weapon;
        Knife _knife;

        [SerializeField] PlayerWeaponContext _weaponContext;
        [SerializeField] Transform _weaponMount;

        [Header("PlayerAimController")]
        [SerializeField] PlayerAimController _playerAimController;

        [Header("Equip Motion")]
        [SerializeField] WeaponStartEquipMotion _equipMotion;

        [SerializeField] WeaponIKController _weaponIKController;

        [Header("InputReader Asset")]
        [SerializeField] InputReader _inputReader;

        [Header("UI Changed")]
        [SerializeField] WeaponUI _weaponUI;

        [Header("Weapon Slot")]
        [SerializeField] GameObject _primaryWeapon;
        [SerializeField] GameObject _secondaryWeapon;
        [SerializeField] GameObject _meleeWeapon;

        [Header("Savable Weapons")]
        [SerializeField] List<FirearmDefinition> _savableWeapons = new List<FirearmDefinition>();

        GameObject[] _weapons;
        WeaponSlot _currentSlot;
        GameObject _equippedObject;

        readonly List<DroppedWeapons> _takenSceneWeapons = new List<DroppedWeapons>();
        readonly List<DroppedWeapons> _playerDroppedWeapons = new List<DroppedWeapons>();

        public Knife WeaponKnife { get { return _knife; } }
        public IFirearm Weapon { get { return _weapon; } }
        public event System.Action<AssultRifle.SingleOrAuto> OnFireModeChanged;
        public WeaponSlot CurrentSlot { get { return _currentSlot; } }
        public GameObject CurrentWeapon => _weapons[(int)_currentSlot];

        public bool IsEquipping =>
            _equipMotion != null && _equipMotion.IsEquipping;

        public WeaponIKData CurrentWeaponIKData
        {
            get
            { 
                if (CurrentWeapon == null) return null; 

                return CurrentWeapon.GetComponentInChildren<WeaponIKData>(true); 
            }
        }

        private void OnEnable()
        {
            _inputReader.OnEquipPrimaryAction += EquipPrimary;
            _inputReader.OnEquipSecondaryAction += EquipSecondary;
            _inputReader.OnEquipMeleeAction += EquipMelee;
            _inputReader.OnAttackTypeToggleEvent += SwitchFireMode;
        }

        private void OnDisable()
        {
            _inputReader.OnEquipPrimaryAction -= EquipPrimary;
            _inputReader.OnEquipSecondaryAction -= EquipSecondary;
            _inputReader.OnEquipMeleeAction -= EquipMelee;
            _inputReader.OnAttackTypeToggleEvent -= SwitchFireMode;
        }

        private void SwitchFireMode()
        {
            if (!(_weapon is AssultRifle rifle))
            {
                return;
            }

            rifle.TriggeredReleased();
            rifle.AttackType = rifle.AttackType == AssultRifle.SingleOrAuto.auto
                ? AssultRifle.SingleOrAuto.single
                : AssultRifle.SingleOrAuto.auto;
            OnFireModeChanged?.Invoke(rifle.AttackType);
        }

        private void Awake()
        {
            _weapons = new GameObject[] { _primaryWeapon, _secondaryWeapon, _meleeWeapon }; 
        }

        void Start()
        {
            EquipWeapon(WeaponSlot.Primary);
        }

        public void EquipWeapon(WeaponSlot slot)
        {
            int selectedSlot = (int)slot;

            if (_weapons == null ||
                selectedSlot < 0 ||
                selectedSlot >= _weapons.Length)
            {
                return;
            }

            GameObject selectedWeapon = _weapons[selectedSlot];

            if (selectedWeapon == null)
            {
                return;
            }

            if (_equippedObject == selectedWeapon && selectedWeapon.activeSelf)
            {
                return;
            }

            _weapon?.TriggeredReleased();

            if (_equippedObject != null)
            {
                CancelReloadMotion(_equippedObject);
                _equippedObject.SetActive(false);
            }

            for (int i = 0; i < _weapons.Length; i++)
            {
                if (_weapons[i] != null)
                {
                    _weapons[i].SetActive(false);
                }
            }

            _equipMotion?.Cancel();

            _currentSlot = slot;
            _equippedObject = selectedWeapon;
            if (slot == WeaponSlot.Secondary)
            {
                ApplyRecordedWeaponPose(selectedWeapon.transform);
            }
            selectedWeapon.SetActive(true);

            _weapon = selectedWeapon.GetComponent<IFirearm>();
            _knife = selectedWeapon.GetComponent<Knife>();

            WeaponIKData ikData = CurrentWeaponIKData;

            _playerAimController?.SetCurrentWeapon(selectedWeapon.transform, ikData != null ? ikData.WeaponAimPoint : null, _knife == null);

            IWeapons currentWeaponInterface =
                selectedWeapon.GetComponentInParent<IWeapons>();

            if (_weaponUI != null)
            {
                _weaponUI.GetCurrentWeaponType(currentWeaponInterface);
            }

            WeaponRecoil recoil =
                selectedWeapon.GetComponentInChildren<WeaponRecoil>(true);

            recoil?.InitializeRecoil();

            _equipMotion?.Play(slot);
            _weaponIKController.BlindWeapon(CurrentWeaponIKData);
        }

        void CancelReloadMotion(GameObject weapon)
        {
            foreach (ReloadHandMotion reloadMotion in weapon.GetComponentsInChildren<ReloadHandMotion>(true))
            {
                reloadMotion.Cancel();
            }
        }

        public void RefillAllAmmo()
        {
            if (_weapons == null) { return; }

            foreach (GameObject weapon in _weapons)
            {
                if (weapon != null && weapon.TryGetComponent(out IFirearm firearm))
                {
                    firearm.Ammo.Refill();
                }
            }
        }

        public WeaponLoadout CaptureLoadout()
        {
            WeaponLoadout loadout = new WeaponLoadout { _currentSlot = _currentSlot };

            for (int i = 0; i < _weapons.Length; i++)
            {
                GameObject weapon = _weapons[i];
                if (weapon == null || !weapon.TryGetComponent(out IFirearm firearm) || firearm.Definition == null)
                {
                    continue;
                }

                loadout._weapons.Add(CreateWeaponState((WeaponSlot)i, weapon.transform, firearm.Definition, firearm.Ammo));
            }

            CaptureGroundWeapons(loadout);
            return loadout;
        }

        WeaponState CreateWeaponState(WeaponSlot slot, Transform weapon, FirearmDefinition definition, FirearmAmmo ammo)
        {
            WeaponState state = new WeaponState
            {
                _slot = slot,
                _gunName = definition.GunName,
                _loaded = ammo.Loaded,
                _reserve = ammo.Reserve
            };

            Transform recordedPose = weapon.Find("TransformRemind");
            if (recordedPose != null)
            {
                state._hasPose = true;
                state._posePosition = recordedPose.localPosition;
                state._poseRotation = recordedPose.localRotation;
                state._poseScale = recordedPose.localScale;
            }

            return state;
        }

        void CaptureGroundWeapons(WeaponLoadout loadout)
        {
            foreach (DroppedWeapons weapon in _takenSceneWeapons)
            {
                if (weapon != null)
                {
                    loadout._takenSceneWeapons.Add(GetScenePath(weapon.transform));
                }
            }

            foreach (DroppedWeapons weapon in _playerDroppedWeapons)
            {
                if (weapon == null || !weapon.TryGetComponent(out IFirearm firearm) || firearm.Definition == null)
                {
                    continue;
                }

                loadout._groundWeapons.Add(new GroundWeaponState
                {
                    _weapon = CreateWeaponState(weapon.Slot, weapon.transform, firearm.Definition, weapon.SavedAmmo ?? firearm.Ammo),
                    _position = weapon.transform.position,
                    _rotation = weapon.transform.rotation,
                    _scale = weapon.transform.localScale
                });
            }
        }

        public void RemoveFromGround(DroppedWeapons weapon)
        {
            weapon.gameObject.SetActive(false);

            if (_playerDroppedWeapons.Remove(weapon))
            {
                Destroy(weapon.gameObject);
                return;
            }

            _takenSceneWeapons.Add(weapon);
        }

        void RestoreGroundWeapons(WeaponLoadout loadout)
        {
            foreach (DroppedWeapons weapon in _playerDroppedWeapons)
            {
                if (weapon != null)
                {
                    weapon.gameObject.SetActive(false);
                    Destroy(weapon.gameObject);
                }
            }
            _playerDroppedWeapons.Clear();

            foreach (DroppedWeapons weapon in _takenSceneWeapons)
            {
                if (weapon != null)
                {
                    weapon.gameObject.SetActive(true);
                }
            }
            _takenSceneWeapons.Clear();

            if (loadout._takenSceneWeapons.Count > 0)
            {
                foreach (DroppedWeapons weapon in FindObjectsByType<DroppedWeapons>(FindObjectsSortMode.None))
                {
                    if (loadout._takenSceneWeapons.Contains(GetScenePath(weapon.transform)))
                    {
                        RemoveFromGround(weapon);
                    }
                }
            }

            foreach (GroundWeaponState state in loadout._groundWeapons)
            {
                CreateGroundWeapon(state);
            }
        }

        void CreateGroundWeapon(GroundWeaponState state)
        {
            FirearmDefinition definition = FindSavableWeapon(state._weapon._gunName);
            if (definition == null)
            {
                Debug.LogWarning($"바닥에 있던 무기를 복원하지 못했습니다: {state._weapon._gunName}. Savable Weapons 목록을 확인하세요.", this);
                return;
            }

            GameObject weapon = CreateInActiveWeapon(definition.WeaponPrefab);
            if (!weapon.TryGetComponent(out DroppedWeapons pickup) || !BindWeaponToPlayer(weapon))
            {
                Destroy(weapon);
                return;
            }

            Transform recordedPose = CreateSavedPose(state._weapon);
            if (recordedPose != null)
            {
                CopyRecordedWeaponPose(recordedPose, weapon.transform);
                Destroy(recordedPose.gameObject);
            }

            FirearmAmmo ammo = new FirearmAmmo(definition);
            ammo.Restore(state._weapon._loaded, state._weapon._reserve);
            pickup.SavedAmmo = ammo;
            pickup.SetDroppedState();

            weapon.transform.SetParent(null, false);
            weapon.transform.SetPositionAndRotation(state._position, state._rotation);
            weapon.transform.localScale = state._scale;
            weapon.SetActive(true);
            _playerDroppedWeapons.Add(pickup);
        }

        static string GetScenePath(Transform target)
        {
            return target.parent == null ? target.name : $"{GetScenePath(target.parent)}/{target.name}";
        }

        public void RestoreLoadout(WeaponLoadout loadout)
        {
            if (loadout == null)
            {
                return;
            }

            RestoreGroundWeapons(loadout);

            if (loadout._weapons == null || loadout._weapons.Count == 0)
            {
                return;
            }

            if (_equippedObject != null)
            {
                CancelReloadMotion(_equippedObject);
                _equippedObject.SetActive(false);
            }

            foreach (WeaponState state in loadout._weapons)
            {
                RestoreWeapon(state);
            }

            EquipWeapon(loadout._currentSlot);
        }

        void RestoreWeapon(WeaponState state)
        {
            int index = (int)state._slot;
            if (index < 0 || index >= _weapons.Length)
            {
                return;
            }

            if (!IsSameGun(_weapons[index], state._gunName) && !ReplaceWithSavedGun(state))
            {
                Debug.LogWarning($"저장된 무기를 복원하지 못했습니다: {state._gunName}. Savable Weapons 목록을 확인하세요.", this);
                return;
            }

            _weapons[index].GetComponent<IFirearm>().Ammo.Restore(state._loaded, state._reserve);
        }

        bool IsSameGun(GameObject weapon, string gunName)
        {
            return weapon != null && weapon.TryGetComponent(out IFirearm firearm) &&
                firearm.Definition != null && firearm.Definition.GunName == gunName;
        }

        FirearmDefinition FindSavableWeapon(string gunName)
        {
            return _savableWeapons.Find(item => item != null && item.GunName == gunName);
        }

        Transform CreateSavedPose(WeaponState state)
        {
            if (!state._hasPose)
            {
                return null;
            }

            Transform recordedPose = new GameObject("Saved Weapon Pose").transform;
            recordedPose.SetLocalPositionAndRotation(state._posePosition, state._poseRotation);
            recordedPose.localScale = state._poseScale;
            return recordedPose;
        }

        bool ReplaceWithSavedGun(WeaponState state)
        {
            FirearmDefinition definition = FindSavableWeapon(state._gunName);
            if (definition == null)
            {
                return false;
            }

            Transform recordedPose = CreateSavedPose(state);
            bool isReplaced = TryReplacedWeapon(state._slot, definition.WeaponPrefab, transform.position,
                transform.rotation, recordedPose, null, false);

            if (recordedPose != null)
            {
                Destroy(recordedPose.gameObject);
            }

            return isReplaced;
        }

        void DropWeapon(GameObject oldWeapon, Vector3 dropPosition, Quaternion dropRotation)
        {
            FirearmAmmo oldAmmo = oldWeapon.GetComponent<IFirearm>()?.Ammo;
            EquippedWeaponDropData dropData = oldWeapon.GetComponentInChildren<EquippedWeaponDropData>(true);

            if(dropData != null && dropData.DroppedWeaponPrefab != null)
            {
                GameObject dropped = Instantiate(dropData.DroppedWeaponPrefab, dropPosition, dropRotation);
                DroppedWeapons pickup = dropped.GetComponentInChildren<DroppedWeapons>(true);
                if (pickup != null)
                {
                    pickup.SavedAmmo = oldAmmo;
                    _playerDroppedWeapons.Add(pickup);
                }
            }
            else
            {
                DroppedWeapons oldDroppedData = oldWeapon.GetComponentInChildren<DroppedWeapons>(true);

                if(oldDroppedData != null)
                {
                    GameObject staging = new GameObject("Dropped Weapon Setup");
                    staging.SetActive(false);
                    GameObject droppedClone = Instantiate(oldWeapon, dropPosition + Vector3.up * 0.5f, dropRotation, staging.transform);
                    droppedClone.SetActive(false);
                    DroppedWeapons droppedCloneData = droppedClone.GetComponentInChildren<DroppedWeapons>(true);
                    droppedCloneData.SavedAmmo = oldAmmo;
                    droppedCloneData.SetDroppedState();
                    droppedClone.transform.SetParent(null, true);
                    droppedClone.SetActive(true);
                    _playerDroppedWeapons.Add(droppedCloneData);
                    Destroy(staging);
                }
                else
                {
                    Debug.LogWarning($"{oldWeapon.name}: DroppedWeapons 또는 Dropped Weapon Prefab이 없습니다.", oldWeapon); 
                }
            }
        }

        public void EquipPrimary()
        {
            EquipWeapon(WeaponSlot.Primary);
        }
        public void EquipSecondary()
        {
            EquipWeapon(WeaponSlot.Secondary);
        }

        public void EquipMelee()
        {
            EquipWeapon(WeaponSlot.Melee);
        }

        bool ReplacedWeapon(WeaponSlot slot, GameObject newWeaponPrefab, Vector3 dropPosition, Quaternion dropRotation, Transform recordedPose, FirearmAmmo pickedAmmo, bool dropOldWeapon)
        {
            if (newWeaponPrefab == null || _weaponMount == null || _weaponContext == null)
            {
                return false;
            }

            int index = (int)slot;
            if (_weapons == null || index < 0 || index >= _weapons.Length)
            {
                return false;
            }

            GameObject oldWeapon = _weapons[index];

            GameObject newWeapon = CreateInActiveWeapon(newWeaponPrefab);
            if (!BindWeaponToPlayer(newWeapon))
            {
                Destroy(newWeapon);
                return false;
            }

            if (slot == WeaponSlot.Secondary && recordedPose != null)
            {
                CopyRecordedWeaponPose(recordedPose, newWeapon.transform);
            }

            DroppedWeapons newDroppedWeapon = newWeapon.GetComponentInChildren<DroppedWeapons>(true);
            newDroppedWeapon?.SetEquippedState(); 

            if (pickedAmmo != null && newWeapon.TryGetComponent(out IFirearm pickedFirearm))
            {
                pickedFirearm.Ammo.CopyFrom(pickedAmmo);
            }

            _weapons[index] = newWeapon;

            if(oldWeapon != null)
            {
                CancelReloadMotion(oldWeapon);
                oldWeapon.SetActive(false);
                if (dropOldWeapon)
                {
                    DropWeapon(oldWeapon, dropPosition, dropRotation);
                }

                Destroy(oldWeapon);
            }

            EquipWeapon(slot);
            return true;
        }

        public bool TryReplacedWeapon(WeaponSlot slot, GameObject newWeaponPrefab, Vector3 droppedPosition, Quaternion dropRotation, Transform recordedPose = null, FirearmAmmo pickedAmmo = null, bool dropOldWeapon = true)
        {
            int index = (int)slot;

            if (newWeaponPrefab == null || _weaponMount == null || _weaponContext == null)
            {
                return false;
            }

            if (_weapons == null || index < 0 || index >= _weapons.Length)
            {
                return false;
            }

            bool hasWeapon = newWeaponPrefab.GetComponent<IFirearm>() != null || newWeaponPrefab.GetComponent<Knife>() != null;

            if(!hasWeapon || newWeaponPrefab.GetComponentInChildren<WeaponIKData>(true) == null)
            {
                return false;
            }

            return ReplacedWeapon(slot, newWeaponPrefab, droppedPosition, dropRotation, recordedPose, pickedAmmo, dropOldWeapon);
        }

        void ApplyRecordedWeaponPose(Transform weapon)
        {
            Transform recordedPose = weapon.Find("TransformRemind");
            if (recordedPose == null)
            {
                return;
            }

            weapon.SetLocalPositionAndRotation(recordedPose.localPosition, recordedPose.localRotation);
            weapon.localScale = recordedPose.localScale;
        }

        void CopyRecordedWeaponPose(Transform source, Transform weapon)
        {
            Transform recordedPose = weapon.Find("TransformRemind");
            if (recordedPose == null)
            {
                GameObject poseObject = new GameObject("TransformRemind");
                recordedPose = poseObject.transform;
                recordedPose.SetParent(weapon, false);
            }

            recordedPose.SetLocalPositionAndRotation(source.localPosition, source.localRotation);
            recordedPose.localScale = source.localScale;
        }

        bool BindWeaponToPlayer(GameObject weapon)
        {
            if (weapon == null || _weaponContext == null)
            {
                return false;
            }

            MonoBehaviour[] components = weapon.GetComponentsInChildren<MonoBehaviour>(true);

            foreach (MonoBehaviour component in components)
            {
                if (component is IPlayerWeaponBindable bindable)
                {
                    if (!bindable.BindPlayer(_weaponContext))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        GameObject CreateInActiveWeapon(GameObject prefab)
        {
            GameObject staging = new GameObject("WeaponInitialization");
            staging.SetActive(false);
            staging.transform.SetParent(_weaponMount, false);

            GameObject weapon = Instantiate(prefab, staging.transform);

            weapon.SetActive(false);
            weapon.transform.SetParent(_weaponMount, false);
            weapon.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

            Destroy(staging);

            return weapon;
        }
    }
}
