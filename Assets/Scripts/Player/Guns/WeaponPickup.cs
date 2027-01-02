using MissionOfMercenary;
using System.Diagnostics.CodeAnalysis;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class WeaponPickup : MonoBehaviour
    {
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
            UpdateTarget();
            if (_weaponManager == null)
            {
                Debug.LogWarning("픽업 실패: WeaponManager가 연결되지 않았습니다.", this);
                return;
            }

            if (_targetWeapon == null)
            {
                return;
            }

            if (_targetWeapon.EnEquipedWeaponPrefab == null)
            {
                Debug.LogWarning($"픽업 실패: {_targetWeapon.name}의 장착 프리팹이 비어 있습니다.", _targetWeapon);
                return;
            }

            DroppedWeapons pickedWeapon = _targetWeapon;

            Transform recordedPose = pickedWeapon.transform.Find("TransformRemind");
            bool succeed = _weaponManager.TryReplacedWeapon(_targetWeapon.Slot, pickedWeapon.EnEquipedWeaponPrefab, pickedWeapon.transform.position, pickedWeapon.transform.rotation, recordedPose, pickedWeapon.SavedAmmo);

            if (!succeed)
            {
                Debug.LogWarning($"픽업 실패: {pickedWeapon.name}의 장착 설정을 확인해 주세요.", pickedWeapon);
                return;
            }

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
    }
}
