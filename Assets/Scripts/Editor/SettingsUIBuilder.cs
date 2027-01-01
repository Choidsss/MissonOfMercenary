using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MIssionOfMercenary
{
    // 타이틀과 게임 중 Settings 창에 소리 설정과 키 설정 창을 만든다.
    // 기존 창의 슬라이더와 버튼을 복제해 같은 디자인을 사용하고, 이미 만든 창은 건드리지 않는다.
    public static class SettingsUIBuilder
    {
        const string TITLE = "Build Settings UI";
        const string PREFAB_PATH = "Assets/Resources/GameplaySettingsPanel.prefab";
        const string TITLE_SCENE_PATH = "Assets/Scenes/Title.unity";
        const string ACTIONS_PATH = "Assets/InputAction/MOMInputAction.inputactions";
        const string TABLE_NAME = "UI";
        const string ASKED_KEY = "SettingsUIBuilder.Asked";

        const string SOUND_WINDOW = "SoundSettingsWindow";
        const string KEY_WINDOW = "KeySettingsWindow";

        static readonly string[,] TEXTS =
        {
            { "settings_sound_title", "소리 설정", "Sound Settings" },
            { "settings_key_title", "키 설정", "Key Settings" },
            { "settings_volume_master", "전체", "Master" },
            { "settings_volume_gun", "총소리", "Guns" },
            { "settings_volume_background", "배경소리", "Background" },
            { "settings_volume_footstep", "발걸음", "Footsteps" },
            { "settings_volume_effect", "효과음", "Effects" },
            { "settings_key_forward", "앞으로", "Forward" },
            { "settings_key_backward", "뒤로", "Backward" },
            { "settings_key_left", "왼쪽", "Left" },
            { "settings_key_right", "오른쪽", "Right" },
            { "settings_key_shot", "발사", "Fire" },
            { "settings_key_zoom", "조준", "Aim" },
            { "settings_key_pickup", "줍기", "Pick Up" },
            { "settings_key_assassinate", "암살", "Assassinate" },
            { "settings_default", "초기화", "Reset" },
            { "settings_key_press", "바꿀 키를 누르세요 (ESC: 취소)", "Press a key (ESC: Cancel)" },
            { "settings_key_used", "이미 사용 중인 키입니다", "This key is already in use" }
        };

        // 글자 키, SoundCategory 순서와 같다.
        static readonly string[] VOLUME_TEXTS =
        {
            "settings_volume_master", "settings_volume_gun", "settings_volume_background", "settings_volume_footstep", "settings_volume_effect"
        };

        // 글자 키, 입력 동작 이름, 묶인 동작의 방향.
        static readonly string[,] KEY_ROWS =
        {
            { "settings_key_forward", "Move", "up" },
            { "settings_key_backward", "Move", "down" },
            { "settings_key_left", "Move", "left" },
            { "settings_key_right", "Move", "right" },
            { "settings_key_shot", "Shot", "" },
            { "settings_key_zoom", "ZoomIn", "" },
            { "settings_key_pickup", "PickUp", "" },
            { "settings_key_assassinate", "Assasin", "" }
        };

        static Dictionary<string, long> _textIds;
        static TableReference _table;

        [InitializeOnLoadMethod]
        private static void ScheduleAsk()
        {
            EditorApplication.delayCall += AskOnce;
        }

        // 아직 만들지 않았으면 에디터를 켠 동안 한 번만 물어본다.
        private static void AskOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(ASKED_KEY, false))
            {
                return;
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            if (prefab == null || prefab.transform.Find(SOUND_WINDOW) != null)
            {
                return;
            }

            SessionState.SetBool(ASKED_KEY, true);
            if (EditorUtility.DisplayDialog(TITLE, "Settings 창에 소리 설정과 키 설정 창을 만들까요?\n타이틀 씬과 게임 중 설정창에 적용하고 저장합니다.", "만들기", "나중에"))
            {
                Build();
            }
        }

        [MenuItem("Tools/Build Settings UI")]
        private static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                ShowMessage("플레이를 멈춘 뒤에 실행해 주세요.");
                return;
            }

            InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ACTIONS_PATH);
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(TABLE_NAME);
            if (actions == null || collection == null)
            {
                ShowMessage("입력 설정이나 UI 번역 테이블을 찾지 못해 바꾸지 않았습니다.");
                return;
            }

            // 타이틀 씬을 편집 중이면 저장할지 먼저 물어본다.
            Scene titleScene = SceneManager.GetSceneByPath(TITLE_SCENE_PATH);
            bool wasOpen = titleScene.IsValid() && titleScene.isLoaded;
            if (wasOpen && titleScene.isDirty && !EditorSceneManager.SaveModifiedScenesIfUserWantsTo(new[] { titleScene }))
            {
                return;
            }

            AddTexts(collection);

            string prefabResult = BuildPrefab(actions);

            if (!wasOpen)
            {
                titleScene = EditorSceneManager.OpenScene(TITLE_SCENE_PATH, OpenSceneMode.Additive);
            }

            string titleResult = BuildTitle(titleScene, actions);

            if (!wasOpen)
            {
                EditorSceneManager.CloseScene(titleScene, true);
            }

            ShowMessage($"게임 중 설정창: {prefabResult}\n타이틀 설정창: {titleResult}");
        }

        private static string BuildPrefab(InputActionAsset actions)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PREFAB_PATH);
            try
            {
                string result = BuildPanel(root.transform, actions, out bool isBuilt);
                if (isBuilt)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
                }

                return result;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static string BuildTitle(Scene scene, InputActionAsset actions)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name != "SettingsPanel") continue;

                    string result = BuildPanel(child, actions, out bool isBuilt);
                    if (isBuilt)
                    {
                        EditorSceneManager.MarkSceneDirty(scene);
                        EditorSceneManager.SaveScene(scene);
                    }

                    return result;
                }
            }

            return "SettingsPanel을 찾지 못했습니다.";
        }

        private static string BuildPanel(Transform panel, InputActionAsset actions, out bool isBuilt)
        {
            isBuilt = false;
            if (panel.Find(SOUND_WINDOW) != null || panel.Find(KEY_WINDOW) != null)
            {
                return "이미 있어서 그대로 두었습니다.";
            }

            Transform main = panel.Find("BackGround");
            foreach (string childName in new[] { "SoundSlider", "SoundText", "CancelButton", "ApplyButton", "UndoButton", "Settings" })
            {
                if (main == null || main.Find(childName) == null)
                {
                    return $"{childName}을 찾지 못해 바꾸지 않았습니다.";
                }
            }

            SoundSettingsWindow soundWindow = CreateWindow<SoundSettingsWindow>(panel, main, SOUND_WINDOW, "settings_sound_title");
            FillSoundWindow(soundWindow, main);
            KeySettingsWindow keyWindow = CreateWindow<KeySettingsWindow>(panel, main, KEY_WINDOW, "settings_key_title");
            FillKeyWindow(keyWindow, main, actions);

            // 본래 창에는 소리 아이콘 옆 버튼과 키 설정 버튼만 남긴다.
            Button keyButton = CreateButton(main, main, "KeySettingsButton", "settings_key_title", new Rect(0.287f, 0.575f, 0.422f, 0.085f));
            UnityEventTools.AddPersistentListener(keyButton.onClick, keyWindow.Open);
            Button soundButton = CreateButton(main, main, "SoundSettingsButton", "settings_sound_title", new Rect(0.287f, 0.46f, 0.422f, 0.085f));
            UnityEventTools.AddPersistentListener(soundButton.onClick, soundWindow.Open);
            Object.DestroyImmediate(main.Find("SoundSlider").gameObject);
            Object.DestroyImmediate(main.Find("SoundText").gameObject);

            isBuilt = true;
            return "만들었습니다.";
        }

        // 본래 창을 복제한 뒤 제목, Undo, Apply, 초기화 버튼만 남긴다.
        private static T CreateWindow<T>(Transform panel, Transform main, string windowName, string titleKey) where T : SettingsSubWindow
        {
            GameObject windowObject = Object.Instantiate(main.gameObject, panel);
            windowObject.name = windowName;
            windowObject.SetActive(false);
            Transform window = windowObject.transform;

            for (int i = window.childCount - 1; i >= 0; i--)
            {
                GameObject child = window.GetChild(i).gameObject;
                if (child.name != "UndoButton" && child.name != "Settings" && child.name != "ApplyButton" && child.name != "CancelButton")
                {
                    Object.DestroyImmediate(child);
                }
            }

            T component = windowObject.AddComponent<T>();
            SerializedObject serialized = new SerializedObject(component);
            serialized.FindProperty("_mainView").objectReferenceValue = main.gameObject;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            SetText(window.Find("Settings").GetComponent<TMP_Text>(), titleKey);
            UnityEventTools.AddPersistentListener(ClearClick(window.Find("UndoButton")), component.Undo);

            Transform apply = window.Find("ApplyButton");
            SetRect(apply, new Rect(0.57f, 0.04f, 0.226f, 0.13f));
            UnityEventTools.AddPersistentListener(ClearClick(apply), component.Apply);

            Transform reset = window.Find("CancelButton");
            reset.name = "ResetButton";
            SetRect(reset, new Rect(0.26f, 0.04f, 0.226f, 0.13f));
            SetText(reset.GetComponentInChildren<TMP_Text>(true), "settings_default");
            UnityEventTools.AddPersistentListener(ClearClick(reset), component.ResetToDefault);
            return component;
        }

        private static void FillSoundWindow(SoundSettingsWindow window, Transform main)
        {
            SerializedObject serialized = new SerializedObject(window);
            SerializedProperty rows = serialized.FindProperty("_rows");
            rows.arraySize = VOLUME_TEXTS.Length;

            for (int i = 0; i < VOLUME_TEXTS.Length; i++)
            {
                float y = 0.68f - i * 0.11f;
                CreateText(window.transform, main, $"{(SoundCategory)i}Text", VOLUME_TEXTS[i], new Rect(0.07f, y, 0.27f, 0.07f), TextAlignmentOptions.Right);

                GameObject slider = Object.Instantiate(main.Find("SoundSlider").gameObject, window.transform);
                slider.name = $"{(SoundCategory)i}Slider";
                SetRect(slider.transform, new Rect(0.38f, y, 0.42f, 0.07f));

                TMP_Text value = CreateText(window.transform, main, $"{(SoundCategory)i}Value", null, new Rect(0.82f, y, 0.13f, 0.07f), TextAlignmentOptions.Left);
                value.text = "100%";

                SerializedProperty row = rows.GetArrayElementAtIndex(i);
                row.FindPropertyRelative("_category").enumValueIndex = i;
                row.FindPropertyRelative("_slider").objectReferenceValue = slider.GetComponent<Slider>();
                row.FindPropertyRelative("_valueText").objectReferenceValue = value;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void FillKeyWindow(KeySettingsWindow window, Transform main, InputActionAsset actions)
        {
            SerializedObject serialized = new SerializedObject(window);
            serialized.FindProperty("_actions").objectReferenceValue = actions;
            SerializedProperty rows = serialized.FindProperty("_rows");
            int count = KEY_ROWS.GetLength(0);
            rows.arraySize = count;

            // 왼쪽 줄에는 이동, 오른쪽 줄에는 나머지 동작을 놓는다.
            for (int i = 0; i < count; i++)
            {
                int line = i % (count / 2);
                float x = i < count / 2 ? 0.05f : 0.51f;
                float y = 0.67f - line * 0.115f;
                string rowName = KEY_ROWS[i, 1] + KEY_ROWS[i, 2];

                CreateText(window.transform, main, $"{rowName}Text", KEY_ROWS[i, 0], new Rect(x, y, 0.19f, 0.085f), TextAlignmentOptions.Right);
                Button button = CreateButton(window.transform, main, $"{rowName}Button", null, new Rect(x + 0.21f, y, 0.22f, 0.085f));

                SerializedProperty row = rows.GetArrayElementAtIndex(i);
                row.FindPropertyRelative("_actionName").stringValue = KEY_ROWS[i, 1];
                row.FindPropertyRelative("_partName").stringValue = KEY_ROWS[i, 2];
                row.FindPropertyRelative("_button").objectReferenceValue = button;
                row.FindPropertyRelative("_keyText").objectReferenceValue = button.GetComponentInChildren<TMP_Text>(true);
            }

            TMP_Text warning = CreateText(window.transform, main, "UsedWarning", "settings_key_used", new Rect(0.1f, 0.21f, 0.8f, 0.07f), TextAlignmentOptions.Center);
            warning.color = new Color(1f, 0.35f, 0.3f);
            warning.gameObject.SetActive(false);

            GameObject cover = new GameObject("CaptureCover", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            cover.layer = window.gameObject.layer;
            cover.transform.SetParent(window.transform, false);
            RectTransform coverRect = (RectTransform)cover.transform;
            // 화면비가 달라도 화면 전체를 덮도록 넉넉하게 잡는다.
            coverRect.sizeDelta = new Vector2(8000f, 8000f);
            cover.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.9f);

            TMP_Text guide = CreateText(cover.transform, main, "GuideText", "settings_key_press", new Rect(0f, 0f, 1f, 1f), TextAlignmentOptions.Center);
            guide.rectTransform.anchorMin = guide.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            guide.rectTransform.sizeDelta = new Vector2(1000f, 120f);
            guide.fontSizeMax = 54f;
            guide.color = Color.white;
            cover.SetActive(false);

            serialized.FindProperty("_captureCover").objectReferenceValue = cover;
            serialized.FindProperty("_usedWarning").objectReferenceValue = warning.gameObject;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Button CreateButton(Transform parent, Transform main, string buttonName, string textKey, Rect rect)
        {
            GameObject buttonObject = Object.Instantiate(main.Find("CancelButton").gameObject, parent);
            buttonObject.name = buttonName;
            SetRect(buttonObject.transform, rect);
            ClearClick(buttonObject.transform);
            SetText(buttonObject.GetComponentInChildren<TMP_Text>(true), textKey);
            return buttonObject.GetComponent<Button>();
        }

        private static TMP_Text CreateText(Transform parent, Transform main, string textName, string textKey, Rect rect, TextAlignmentOptions alignment)
        {
            GameObject textObject = Object.Instantiate(main.Find("SoundText").gameObject, parent);
            textObject.name = textName;
            SetRect(textObject.transform, rect);
            TMP_Text text = textObject.GetComponent<TMP_Text>();
            text.alignment = alignment;
            SetText(text, textKey);
            return text;
        }

        // 글자 키가 없으면 실행 중에 코드가 채우는 글자이므로 번역 연결을 뗀다.
        private static void SetText(TMP_Text text, string textKey)
        {
            text.enableAutoSizing = true;
            text.fontSizeMin = 12f;
            text.fontSizeMax = Mathf.Max(36f, text.name == "Settings" ? 75f : 0f);
            text.textWrappingMode = TextWrappingModes.NoWrap;

            LocalizeStringEvent localize = text.GetComponent<LocalizeStringEvent>();
            if (textKey == null)
            {
                if (localize != null) Object.DestroyImmediate(localize);
                text.text = "-";
                return;
            }

            localize.StringReference = new LocalizedString(_table, _textIds[textKey]);
            text.text = GetKorean(textKey);
        }

        private static Button.ButtonClickedEvent ClearClick(Transform target)
        {
            Button button = target.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            return button.onClick;
        }

        // 창 크기에 대한 비율로 위치를 정한다.
        private static void SetRect(Transform target, Rect rect)
        {
            RectTransform rectTransform = (RectTransform)target;
            rectTransform.anchorMin = rect.min;
            rectTransform.anchorMax = rect.max;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }

        private static string GetKorean(string textKey)
        {
            for (int i = 0; i < TEXTS.GetLength(0); i++)
            {
                if (TEXTS[i, 0] == textKey) return TEXTS[i, 1];
            }

            return textKey;
        }

        private static void AddTexts(StringTableCollection collection)
        {
            _table = collection.SharedData.TableCollectionNameGuid;
            _textIds = new Dictionary<string, long>();

            for (int i = 0; i < TEXTS.GetLength(0); i++)
            {
                string textKey = TEXTS[i, 0];
                SharedTableData.SharedTableEntry entry = collection.SharedData.GetEntry(textKey) ?? collection.SharedData.AddKey(textKey);
                _textIds[textKey] = entry.Id;

                // 이미 있는 번역은 직접 고쳤을 수 있으므로 그대로 둔다.
                foreach (StringTable table in collection.StringTables)
                {
                    if (table.GetEntry(entry.Id) == null)
                    {
                        bool isKorean = table.LocaleIdentifier.Code.StartsWith("ko");
                        table.AddEntry(entry.Id, isKorean ? TEXTS[i, 1] : TEXTS[i, 2]);
                        EditorUtility.SetDirty(table);
                    }
                }
            }

            EditorUtility.SetDirty(collection.SharedData);
            AssetDatabase.SaveAssets();
        }

        private static void ShowMessage(string message)
        {
            EditorUtility.DisplayDialog(TITLE, message, "확인");
        }
    }
}