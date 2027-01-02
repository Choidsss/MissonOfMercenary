using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace MIssionOfMercenary
{
    // 한 번 끝까지 본 연출을 ESC를 길게 눌러 건너뛰게 한다.
    public class CutsceneSkip : MonoBehaviour
    {
        const string SEEN_KEY_PREFIX = "Cutscene.Seen.";
        const float HOLD_DURATION = 1f;

        Action _onSkip;
        GameObject _hint;
        RectTransform _gauge;
        float _heldTime;
        bool _isActive;
        bool _isHolding;

        // 설정창이 ESC를 짧게 누른 것과 길게 누른 것을 구분할 때 사용한다.
        public static bool IsSkippable { get; private set; }
        public static int LastTapFrame { get; private set; } = -1;

        private string SeenKey => SEEN_KEY_PREFIX + gameObject.scene.name + "." + name;

        public void Begin(Action onSkip)
        {
            End();

            if (PlayerPrefs.GetInt(SeenKey, 0) == 0)
            {
                return;
            }

            _onSkip = onSkip;
            _isActive = true;
            IsSkippable = true;
            ShowHint();
        }

        public void End()
        {
            if (!_isActive)
            {
                return;
            }

            _isActive = false;
            IsSkippable = false;
            _onSkip = null;
            ResetHold();

            if (_hint != null)
            {
                _hint.SetActive(false);
            }
        }

        public void MarkSeen()
        {
            PlayerPrefs.SetInt(SeenKey, 1);
            PlayerPrefs.Save();
        }

        private void OnDisable()
        {
            End();
        }

        private void Update()
        {
            if (!_isActive || Keyboard.current == null)
            {
                return;
            }

            // 설정창이 열려 있는 동안의 ESC는 설정창을 닫는 입력이다.
            if (Time.timeScale == 0f)
            {
                ResetHold();
                return;
            }

            // 연출 전부터 누르고 있던 ESC는 무시하고, 새로 누른 입력만 센다.
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                _isHolding = true;
            }

            if (!_isHolding || !Keyboard.current.escapeKey.isPressed)
            {
                if (_isHolding)
                {
                    LastTapFrame = Time.frameCount;
                }

                ResetHold();
                return;
            }

            _heldTime += Time.unscaledDeltaTime;
            SetGauge(_heldTime / HOLD_DURATION);

            if (_heldTime >= HOLD_DURATION)
            {
                Action onSkip = _onSkip;
                End();
                onSkip?.Invoke();
            }
        }

        private void ResetHold()
        {
            _isHolding = false;
            _heldTime = 0f;
            SetGauge(0f);
        }

        private void SetGauge(float progress)
        {
            if (_gauge != null)
            {
                _gauge.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
            }
        }

        private void ShowHint()
        {
            if (_hint == null)
            {
                CreateHint();
            }

            _hint.SetActive(true);
        }

        // 화면 오른쪽 아래에 안내 문구와 누른 시간을 보여주는 게이지를 만든다.
        private void CreateHint()
        {
            // 트리거 오브젝트의 크기 값이 UI에 영향을 주지 않도록 부모 없이 만든다.
            _hint = new GameObject("Cutscene Skip Hint", typeof(Canvas), typeof(CanvasScaler));
            Canvas canvas = _hint.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            CanvasScaler scaler = _hint.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            TextMeshProUGUI text = CreateChild<TextMeshProUGUI>("Text", _hint.transform);
            text.text = LocalizationSettings.StringDatabase.GetLocalizedString("UI", "prompt_skip");
            text.fontSize = 28f;
            text.alignment = TextAlignmentOptions.Right;
            text.raycastTarget = false;
            PlaceBottomRight(text.rectTransform, new Vector2(-60f, 72f), new Vector2(320f, 40f));

            Image background = CreateChild<Image>("Gauge Background", _hint.transform);
            background.color = new Color(1f, 1f, 1f, 0.25f);
            background.raycastTarget = false;
            PlaceBottomRight(background.rectTransform, new Vector2(-60f, 60f), new Vector2(240f, 6f));

            Image gauge = CreateChild<Image>("Gauge", background.transform);
            gauge.raycastTarget = false;
            _gauge = gauge.rectTransform;
            _gauge.anchorMin = Vector2.zero;
            SetGauge(0f);
            _gauge.offsetMin = Vector2.zero;
            _gauge.offsetMax = Vector2.zero;
        }

        private static T CreateChild<T>(string childName, Transform parent) where T : Graphic
        {
            GameObject child = new GameObject(childName, typeof(RectTransform), typeof(CanvasRenderer));
            child.transform.SetParent(parent, false);
            return child.AddComponent<T>();
        }

        private static void PlaceBottomRight(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}