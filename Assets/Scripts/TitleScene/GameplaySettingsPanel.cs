using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MIssionOfMercenary
{
    public class GameplaySettingsPanel : MonoBehaviour
    {
        [SerializeField] Slider _sensitivitySlider;
        SettingsSubWindow[] _subWindows;
        GameplaySettingsMenu _menu;
        LanguageTest _language;

        public void Initialize(GameplaySettingsMenu menu, LanguageTest language)
        {
            _menu = menu;
            _language = language;
            _sensitivitySlider.minValue = 0.1f;
            _sensitivitySlider.maxValue = 2f;
            _subWindows = GetComponentsInChildren<SettingsSubWindow>(true);
        }

        public void HandleEscape()
        {
            foreach (SettingsSubWindow window in _subWindows)
            {
                if (window.gameObject.activeSelf)
                {
                    if (!window.IsBusy)
                    {
                        window.Undo();
                    }

                    return;
                }
            }

            CancelSettings();
        }

        public void OpenSettings()
        {
            _language.BeginSettings();
            _sensitivitySlider.SetValueWithoutNotify(GameSettings.MouseSensitivity);
            gameObject.SetActive(true);
        }

        public void ApplySettings()
        {
            _language.ApplyLanguage();
            GameSettings.SetMouseSensitivity(_sensitivitySlider.value);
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
            _menu.CloseSettings();
        }

        public void SelectKorean()
        {
            _language.SelectKorean();
        }

        public void SelectEnglish()
        {
            _language.SelectEnglish();
        }

        public void ReturnToMainMenu()
        {
            _menu.SavePlayerPosition();
            CancelSettings();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("Title");
        }
    }
}
