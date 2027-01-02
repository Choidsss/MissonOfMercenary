using System.Collections.Generic;
using MissionOfMercenary;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MIssionOfMercenary
{
    [DefaultExecutionOrder(1000)]
    public class GameplaySettingsMenu : MonoBehaviour
    {
        readonly List<Behaviour> _disabledControls = new List<Behaviour>();
        GameplaySettingsPanel _panel;
        AimModeResultUI _resultUI;
        WeaponManager _weaponManager;
        CrossHairUI _crossHairUI;
        float _previousTimeScale;
        CursorLockMode _previousCursorLock;
        bool _previousCursorVisible;
        bool _isOpen;
        Rigidbody _playerBody;

        [System.Serializable]
        private class SavedPlayerPose
        {
            [SerializeField] private Vector3 _position;
            [SerializeField] private float _yaw;

            public SavedPlayerPose(Rigidbody body)
            {
                _position = body.position;
                _yaw = body.rotation.eulerAngles.y;
            }

            public void Restore(Rigidbody body)
            {
                body.position = _position;
                body.rotation = Quaternion.Euler(0f, _yaw, 0f);
            }
        }

        private const string POSITION_KEY_PREFIX = "Progress.PlayerPose.";
        private string PositionKey { get { return POSITION_KEY_PREFIX + gameObject.scene.name; } }

        public static void ClearSavedPlayerPosition(string sceneName)
        {
            PlayerPrefs.DeleteKey(POSITION_KEY_PREFIX + sceneName);
            PlayerPrefs.Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneHandler()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "MissionOfMercnary" && scene.name != "AimModeScene")
            {
                return;
            }

            if (FindFirstObjectByType<GameplaySettingsMenu>() != null)
            {
                return;
            }

            GameObject canvasObject = new GameObject("Gameplay Settings Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvasObject.AddComponent<GameplaySettingsMenu>();
        }

        private void Awake()
        {
            GameplaySettingsPanel prefab = Resources.Load<GameplaySettingsPanel>("GameplaySettingsPanel");
            if (prefab == null)
            {
                Debug.LogError("게임 설정창 프리팹을 찾을 수 없습니다.", this);
                enabled = false;
                return;
            }

            _panel = Instantiate(prefab, transform, false);
            _panel.Initialize(this, gameObject.AddComponent<LanguageTest>());
            _panel.gameObject.SetActive(false);
            _resultUI = FindFirstObjectByType<AimModeResultUI>();
            _weaponManager = FindFirstObjectByType<WeaponManager>();
            _crossHairUI = FindFirstObjectByType<CrossHairUI>();

            PlayerMove player = FindFirstObjectByType<PlayerMove>();
            if (gameObject.scene.name != MissionCheckpointSave.SceneName && player != null && player.TryGetComponent(out _playerBody) && PlayerPrefs.HasKey(PositionKey))
            {
                SavedPlayerPose pose = JsonUtility.FromJson<SavedPlayerPose>(PlayerPrefs.GetString(PositionKey));
                pose?.Restore(_playerBody);
            }
        }

        public void SavePlayerPosition()
        {
            if (_playerBody != null)
            {
                PlayerPrefs.SetString(PositionKey, JsonUtility.ToJson(new SavedPlayerPose(_playerBody)));
                PlayerPrefs.Save();
            }
        }

        private void Update()
        {
            if (!IsMenuKeyTriggered())
            {
                return;
            }

            if (_resultUI != null && (_resultUI.IsShowing || _resultUI.LastClosedFrame == Time.frameCount))
            {
                return;
            }

            if (_isOpen)
            {
                _panel.HandleEscape();
            }
            else
            {
                OpenSettings();
            }
        }

        private bool IsMenuKeyTriggered()
        {
            if (!_isOpen && CutsceneSkip.IsSkippable)
            {
                return CutsceneSkip.LastTapFrame == Time.frameCount;
            }

            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        }

        private void OpenSettings()
        {
            _isOpen = true;
            _previousTimeScale = Time.timeScale;
            _previousCursorLock = Cursor.lockState;
            _previousCursorVisible = Cursor.visible;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (_crossHairUI != null)
            {
                _crossHairUI.SetSettingsOpen(true);
            }

            if (_weaponManager != null)
            {
                _weaponManager.Weapon?.TriggeredReleased();
                GameObject player = _weaponManager.gameObject;
                DisableControl(player.GetComponent<PlayerLook>());
                DisableControl(player.GetComponent<PlayerWeaponController>());
                DisableControl(player.GetComponent<WeaponManager>());
                DisableControl(player.GetComponent<PlayerAimController>());
                DisableControl(player.GetComponent<PlayerAssasinEnemy>());
            }
            _panel.OpenSettings();
        }

        private void DisableControl(Behaviour control)
        {
            if (control != null && control.enabled)
            {
                _disabledControls.Add(control);
                control.enabled = false;
            }
        }

        public void CloseSettings()
        {
            if (!_isOpen)
            {
                return;
            }

            _isOpen = false;
            _panel.gameObject.SetActive(false);
            foreach (Behaviour control in _disabledControls)
            {
                if (control != null)
                {
                    control.enabled = true;
                }
            }
            _disabledControls.Clear();
            if (_crossHairUI != null)
            {
                _crossHairUI.SetSettingsOpen(false);
            }
            Time.timeScale = _previousTimeScale;
            Cursor.lockState = _previousCursorLock;
            Cursor.visible = _previousCursorVisible;
        }

        private void OnDestroy()
        {
            if (_isOpen)
            {
                AudioListener.volume = GameSettings.MasterVolume;
                CloseSettings();
            }
        }
    }
}
