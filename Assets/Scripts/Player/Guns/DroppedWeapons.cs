using UnityEngine;
using MissionOfMercenary;

namespace MIssionOfMercenary
{
    public class DroppedWeapons : MonoBehaviour
    {
        const string PhysicsColliderName = "DroppedWeaponPhysicsCollider";

        [SerializeField] WeaponSlot _slot;
        [SerializeField] GameObject _enEquipedWeaponPrefab;
        [SerializeField] string _displayName;

        public FirearmAmmo SavedAmmo { get; set; }

        public WeaponSlot Slot => _slot;
        public GameObject EnEquipedWeaponPrefab
        {
            get
            {
                if (_enEquipedWeaponPrefab != null && _enEquipedWeaponPrefab.scene.IsValid())
                {
                    IFirearm firearm = _enEquipedWeaponPrefab.GetComponent<IFirearm>();
                    FirearmDefinition definition = firearm != null ? firearm.Definition : null;
                    if (definition != null && definition.WeaponPrefab != null && !definition.WeaponPrefab.scene.IsValid())
                    {
                        return definition.WeaponPrefab;
                    }
                }

                return _enEquipedWeaponPrefab;
            }
        }
        public string DisplayName => _displayName;

        public void SetDroppedState()
        {
            foreach (ReloadHandMotion reloadMotion in GetComponentsInChildren<ReloadHandMotion>(true))
            {
                reloadMotion.RefreshMagazineReference();
            }

            SetWeaponBehavioursEnabled(false);
            SetPickupCollidersEnabled(true);
            EnsurePhysicsCollider();

            Rigidbody rigidbody = GetComponent<Rigidbody>();
            if(rigidbody == null)
            {
                rigidbody = gameObject.AddComponent<Rigidbody>();
            }

            rigidbody.isKinematic = false;
            rigidbody.useGravity = true;
            rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        public void SetEquippedState()
        {
            SetWeaponBehavioursEnabled(true);
            SetPickupCollidersEnabled(false);

            Transform physicsCollider = transform.Find(PhysicsColliderName);
            if (physicsCollider != null)
            {
                physicsCollider.gameObject.SetActive(false);
            }

            Rigidbody rigidbody = GetComponent<Rigidbody>();
            if(rigidbody != null)
            {
                rigidbody.isKinematic = true;
                rigidbody.useGravity = false;
            }
        }

        void EnsurePhysicsCollider()
        {
            Transform existing = transform.Find(PhysicsColliderName);
            if (existing != null)
            {
                existing.gameObject.SetActive(true);
                return;
            }

            foreach (Collider collider in GetComponentsInChildren<Collider>(true))
            {
                if (collider.enabled && !collider.isTrigger && collider.gameObject.activeSelf)
                {
                    return;
                }
            }

            Transform pickupTrigger = transform.Find("PickupTrigger");
            BoxCollider pickupBox = pickupTrigger != null ? pickupTrigger.GetComponent<BoxCollider>() : null;
            if (pickupBox == null)
            {
                Debug.LogWarning($"{name}: 바닥 충돌용 Collider를 만들 PickupTrigger를 찾지 못했습니다.", this);
                return;
            }

            GameObject physicsObject = new GameObject(PhysicsColliderName);
            physicsObject.layer = pickupTrigger.gameObject.layer;
            physicsObject.transform.SetParent(transform, false);
            physicsObject.transform.localPosition = pickupTrigger.localPosition;
            physicsObject.transform.localRotation = pickupTrigger.localRotation;
            physicsObject.transform.localScale = pickupTrigger.localScale;

            BoxCollider physicsBox = physicsObject.AddComponent<BoxCollider>();
            physicsBox.center = pickupBox.center;
            physicsBox.size = pickupBox.size;
            physicsBox.isTrigger = false;
        }

        void SetWeaponBehavioursEnabled(bool enabled)
        {
            MonoBehaviour[] behaviours = GetComponentsInChildren<MonoBehaviour>(true);

            foreach(MonoBehaviour behaviour in behaviours)
            {
                if(behaviour is IWeapons)
                {
                    behaviour.enabled = enabled;
                }
            }
        }

        void SetPickupCollidersEnabled(bool enabled)
        {
            Transform pickupTrigger = transform.Find("PickupTrigger");
            if(pickupTrigger == null) { return; }

            Collider[] colliders = pickupTrigger.GetComponentsInChildren<Collider>(true);
            foreach(Collider collider in colliders)
            {
                collider.enabled = enabled;
            }
        }
    }
}
