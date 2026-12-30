using MissionOfMercenary;
using UnityEngine;
using UnityEngine.Animations;
using System.Collections.Generic;

namespace MIssionOfMercenary
{
    //무기의 종류를 열거로 나눠놓음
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
        [SerializeField] GameObject _primaryWeapon; //주무기
        [SerializeField] GameObject _secondaryWeapon; //보조무기
        [SerializeField] GameObject _meleeWeapon; //근접무기

        // 저장된 총 이름으로 프리팹을 찾을 때 사용한다. 새 총을 추가하면 여기에도 등록해야 한다.
        [Header("Savable Weapons")]
        [SerializeField] List<FirearmDefinition> _savableWeapons = new List<FirearmDefinition>();

        GameObject[] _weapons; //내가 들고있는 무기
        WeaponSlot _currentSlot; //현재 슬롯
        GameObject _equippedObject;

        public Knife WeaponKnife { get { return _knife; } }
        public IFirearm Weapon { get { return _weapon; } }
        // *** 발사 방식이 바뀌면 UI에 현재 방식을 알려준다.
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
            // *** UI의 활성 상태와 관계없이 현재 소총의 발사 방식을 전환한다.
            _inputReader.OnAttackTypeToggleEvent += SwitchFireMode;
        }

        private void OnDisable()
        {
            _inputReader.OnEquipPrimaryAction -= EquipPrimary;
            _inputReader.OnEquipSecondaryAction -= EquipSecondary;
            _inputReader.OnEquipMeleeAction -= EquipMelee;
            _inputReader.OnAttackTypeToggleEvent -= SwitchFireMode;
        }

        // *** 발사 중 전환할 때 기존 연사도 중단한다.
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
                Debug.Log("슬롯에 무기가 장착되어있지 않습니다.");
                return;
            }

            if (_equippedObject == selectedWeapon && selectedWeapon.activeSelf)
            {
                return;
            }

            _weapon?.TriggeredReleased();

            if (_equippedObject != null)
            {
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
            // *** 보조무기는 기록해 둔 위치를 적용한 뒤 조준 기본 자세로 저장한다.
            if (slot == WeaponSlot.Secondary)
            {
                ApplyRecordedWeaponPose(selectedWeapon.transform);
            }
            selectedWeapon.SetActive(true);

            _weapon = selectedWeapon.GetComponent<IFirearm>();
            _knife = selectedWeapon.GetComponent<Knife>();

            //**********new : 에임 함수**********
            WeaponIKData ikData = CurrentWeaponIKData;

            _playerAimController?.SetCurrentWeapon(selectedWeapon.transform, ikData != null ? ikData.WeaponAimPoint : null, _knife == null);
            ////**********Finish**********

            IWeapons currentWeaponInterface =
                selectedWeapon.GetComponentInParent<IWeapons>();

            // *** UI가 없는 씬에서도 무기 장착이 계속 진행되도록 한다.
            if (_weaponUI != null)
            {
                _weaponUI.GetCurrentWeaponType(currentWeaponInterface);
            }

            WeaponRecoil recoil =
                selectedWeapon.GetComponentInChildren<WeaponRecoil>(true);

            recoil?.InitializeRecoil();

            _equipMotion?.Play(slot);
            _weaponIKController.BlindWeapon(CurrentWeaponIKData);

            //int selectedSlot = (int)slot;

            //if (_weapons[selectedSlot] == null) { Debug.Log("슬롯에 무기가 장착되어있지 않습니다."); return; }

            //for(int i = 0;i < _weapons.Length; i++)
            //{
            //    if(_weapons[i] == null) { continue; }

            //    _weapons[i].SetActive(i == selectedSlot);

            //}

            //_currentSlot = slot;

            //_weapon = CurrentWeapon.GetComponent<IFirearm>();
            //_knife = CurrentWeapon.GetComponent<Knife>();

            //IWeapons currentWeaponInterface = CurrentWeapon.GetComponentInParent<IWeapons>();
            //_weaponUI.GetCurrentWeaponType(currentWeaponInterface);

            //WeaponIKData weaponIKData = CurrentWeaponIKData;

            //_weaponIKController.BlindWeapon(weaponIKData);

            //if (weaponIKData != null && weaponIKData.RightGripPoint != null)
            //{
            //    Debug.Log($"Current Right Grip: {weaponIKData.RightGripPoint.name}"); 
            //}

            //WeaponRecoil recoil = CurrentWeapon.GetComponentInChildren<WeaponRecoil>(true);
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

        // 체크포인트에 저장할 현재 무기와 탄약 상태를 만든다.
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

                WeaponState state = new WeaponState
                {
                    _slot = (WeaponSlot)i,
                    _gunName = firearm.Definition.GunName,
                    _loaded = firearm.Ammo.Loaded,
                    _reserve = firearm.Ammo.Reserve
                };

                Transform recordedPose = weapon.transform.Find("TransformRemind");
                if (recordedPose != null)
                {
                    state._hasPose = true;
                    state._posePosition = recordedPose.localPosition;
                    state._poseRotation = recordedPose.localRotation;
                    state._poseScale = recordedPose.localScale;
                }

                loadout._weapons.Add(state);
            }

            return loadout;
        }

        // 저장된 무기와 탄약으로 되돌린다. dropCurrent가 true면 이후에 주운 총은 앞에 내려놓는다.
        public void RestoreLoadout(WeaponLoadout loadout, bool dropCurrent)
        {
            if (loadout == null || loadout._weapons == null || loadout._weapons.Count == 0)
            {
                return;
            }

            // 진행 중이던 재장전이 복원한 탄약을 바꾸지 않도록 먼저 끈다.
            if (_equippedObject != null)
            {
                _equippedObject.SetActive(false);
            }

            foreach (WeaponState state in loadout._weapons)
            {
                RestoreWeapon(state, dropCurrent);
            }

            EquipWeapon(loadout._currentSlot);
        }

        void RestoreWeapon(WeaponState state, bool dropCurrent)
        {
            int index = (int)state._slot;
            if (index < 0 || index >= _weapons.Length)
            {
                return;
            }

            if (!IsSameGun(_weapons[index], state._gunName) && !ReplaceWithSavedGun(state, dropCurrent))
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

        bool ReplaceWithSavedGun(WeaponState state, bool dropCurrent)
        {
            FirearmDefinition definition = _savableWeapons.Find(item => item != null && item.GunName == state._gunName);
            if (definition == null)
            {
                return false;
            }

            Transform recordedPose = null;
            if (state._hasPose)
            {
                recordedPose = new GameObject("Saved Weapon Pose").transform;
                recordedPose.SetLocalPositionAndRotation(state._posePosition, state._poseRotation);
                recordedPose.localScale = state._poseScale;
            }

            bool isReplaced = TryReplacedWeapon(state._slot, definition.WeaponPrefab, transform.position + transform.forward,
                transform.rotation, recordedPose, null, dropCurrent);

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
                }
            }
            else
            {
                DroppedWeapons oldDroppedData = oldWeapon.GetComponentInChildren<DroppedWeapons>(true);

                if(oldDroppedData != null)
                {
                    // *** 바닥에 겹치지 않도록 위에서 생성하고, 떨어뜨릴 설정을 마친 뒤 활성화한다.
                    GameObject staging = new GameObject("Dropped Weapon Setup");
                    staging.SetActive(false);
                    GameObject droppedClone = Instantiate(oldWeapon, dropPosition + Vector3.up * 0.5f, dropRotation, staging.transform);
                    droppedClone.SetActive(false);
                    DroppedWeapons droppedCloneData = droppedClone.GetComponentInChildren<DroppedWeapons>(true);
                    droppedCloneData.SavedAmmo = oldAmmo;
                    droppedCloneData.SetDroppedState();
                    droppedClone.transform.SetParent(null, true);
                    droppedClone.SetActive(true);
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

        // 변경: 외부에서는 TryReplacedWeapon을 통해서만 교체를 요청하고, 실제 처리 결과를 bool로 반환한다.
        // 새 무기를 비활성 상태로 생성한 뒤 Player 참조를 연결한다.
        // 연결 실패 시 새 인스턴스만 제거하며 기존 슬롯과 무기는 유지한다.
        // 연결 성공 후에는 기존 드롭 처리를 유지하고 새 무기를 장착한다. By Codex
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

            // *** 바닥 무기에만 저장한 자세도 새 장착 무기에 보존한다.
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
                // *** 재장전 중이면 기존 탄창을 원래 위치로 돌린 다음 바닥용 무기를 만든다.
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

        // 변경: Player 참조, 장착 부모, 슬롯 범위와 무기 구성을 생성 전에 검사한다.
        // 검사를 통과하면 실제 교체 결과를 그대로 반환한다.
        // 픽업 호출부는 true일 때만 바닥 무기를 제거한다. By Codex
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

        // *** 자식 TransformRemind의 로컬 값을 무기의 장착 자세 값으로 사용한다.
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

            // 초기화 대기 중인 비활성 무기의 자식도 모두 연결한다. By Codex
            MonoBehaviour[] components = weapon.GetComponentsInChildren<MonoBehaviour>(true);

            foreach (MonoBehaviour component in components)
            {
                if (component is IPlayerWeaponBindable bindable)
                {
                    if (!bindable.BindPlayer(_weaponContext))
                    {
                        Debug.Log("초기화 실패");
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
