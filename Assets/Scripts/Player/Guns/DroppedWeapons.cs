using UnityEngine;
using MissionOfMercenary;

namespace MIssionOfMercenary
{
    public class DroppedWeapons : MonoBehaviour
    {
        // *** 픽업 Trigger와 바닥 충돌용 Collider를 서로 구분한다.
        const string PhysicsColliderName = "DroppedWeaponPhysicsCollider";

        [SerializeField] WeaponSlot _slot;
        [SerializeField] GameObject _enEquipedWeaponPrefab;
        [SerializeField] string _displayName;

        // *** Keep magazine and reserve counts when a dropped weapon is picked up again.
        public FirearmAmmo SavedAmmo { get; set; }

        public WeaponSlot Slot => _slot;
        public GameObject EnEquipedWeaponPrefab
        {
            get
            {
                // *** 프리팹 안의 자기 참조는 씬에 배치하면 인스턴스 자신을 가리킬 수 있다.
                // SO가 가리키는 프리팹 에셋을 사용해 씬 Override가 복사되지 않게 한다.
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
            // *** 장착 무기를 복제한 뒤에도 각 재장전 컴포넌트가 복제본 탄창을 바라보게 한다.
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
            rigidbody.useGravity = true; // 장착 무기 복제본을 바닥에서 물리 동작하는 무기로 전환합니다. By_Codex
            rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        public void SetEquippedState()
        {
            SetWeaponBehavioursEnabled(true);
            SetPickupCollidersEnabled(false);

            // *** 바닥에 있을 때만 사용하는 물리 충돌을 장착 중에는 끈다.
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

        // *** 픽업용 Trigger는 바닥을 막지 못하므로 별도의 물리 Collider를 준비한다.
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
                    behaviour.enabled = enabled; // 바닥 무기가 입력 이벤트를 받지 않도록 총기 동작 스크립트만 제어합니다. By_Codex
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
                collider.enabled = enabled; // 장착 중에는 자신의 Pickup Trigger를 감지하지 않도록 합니다. By_Codex
            }
        }

    }
}
