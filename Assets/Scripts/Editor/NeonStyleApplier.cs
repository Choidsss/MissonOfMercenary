using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MIssionOfMercenary
{
    // 타이틀 메뉴와 설정창, 도움말 창에 Neon Tactical 에셋의 모양을 입힌다.
    // 버튼에 연결된 기능은 바꾸지 않으며, 여러 번 실행해도 결과가 같다.
    public static class NeonStyleApplier
    {
        const string TITLE = "Apply Neon Style";
        const string PREFAB_PATH = "Assets/Resources/GameplaySettingsPanel.prefab";
        const string TITLE_SCENE_PATH = "Assets/Scenes/Title.unity";
        const string SPRITE_PATH = "Assets/Plugins_DS/NeonTactical/Sprites/";
        const string ASKED_KEY = "NeonStyleApplier.Asked";

        const string FRAME = "NeonFrame";
        const string BAR = "NeonBar";
        const string LINE = "NeonLine";
        const string DIMMER = "NeonDimmer";
        const string KEY_ICON = "KeyIcon";

        // 에셋의 NT_Cyan 테마 색.
        static readonly Color ACCENT = new Color(0.1765f, 0.8863f, 0.902f);
        static readonly Color DANGER = new Color(1f, 0.1647f, 0.4275f);
        static readonly Color TEXT = new Color(0.902f, 0.9647f, 1f);
        static readonly Color SURFACE = new Color(0.0431f, 0.0784f, 0.1137f);
        static readonly Color BUTTON = new Color(0.075f, 0.14f, 0.19f);
        static readonly Color TRACK = new Color(0.16f, 0.24f, 0.3f);

        static readonly string[] MENU_NAMES = { "GameStartBG", "AimModeBG", "OptionBG", "EndBG", "HelpBG" };

        [InitializeOnLoadMethod]
        private static void ScheduleAsk()
        {
            EditorApplication.delayCall += AskOnce;
        }

        // 아직 적용하지 않았으면 에디터를 켠 동안 한 번만 물어본다.
        private static void AskOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(ASKED_KEY, false)
                || !File.Exists(TITLE_SCENE_PATH) || File.ReadAllText(TITLE_SCENE_PATH).Contains($"m_Name: {FRAME}"))
            {
                return;
            }

            SessionState.SetBool(ASKED_KEY, true);
            if (EditorUtility.DisplayDialog(TITLE, "타이틀 메뉴와 설정창, 도움말 창에 네온 택티컬 디자인을 입힐까요?\n되돌릴 수 있도록 먼저 커밋해 두는 것이 좋습니다.", "입히기", "나중에"))
            {
                Apply();
            }
        }

        [MenuItem("Tools/Apply Neon Style")]
        private static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                ShowMessage("플레이를 멈춘 뒤에 실행해 주세요.");
                return;
            }

            foreach (string spriteName in new[] { "UI/btn_fill", "UI/btn_frame", "UI/panel_bg", "UI/panel_brackets", "UI/fill_square", "Icons/Mono/ui_volume", "Icons/Mono/ui_keyboard" })
            {
                if (LoadSprite(spriteName) == null)
                {
                    ShowMessage($"{spriteName} 이미지를 찾지 못해 바꾸지 않았습니다.");
                    return;
                }
            }

            Scene scene = SceneManager.GetSceneByPath(TITLE_SCENE_PATH);
            bool wasOpen = scene.isLoaded;
            if (wasOpen && scene.isDirty && (!EditorSceneManager.SaveModifiedScenesIfUserWantsTo(new[] { scene }) || scene.isDirty))
            {
                ShowMessage("타이틀 씬에 저장하지 않은 내용이 있어 바꾸지 않았습니다.\n저장한 뒤 Tools > Apply Neon Style을 눌러 주세요.");
                return;
            }

            if (!wasOpen)
            {
                scene = EditorSceneManager.OpenScene(TITLE_SCENE_PATH, OpenSceneMode.Additive);
            }

            string titleResult = StyleTitle(scene);
            if (!wasOpen)
            {
                EditorSceneManager.CloseScene(scene, true);
            }

            ShowMessage($"타이틀: {titleResult}\n게임 중 설정창: {StylePrefab()}");
        }

        private static string StylePrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PREFAB_PATH);
            try
            {
                StylePanel(root.transform);
                PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out bool isSaved);
                return isSaved ? "적용했습니다." : "저장하지 못했습니다.";
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static string StyleTitle(Scene scene)
        {
            Transform startPanel = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == "StartPanel") startPanel = child;
                }
            }

            if (startPanel == null) return "StartPanel을 찾지 못했습니다.";

            foreach (string menuName in MENU_NAMES)
            {
                Transform menu = startPanel.Find(menuName);
                if (menu != null) StyleMenuButton((RectTransform)menu);
            }

            foreach (string panelName in new[] { "SettingsPanel", "HelpPanel" })
            {
                Transform panel = startPanel.Find(panelName);
                if (panel != null) StylePanel(panel);
            }

            Transform gameTitle = startPanel.Find("GameTitle");
            if (gameTitle != null)
            {
                TMP_Text text = gameTitle.GetComponent<TMP_Text>();
                text.color = Color.white;
                text.enableVertexGradient = true;
                text.colorGradient = new VertexGradient(TEXT, TEXT, ACCENT, ACCENT);
            }

            Transform reset = startPanel.Find("Reset");
            if (reset != null) SetColors(reset.GetComponent<Button>(), TEXT, ACCENT);
            Transform resetText = startPanel.Find("ResetButtonText");
            if (resetText != null) resetText.GetComponent<TMP_Text>().color = TEXT;

            EditorSceneManager.MarkSceneDirty(scene);
            return EditorSceneManager.SaveScene(scene) ? "적용했습니다." : "씬을 저장하지 못했습니다.";
        }

        private static void StyleMenuButton(RectTransform menu)
        {
            menu.anchoredPosition = new Vector2(576f, menu.anchoredPosition.y);
            menu.sizeDelta = new Vector2(410f, 76f);

            Button button = menu.GetComponentInChildren<Button>(true);
            if (button == null) return;

            SetRect(button.transform, 0f, 0f, 1f, 1f);
            // 글자 뒤에 따로 깔려 있던 이미지는 버튼 배경과 겹치므로 끈다.
            Transform oldFill = button.transform.Find("Fill");
            if (oldFill != null && oldFill.TryGetComponent(out Image oldImage)) oldImage.enabled = false;

            StyleButton(button, false, 40f);
            RectTransform bar = AddImage(button.transform, BAR, "UI/fill_square", ACCENT, false);
            bar.SetSiblingIndex(1);
            bar.anchorMin = new Vector2(0f, 0.25f);
            bar.anchorMax = new Vector2(0f, 0.75f);
            bar.offsetMin = new Vector2(16f, 0f);
            bar.offsetMax = new Vector2(21f, 0f);
        }

        private static void StylePanel(Transform panel)
        {
            // 창이 열리면 뒤 화면을 어둡게 하고 뒤에 있는 버튼이 눌리지 않게 한다.
            RectTransform dimmer = AddImage(panel, DIMMER, "UI/fill_square", new Color(0f, 0f, 0f, 0.88f), false);
            dimmer.GetComponent<Image>().raycastTarget = true;
            dimmer.anchorMin = dimmer.anchorMax = new Vector2(0.5f, 0.5f);
            dimmer.sizeDelta = new Vector2(8000f, 8000f);

            foreach (string windowName in new[] { "BackGround", "SoundSettingsWindow", "KeySettingsWindow" })
            {
                Transform window = panel.Find(windowName);
                if (window != null) StyleWindow(window);
            }
        }

        private static void StyleWindow(Transform window)
        {
            SetSprite(window.GetComponent<Image>(), "UI/panel_bg", Color.white, true, 0.5f);

            foreach (Transform child in window)
            {
                if (child.name == FRAME || child.name == LINE || child.name == "CaptureCover") continue;

                if (child.TryGetComponent(out Button button)) StyleWindowButton(button);
                else if (child.TryGetComponent(out Slider slider)) StyleSlider(slider);
                else if (child.TryGetComponent(out TMP_Text text)) StyleText(text);
            }

            StyleIcons(window);

            RectTransform line = AddImage(window, LINE, "UI/fill_square", new Color(ACCENT.r, ACCENT.g, ACCENT.b, 0.45f), false);
            SetRect(line, 0.06f, 0.81f, 0.94f, 0.813f);
            RectTransform frame = AddImage(window, FRAME, "UI/panel_brackets", ACCENT, true, 0.5f);
            SetRect(frame, 0f, 0f, 1f, 1f);
            frame.offsetMin = new Vector2(-12f, -12f);
            frame.offsetMax = new Vector2(12f, 12f);
        }

        private static void StyleWindowButton(Button button)
        {
            RectTransform rect = (RectTransform)button.transform;
            switch (button.name)
            {
                case "UndoButton":
                    SetRect(rect, 0.895f, 0.855f, 0.965f, 0.942f);
                    button.GetComponent<Image>().preserveAspect = true;
                    SetColors(button, TEXT, DANGER);
                    return;

                case "ApplyButton":
                case "CancelButton":
                case "ResetButton":
                case "BackToMain":
                    SetRect(rect, rect.anchorMin.x, 0.06f, rect.anchorMax.x, 0.155f);
                    break;
            }

            StyleButton(button, button.name == "ApplyButton", 30f);
        }

        private static void StyleButton(Button button, bool isPrimary, float fontSize)
        {
            Image image = button.GetComponent<Image>();
            SetSprite(image, "UI/btn_fill", Color.white, true);
            button.targetGraphic = image;
            SetColors(button, isPrimary ? ACCENT : BUTTON, isPrimary ? Color.Lerp(ACCENT, Color.white, 0.5f) : Color.Lerp(BUTTON, ACCENT, 0.4f));

            RectTransform frame = AddImage(button.transform, FRAME, "UI/btn_frame", new Color(ACCENT.r, ACCENT.g, ACCENT.b, 0.55f), true);
            SetRect(frame, 0f, 0f, 1f, 1f);

            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label == null) return;

            label.color = isPrimary ? SURFACE : TEXT;
            label.enableAutoSizing = true;
            label.fontSizeMin = 12f;
            label.fontSizeMax = fontSize;
        }

        private static void StyleSlider(Slider slider)
        {
            Transform background = slider.transform.Find("Background");
            if (background != null)
            {
                SetSprite(background.GetComponent<Image>(), "UI/fill_square", TRACK, false);
                SetRect(background, 0f, 0.4f, 1f, 0.6f);
            }

            if (slider.fillRect != null)
            {
                SetSprite(slider.fillRect.GetComponent<Image>(), "UI/fill_square", ACCENT, false);
                RectTransform area = (RectTransform)slider.fillRect.parent;
                area.anchorMin = new Vector2(area.anchorMin.x, 0.4f);
                area.anchorMax = new Vector2(area.anchorMax.x, 0.6f);
            }

            if (slider.handleRect != null)
            {
                Image handle = slider.handleRect.GetComponent<Image>();
                SetSprite(handle, "UI/fill_square", Color.white, false);
                slider.handleRect.sizeDelta = new Vector2(12f, -12f);
                slider.targetGraphic = handle;
                SetColors(slider, TEXT, ACCENT);
            }
        }

        private static void StyleText(TMP_Text text)
        {
            if (text.name == "UsedWarning")
            {
                text.color = DANGER;
                return;
            }

            text.color = text.name.EndsWith("Value") ? ACCENT : TEXT;
            if (text.name == "Settings" || text.name == "HelpTitle")
            {
                text.enableAutoSizing = true;
                text.fontSizeMin = 20f;
                text.fontSizeMax = 56f;
            }
            else if (text.name != "HelpBody")
            {
                text.enableAutoSizing = true;
                text.fontSizeMin = 12f;
                text.fontSizeMax = 30f;
            }
        }

        private static void StyleIcons(Transform window)
        {
            Transform sound = window.Find("SoundIcon");
            if (sound == null) return;

            SetIcon(sound, "Icons/Mono/ui_volume", 0.455f, 0.55f);
            Transform key = window.Find(KEY_ICON) ?? AddImage(window, KEY_ICON, "Icons/Mono/ui_keyboard", ACCENT, false);
            SetIcon(key, "Icons/Mono/ui_keyboard", 0.57f, 0.665f);
        }

        private static void SetIcon(Transform icon, string spriteName, float bottom, float top)
        {
            Image image = icon.GetComponent<Image>();
            SetSprite(image, spriteName, ACCENT, false);
            image.preserveAspect = true;
            SetRect(icon, 0.15f, bottom, 0.24f, top);
        }

        // 이미 만든 장식이 있으면 다시 사용한다.
        private static RectTransform AddImage(Transform parent, string imageName, string spriteName, Color color, bool isSliced, float pixelMultiplier = 1f)
        {
            Transform found = parent.Find(imageName);
            if (found == null)
            {
                GameObject created = new GameObject(imageName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                created.layer = parent.gameObject.layer;
                found = created.transform;
                found.SetParent(parent, false);
            }

            Image image = found.GetComponent<Image>();
            SetSprite(image, spriteName, color, isSliced, pixelMultiplier);
            image.raycastTarget = false;
            // 글자를 가리지 않도록 가장 뒤에 놓는다.
            found.SetAsFirstSibling();
            return (RectTransform)found;
        }

        private static void SetSprite(Image image, string spriteName, Color color, bool isSliced, float pixelMultiplier = 1f)
        {
            image.sprite = LoadSprite(spriteName);
            image.type = isSliced ? Image.Type.Sliced : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = pixelMultiplier;
            image.color = color;
        }

        private static void SetColors(Selectable target, Color normal, Color highlighted)
        {
            if (target.targetGraphic != null) target.targetGraphic.color = Color.white;

            target.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = target.colors;
            colors.normalColor = normal;
            colors.selectedColor = normal;
            colors.highlightedColor = highlighted;
            colors.pressedColor = Color.Lerp(highlighted, Color.white, 0.4f);
            colors.colorMultiplier = 1f;
            target.colors = colors;
        }

        private static void SetRect(Transform target, float left, float bottom, float right, float top)
        {
            RectTransform rect = (RectTransform)target;
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Sprite LoadSprite(string spriteName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{SPRITE_PATH}{spriteName}.png");
        }

        private static void ShowMessage(string message)
        {
            EditorUtility.DisplayDialog(TITLE, message, "확인");
        }
    }
}