using UnityEngine;

namespace MIssionOfMercenary
{
    [DisallowMultipleComponent]
    public class PlayerMouseSensitivity : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] float _sensitivity = 1f;

        public float Sensitivity => _sensitivity;

        private void Awake()
        {
            SetSensitivity(GameSettings.MouseSensitivity);
        }

        private void OnValidate()
        {
            SetSensitivity(_sensitivity);
        }

        public void SetSensitivity(float sensitivity)
        {
            if (float.IsNaN(sensitivity) || float.IsInfinity(sensitivity))
            {
                return;
            }

            _sensitivity = Mathf.Max(0.01f, sensitivity);
        }
    }
}
