using MissionOfMercenary;
using System.Diagnostics.CodeAnalysis;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class WeaponPickup : MonoBehaviour
    {
        //[SerializeField] Transform _weaponMount;
        [SerializeField] WeaponManager _weaponManager;
        [SerializeField] InputReader _inputReader;

        DroppedWeapons _targetWeapon;

        [Header("Variable Options")]
        [SerializeField] float _offsetX;
        [SerializeField] float _offsetZ;
        [SerializeField] float _radius;
        [SerializeField] float _maxDistance;
        [SerializeField] LayerMask _layer;
        [SerializeField] Transform _pickupOrigin; 

        //bool _dropWeapon = false;
        bool _canPickup = false;

        public bool CanPickup { get {return _canPickup; } }

        public DroppedWeapons TargetWeapon => _targetWeapon;

        private void OnEnable()
        {
            _inputReader.OnPickedUpAction += TryPickUp;
        }

        private void OnDisable()
        {
            _inputReader.OnPickedUpAction -= TryPickUp;
        }

        void Update()
        {
            UpdateTarget();
        }
        void UpdateTarget()
        {
            _targetWeapon = null;
            _canPickup = false;

            Transform castOrigin = _pickupOrigin != null ? _pickupOrigin : transform; 
            Vector3 origin = castOrigin.position + castOrigin.right * _offsetX + castOrigin.forward * _offsetZ;

            float radius = Mathf.Max(0.01f, _radius);
            float nearestDistance = float.PositiveInfinity;

            // *** 시작 구체와 이미 겹친 콜라이더도 검사하고 Player 자신의 무기는 제외한다.
            Collider[] overlaps = Physics.OverlapSphere(origin, radius, _layer, QueryTriggerInteraction.Collide);
            foreach (Collider collider in overlaps)
            {
                ConsiderTarget(collider, origin, ref nearestDistance);
            }

            RaycastHit[] hits = Physics.SphereCastAll(origin, radius, castOrigin.forward, _maxDistance, _layer, QueryTriggerInteraction.Collide);
            foreach (RaycastHit hit in hits)
            {
                ConsiderTarget(hit.collider, origin, ref nearestDistance);
            }

            _canPickup = _targetWeapon != null;
        }

        // *** 유효한 바닥 무기 중 가장 가까운 것을 선택한다.
        void ConsiderTarget(Collider collider, Vector3 origin, ref float nearestDistance)
        {
            if (collider == null || collider.transform.IsChildOf(transform))
            {
                return;
            }

            DroppedWeapons weapon = collider.GetComponentInParent<DroppedWeapons>();
            if (weapon == null || !weapon.isActiveAndEnabled || weapon.transform.IsChildOf(transform))
            {
                return;
            }

            float distance = (collider.ClosestPoint(origin) - origin).sqrMagnitude;
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                _targetWeapon = weapon;
            }
        }

        void TryPickUp()
        {
            // *** E를 눌렀을 때만 실패 원인을 기록해 콘솔이 반복 출력되지 않게 한다.
            UpdateTarget();
            if (_weaponManager == null)
            {
                Debug.LogWarning("픽업 실패: WeaponManager가 연결되지 않았습니다.", this);
                return;
            }

            if (_targetWeapon == null)
            {
                Debug.Log("픽업할 무기를 감지하지 못했습니다. 거리와 PickupTrigger 레이어를 확인해 주세요.", this);
                return;
            }

            if (_targetWeapon.EnEquipedWeaponPrefab == null)
            {
                Debug.LogWarning($"픽업 실패: {_targetWeapon.name}의 장착 프리팹이 비어 있습니다.", _targetWeapon);
                return;
            }

            DroppedWeapons pickedWeapon = _targetWeapon;

            // *** 씬에만 기록된 권총 장착 위치도 새 무기에 전달한다.
            Transform recordedPose = pickedWeapon.transform.Find("TransformRemind");
            bool succeed = _weaponManager.TryReplacedWeapon(_targetWeapon.Slot, pickedWeapon.EnEquipedWeaponPrefab, pickedWeapon.transform.position, pickedWeapon.transform.rotation, recordedPose, pickedWeapon.SavedAmmo);

            //_weaponManager.ReplacedWeapon( pickedWeapon.Slot, pickedWeapon.EnEquipedWeaponPrefab,pickedWeapon.transform.position,pickedWeapon.transform.rotation); // 주운 무기가 있던 자리에 기존 무기를 내려놓습니다. By_Codex

            if (!succeed)
            {
                Debug.LogWarning($"픽업 실패: {pickedWeapon.name}의 장착 설정을 확인해 주세요.", pickedWeapon);
                return;
            }

            Debug.Log($"무기 픽업 성공: {pickedWeapon.name}", this);
            _targetWeapon = null;
            _canPickup = false;
            _weaponManager.RemoveFromGround(pickedWeapon);
        }

        void OnDrawGizmosSelected()
        {
            Transform castOrigin = _pickupOrigin != null ? _pickupOrigin : transform;
            Vector3 origin = castOrigin.position + castOrigin.right * _offsetX + castOrigin.forward * _offsetZ;
            Vector3 end = origin + castOrigin.forward * _maxDistance;

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(origin, _radius);
            Gizmos.DrawLine(origin, end);
            Gizmos.DrawWireSphere(end, _radius); 
        }

        //bool FindDroppedWeaponOverlapSphere()
        //{
        //    Collider[] colliders = 

        //    foreach (Collider col in colliders)
        //    {
        //        if (colliders.Length == 0)
        //        {
        //            _dropWeapon = false;
        //            _canPickup = false;
        //            Debug.Log("주울 수 있는 총기가 존재하지 않습니다.");
        //        }

        //        _dropWeapon = true;
        //    }

        //    return _dropWeapon;
        //}

        //bool FindDroppedWeaponRaycast()
        //{
        //    if (!_dropWeapon) { Debug.Log("주울 수 있는 총기가 존재하지 않습니다."); }

        //    bool isWeaponHit = Physics.Raycast(transform.position, transform.forward, _maxDistance, _layer, QueryTriggerInteraction.Collide);

        //    if (isWeaponHit)
        //    {
        //        _canPickup = true;
        //    }
        //    else
        //    {
        //        _canPickup = false;
        //    }

        //    return _canPickup;
        //}

    }
}
