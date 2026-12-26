using System.Collections.Generic;
using UnityEngine;

namespace MIssionOfMercenary
{
    public enum BodyPart
    {
        Head,
        Body,
        Arms,
        Legs
    }

    public class EnemyBodyPart : MonoBehaviour
    {
        [SerializeField] Collider _leftArm1;
        [SerializeField] Collider _leftArm2;
        [SerializeField] Collider _righttArm1;
        [SerializeField] Collider _rightArm2;
        [SerializeField] Collider _lefLeg1;
        [SerializeField] Collider _leftLeg2;
        [SerializeField] Collider _rightLeg1;
        [SerializeField] Collider _rightLeg2;
        [SerializeField] Collider _pelvis;
        [SerializeField] Collider _chest;
        [SerializeField] Collider _head;
        [SerializeField] BoxCollider _aimModeHead;

        // *** Called on the inactive aim target before Awake registers its body parts.
        public void UseAimModeHead()
        {
            if (_aimModeHead == null)
            {
                return;
            }

            _head.enabled = false;
            _head = _aimModeHead;
            _head.enabled = true;
        }

        Dictionary<Collider, BodyPart> _dicPartName = new Dictionary<Collider, BodyPart>();
        // *** 에임 모드에서 적중 부위를 집계할 수 있도록 알린다.
        public event System.Action<BodyPart> HitRegistered;

        private void Awake()
        {
            SetBodyPartName();
        }

        void SetBodyPartName()
        {
            _dicPartName.Add(_leftArm1, BodyPart.Arms);
            _dicPartName.Add(_leftArm2, BodyPart.Arms);
            _dicPartName.Add(_righttArm1, BodyPart.Arms);
            _dicPartName.Add(_rightArm2, BodyPart.Arms);
            _dicPartName.Add(_lefLeg1, BodyPart.Legs);
            _dicPartName.Add(_leftLeg2, BodyPart.Legs);
            _dicPartName.Add(_rightLeg1, BodyPart.Legs);
            _dicPartName.Add(_rightLeg2, BodyPart.Legs);
            _dicPartName.Add(_pelvis, BodyPart.Body);
            _dicPartName.Add(_chest, BodyPart.Body);
            _dicPartName.Add(_head, BodyPart.Head);
        }

        public BodyPart GiveHitPart(RaycastHit muzzleHit)
        {
            // 등록되지 않은 Collider에서는 예외가 발생하므로 TryGetValue(muzzleHit.collider, out BodyPart hitPart)로 확인한 뒤 hitPart 또는 기본 부위를 반환해야 한다. By Codex
            BodyPart hitPart = _dicPartName[muzzleHit.collider];
            HitRegistered?.Invoke(hitPart);
            return hitPart;
        }
    }
}
