using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MIssionOfMercenary
{
    public class TitleSceneManager : MonoBehaviour
    {
        private const string MAIN_SCENE_NAME = "MissionOfMercnary";
        // *** 씬에서 만든 설정창과 슬라이더를 사용한다.
        [SerializeField] GameObject _settingsPanel;
        [SerializeField] Slider _sensitivitySlider;
        [SerializeField] Slider _volumeSlider;

        LanguageTest _languageTest;

        void Awake()
        {
            _languageTest = GetComponent<LanguageTest>();

            _sensitivitySlider.minValue = 0.1f;
            _sensitivitySlider.maxValue = 2f;
            _volumeSlider.minValue = 0f;
            _volumeSlider.maxValue = 1f;
            _volumeSlider.onValueChanged.AddListener(PreviewVolume);
            _settingsPanel.SetActive(false);
        }

        void OnDestroy()
        {
            _volumeSlider.onValueChanged.RemoveListener(PreviewVolume);
        }

        // *** 저장된 값으로 설정창을 열고 변경 사항을 임시로 조절한다.
        //public void OpenSettings()
        //{
        //    _sensitivitySlider.SetValueWithoutNotify(GameSettings.MouseSensitivity);
        //    _volumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
        //    _settingsPanel.SetActive(true);
        //}

        // *** Apply를 눌렀을 때만 설정을 저장한다.
        //public void ApplySettings()
        //{
        //    GameSettings.SetMouseSensitivity(_sensitivitySlider.value);
        //    GameSettings.SetMasterVolume(_volumeSlider.value);
        //    _settingsPanel.SetActive(false);
        //}

        // *** Cancel과 닫기 버튼은 미리 듣던 음량을 원래대로 복원한다.
        //public void CancelSettings()
        //{
        //    AudioListener.volume = GameSettings.MasterVolume;
        //    _settingsPanel.SetActive(false);
        //}

        void PreviewVolume(float value)
        {
            AudioListener.volume = value;
        }

        public void StartGame()
        {
            // *** 실제 씬 파일 이름으로 메인 게임을 불러온다.
            SceneManager.LoadScene(MAIN_SCENE_NAME);
        }

        // 메인 미션의 저장 위치를 지우고 시작 지점에서 다시 시작한다. By_Codex
        public void RestartMission()
        {
            MissionCheckpointSave.Clear();
            GameplaySettingsMenu.ClearSavedPlayerPosition(MAIN_SCENE_NAME);
            Time.timeScale = 1f;
            StartGame();
        }

        public void StartAimMode()
        {
            SceneManager.LoadScene("AimModeScene");
        }

        public void ApplySettings()
        {
            _languageTest?.ApplyLanguage();

            GameSettings.SetMouseSensitivity(_sensitivitySlider.value);
            GameSettings.SetMasterVolume(_volumeSlider.value);
            _settingsPanel.SetActive(false);
        }
        public void OpenSettings()
        {
            _languageTest?.BeginSettings();

            _sensitivitySlider.SetValueWithoutNotify(GameSettings.MouseSensitivity);
            _volumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
            _settingsPanel.SetActive(true);
        }


        public void CancelSettings()
        {
            _languageTest?.Cancel();

            AudioListener.volume = GameSettings.MasterVolume;
            _settingsPanel.SetActive(false);
        }
    }
}
