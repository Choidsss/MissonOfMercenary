using System;
using System.Collections.Generic;
using UnityEngine;

namespace MIssionOfMercenary
{
    [Serializable]
    public class WeaponState
    {
        public WeaponSlot _slot;
        public string _gunName;
        public int _loaded;
        public int _reserve;

        public bool _hasPose;
        public Vector3 _posePosition;
        public Quaternion _poseRotation;
        public Vector3 _poseScale;
    }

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

        public List<string> _takenSceneWeapons = new List<string>();
        public List<GroundWeaponState> _groundWeapons = new List<GroundWeaponState>();
    }
}