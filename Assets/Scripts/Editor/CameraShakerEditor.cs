using UnityEngine;

namespace MIssionOfMercenary
{
    [CreateAssetMenu(fileName = "CameraShakerEditor", menuName = "Camera/Shake Profile")]
    public class CameraShakerEditor : ScriptableObject
    {
        [Header("Vibration Const")]
        [Header("Horizontal Vibration")]
        [SerializeField] float _horizontalVibration;

        [Header("Vertical Vibration")]
        [SerializeField] float _verticalVibration;

        [Header("Frequency")]
        [SerializeField] float _frequency;

        public float HorizontalVibration { get { return _horizontalVibration; } }
        public float VerticalVibration { get { return _verticalVibration; } }
        public float Frequency { get { return _frequency; } }
    }
}
