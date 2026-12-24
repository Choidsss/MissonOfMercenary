using UnityEngine;
using UnityEngine.UI;

namespace MIssionOfMercenary
{
    // *** 타이틀 설정창과 같은 UI를 게임 중에 사용한다.
    public class GameplaySettingsPanel : MonoBehaviour
    {
        [SerializeField] Slider _sensitivitySlider;
        [SerializeField] Slider _volumeSlider;
        GameplaySettingsMenu _menu;

        public void Initialize(GameplaySettingsMenu menu)
        {
            _menu = menu;
            _sensitivitySlider.minValue = 0.1f;
            _sensitivitySlider.maxValue = 2f;
            _volumeSlider.minValue = 0f;
            _volumeSlider.maxValue = 1f;
            _volumeSlider.onValueChanged.AddListener(PreviewVolume);
        }

        private void OnDestroy()
        {
            if (_volumeSlider != null)
            {
                _volumeSlider.onValueChanged.RemoveListener(PreviewVolume);
            }
        }

        public void OpenSettings()
        {
            _sensitivitySlider.SetValueWithoutNotify(GameSettings.MouseSensitivity);
            _volumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
            gameObject.SetActive(true);
        }

        public void ApplySettings()
        {
            GameSettings.SetMouseSensitivity(_sensitivitySlider.value);
            GameSettings.SetMasterVolume(_volumeSlider.value);
            // *** 게임 도중에도 변경된 감도를 즉시 적용한다.
            PlayerMouseSensitivity sensitivity = FindFirstObjectByType<PlayerMouseSensitivity>();
            if (sensitivity != null)
            {
                sensitivity.SetSensitivity(GameSettings.MouseSensitivity);
            }
            _menu.CloseSettings();
        }

        public void CancelSettings()
        {
            AudioListener.volume = GameSettings.MasterVolume;
            _menu.CloseSettings();
        }

        private void PreviewVolume(float value)
        {
            AudioListener.volume = value;
        }
    }
}
