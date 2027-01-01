using System;
using System.Collections.Generic;
using UnityEngine;

namespace MIssionOfMercenary
{
    // 체크포인트에 저장하는 슬롯별 무기와 탄약 상태.
    [Serializable]
    public class WeaponState
    {
        public WeaponSlot _slot;
        public string _gunName;
        public int _loaded;
        public int _reserve;

        // 씬에서 주운 권총에만 기록된 장착 자세.
        public bool _hasPose;
        public Vector3 _posePosition;
        public Quaternion _poseRotation;
        public Vector3 _poseScale;
    }

    // 플레이어가 바닥에 내려놓은 총의 상태.
    [Serializable]
    public class GroundWeaponState
    {
        public WeaponState _weapon;
        public Vector3 _position;
        public Quaternion _rotation;
        public Vector3 _scale;
    }

    [Serializable]
    public class WeaponLoadout
    {
        public WeaponSlot _currentSlot;
        public List<WeaponState> _weapons = new List<WeaponState>();

        // 씬에 놓여 있던 총 중 이미 주운 총의 경로.
        public List<string> _takenSceneWeapons = new List<string>();
        public List<GroundWeaponState> _groundWeapons = new List<GroundWeaponState>();
    }
}