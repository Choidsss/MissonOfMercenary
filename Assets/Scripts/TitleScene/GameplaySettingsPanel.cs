using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MIssionOfMercenary
{
    // *** 타이틀 설정창과 같은 UI를 게임 중에 사용한다.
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

        // Esc를 누르면 열려 있는 하위 창부터 하나씩 닫는다.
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
    }
}
