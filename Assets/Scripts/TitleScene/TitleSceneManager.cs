using UnityEngine;
using UnityEngine.UI;

namespace MIssionOfMercenary
{
    public class TitleSceneManager : MonoBehaviour
    {
        private const string MAIN_SCENE_NAME = "MissionOfMercnary";
        [SerializeField] GameObject _settingsPanel;
        [SerializeField] Slider _sensitivitySlider;

        LanguageTest _languageTest;

        void Awake()
        {
            _languageTest = GetComponent<LanguageTest>();

            _sensitivitySlider.minValue = 0.1f;
            _sensitivitySlider.maxValue = 2f;
            _settingsPanel.SetActive(false);
        }

        public void StartGame()
        {
            SceneLoader.Load(MAIN_SCENE_NAME);
        }

        public void RestartMission()
        {
            MissionCheckpointSave.Clear();
            GameplaySettingsMenu.ClearSavedPlayerPosition(MAIN_SCENE_NAME);
            Time.timeScale = 1f;
            StartGame();
        }

        public void StartAimMode()
        {
            SceneLoader.Load("AimModeScene");
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void ApplySettings()
        {
            _languageTest?.ApplyLanguage();

            GameSettings.SetMouseSensitivity(_sensitivitySlider.value);
            _settingsPanel.SetActive(false);
        }
        public void OpenSettings()
        {
            _languageTest?.BeginSettings();

            _sensitivitySlider.SetValueWithoutNotify(GameSettings.MouseSensitivity);
            _settingsPanel.SetActive(true);
        }

        public void CancelSettings()
        {
            _languageTest?.Cancel();

            _settingsPanel.SetActive(false);
        }
    }
}
