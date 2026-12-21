using UnityEngine;

namespace MIssionOfMercenary
{
    [DisallowMultipleComponent]
    public class PlayerMouseSensitivity : MonoBehaviour
    {
        // 추가: 기존 카메라 속도에 곱하는 사용자 민감도. 1은 기존 속도 유지.
        [SerializeField, Min(0.01f)] float _sensitivity = 1f;

        public float Sensitivity => _sensitivity;

        // *** 저장된 감도를 두 게임 모드의 Player에 적용한다.
        private void Awake()
        {
            SetSensitivity(GameSettings.MouseSensitivity);
        }

        private void OnValidate()
        {
            SetSensitivity(_sensitivity);
        }

        // 추가: 이후 UI 슬라이더에서 직접 호출할 수 있는 설정 진입점.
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
