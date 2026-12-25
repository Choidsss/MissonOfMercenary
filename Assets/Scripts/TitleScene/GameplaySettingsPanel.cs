using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MIssionOfMercenary
{
    // *** 타이틀 설정창과 같은 UI를 게임 중에 사용한다.
    public class GameplaySettingsPanel : MonoBehaviour
    {
        [SerializeField] Slider _sensitivitySlider;
        [SerializeField] Slider _volumeSlider;
        GameplaySettingsMenu _menu;
        LanguageTest _language;

        public void Initialize(GameplaySettingsMenu menu, LanguageTest language)
        {
            _menu = menu;
            _language = language;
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
            _language.BeginSettings();
            _sensitivitySlider.SetValueWithoutNotify(GameSettings.MouseSensitivity);
            _volumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
            gameObject.SetActive(true);
        }

        public void ApplySettings()
        {
            _language.ApplyLanguage();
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
            _language.Cancel();
            AudioListener.volume = GameSettings.MasterVolume;
            _menu.CloseSettings();
        }

        // *** 타이틀과 같은 언어 선택 로직으로 설정창의 문구를 미리 본다.
        public void SelectKorean()
        {
            _language.SelectKorean();
        }

        public void SelectEnglish()
        {
            _language.SelectEnglish();
        }

        // *** Leave the paused scene with a visible menu cursor.
        public void ReturnToMainMenu()
        {
            _menu.SavePlayerPosition();
            CancelSettings();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("Title");
        }

        private void PreviewVolume(float value)
        {
            AudioListener.volume = value;
        }
    }
}
