using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MIssionOfMercenary
{
    // *** 메인 게임과 에임 모드에서만 설정창을 생성한다.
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
            _panel.Initialize(this);
            _panel.gameObject.SetActive(false);
            _resultUI = FindFirstObjectByType<AimModeResultUI>();
            _weaponManager = FindFirstObjectByType<WeaponManager>();
            _crossHairUI = FindFirstObjectByType<CrossHairUI>();
        }

        private void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                return;
            }

            // *** 결과창을 닫는 Esc가 같은 프레임에 설정창을 열지 않도록 한다.
            if (_resultUI != null && (_resultUI.IsShowing || _resultUI.LastClosedFrame == Time.frameCount))
            {
                return;
            }

            if (_isOpen)
            {
                _panel.CancelSettings();
            }
            else
            {
                OpenSettings();
            }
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
            // *** 설정창에서 크로스헤어가 보이지 않게 한다.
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
