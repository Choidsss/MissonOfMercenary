using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MIssionOfMercenary
{
    // 게임 중 안내 문구를 번역 테이블과 연결하고, 타이틀에 초기화 확인 창을 만든다. 여러 번 실행해도 결과가 같다.
    public static class PromptUIBuilder
    {
        const string TITLE = "Build Prompt UI";
        const string TITLE_SCENE_PATH = "Assets/Scenes/Title.unity";
        const string AIM_SCENE_PATH = "Assets/Scenes/AimModeScene.unity";
        const string ACTIONS_PATH = "Assets/InputAction/MOMInputAction.inputactions";
        const string ASKED_KEY = "PromptUIBuilder.Asked";
        const string CONFIRM_PANEL = "ResetConfirmPanel";

        static readonly string[,] TEXTS =
        {
            { "prompt_assassinate", "{0} 키를 눌러 적을 암살하세요", "Press {0} to assassinate the enemy" },
            { "prompt_swap_weapon", "{0} 키를 눌러 {1} 총기로 교체하세요", "Press {0} to swap to {1}" },
            { "prompt_supply_ammo", "{0} 키를 눌러 탄약을 보급하세요", "Press {0} to resupply ammo" },
            { "prompt_fire_single", "발사 방식: 단발", "Fire Mode: Single" },
            { "prompt_fire_auto", "발사 방식: 연발", "Fire Mode: Auto" },
            { "prompt_close_result", "ESC 키를 누르면 창이 닫힙니다", "Press ESC to close this panel" },
            { "prompt_skip", "ESC를 길게 눌러 건너뛰기", "Hold ESC to Skip" },
            { "reset_title", "초기화", "Reset" },
            { "reset_question", "정말 초기화하시겠습니까?\n저장된 진행 상황을 지우고 처음부터 시작합니다.", "Are you sure you want to reset?\nYour saved progress will be erased and the game will start over." },
            { "reset_confirm", "확인", "Confirm" }
        };

        static Dictionary<string, long> _textIds;
        static TableReference _table;
        static TMP_FontAsset _font;
        static InputActionAsset _actions;

        [InitializeOnLoadMethod]
        private static void ScheduleAsk()
        {
            EditorApplication.delayCall += AskOnce;
        }

        // 아직 적용하지 않았으면 에디터를 켠 동안 한 번만 물어본다.
        private static void AskOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(ASKED_KEY, false)
                || !File.Exists(TITLE_SCENE_PATH) || File.ReadAllText(TITLE_SCENE_PATH).Contains($"m_Name: {CONFIRM_PANEL}"))
            {
                return;
            }

            SessionState.SetBool(ASKED_KEY, true);
            if (EditorUtility.DisplayDialog(TITLE, "안내 문구 번역과 초기화 확인 창을 적용할까요?\n타이틀, 에임 모드, GamePlayUI 프리팹을 바꾸고 저장합니다.", "적용", "나중에"))
            {
                Build();
            }
        }

        [MenuItem("Tools/Build Prompt UI")]
        private static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                ShowMessage("플레이를 멈춘 뒤에 실행해 주세요.");
                return;
            }

            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection("UI");
            _actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ACTIONS_PATH);
            _font = LoadByName<TMP_FontAsset>("Pretendard-Bold SDF", "t:TMP_FontAsset");
            GameObject uiPrefab = LoadByName<GameObject>("GamePlayUI", "t:Prefab");
            if (collection == null || _actions == null || _font == null || uiPrefab == null)
            {
                ShowMessage("번역 테이블, 입력 설정, 글꼴, GamePlayUI 중 찾지 못한 것이 있어 바꾸지 않았습니다.");
                return;
            }

            // 프리팹이 바뀌면 열려 있는 씬에도 영향을 주므로 먼저 모두 저장한다.
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isDirty) continue;

                if (!EditorSceneManager.SaveModifiedScenesIfUserWantsTo(new[] { scene }) || scene.isDirty)
                {
                    ShowMessage("씬에 저장하지 않은 내용이 있어 바꾸지 않았습니다.\n저장한 뒤 Tools > Build Prompt UI를 눌러 주세요.");
                    return;
                }
            }

            AddTexts(collection);
            AddFallbackFont();
            string prefabResult = EditPrefab(AssetDatabase.GetAssetPath(uiPrefab));
            string aimResult = EditScene(AIM_SCENE_PATH, EditAimMode);
            string titleResult = EditScene(TITLE_SCENE_PATH, AddConfirmPanel);
            ShowMessage($"게임 안내 문구: {prefabResult}\n에임 모드: {aimResult}\n초기화 확인 창: {titleResult}");
        }

        private static string EditPrefab(string path)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                string problem = EditGamePlayUI(root);
                if (problem != null) return problem;

                PrefabUtility.SaveAsPrefabAsset(root, path, out bool isSaved);
                return isSaved ? "적용했습니다." : "저장하지 못했습니다.";
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static string EditGamePlayUI(GameObject root)
        {
            string[] names = { "ChargeAmmo", "EnableAssasinShowToPlayer", "WeaponNameText", "ShowCanPickupWeaponUI", "AttackTypeSingleMessage", "AttackTypeAutoMessage" };
            Dictionary<string, Transform> found = new Dictionary<string, Transform>();
            foreach (string objectName in names)
            {
                Transform target = Find(root.transform, objectName);
                if (target == null) return $"{objectName}을 찾지 못했습니다.";
                found[objectName] = target;
            }

            SetPrompt(found["ChargeAmmo"].GetComponent<TMP_Text>(), "prompt_supply_ammo", "Interaction");
            // 보급 상자 가까이에서만 켜지도록 처음에는 꺼 둔다.
            found["ChargeAmmo"].gameObject.SetActive(false);

            SetPrompt(found["EnableAssasinShowToPlayer"].GetComponent<TMP_Text>(), "prompt_assassinate", "Assasin");
            KeyPromptText swapPrompt = SetPrompt(found["WeaponNameText"].GetComponent<TMP_Text>(), "prompt_swap_weapon", "PickUp");
            SetText(found["AttackTypeSingleMessage"].GetComponent<TMP_Text>(), "prompt_fire_single");
            SetText(found["AttackTypeAutoMessage"].GetComponent<TMP_Text>(), "prompt_fire_auto");

            if (!root.TryGetComponent(out PickupWeaponUI pickupUI)) pickupUI = root.AddComponent<PickupWeaponUI>();
            SerializedObject serialized = new SerializedObject(pickupUI);
            serialized.FindProperty("_pickupPanel").objectReferenceValue = found["ShowCanPickupWeaponUI"].gameObject;
            serialized.FindProperty("_prompt").objectReferenceValue = swapPrompt;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return null;
        }

        // 에임 모드의 보급 상자는 씬에 따로 둔 문구를 사용한다.
        private static string EditAimMode(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (AmmoBoxInteraction ammoBox in root.GetComponentsInChildren<AmmoBoxInteraction>(true))
                {
                    TMP_Text prompt = new SerializedObject(ammoBox).FindProperty("_chargeAmmoPrompt").objectReferenceValue as TMP_Text;
                    if (prompt != null) SetPrompt(prompt, "prompt_supply_ammo", "Interaction");
                }

                if (root.name != "ResultPanel" && Find(root.transform, "ResultPanel") == null) continue;

                foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (text.text.Contains("Close This Panel")) SetText(text, "prompt_close_result");
                }
            }

            return null;
        }

        private static string AddConfirmPanel(Scene scene)
        {
            Transform startPanel = null;
            TitleSceneManager manager = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (startPanel == null) startPanel = Find(root.transform, "StartPanel");
                if (manager == null) manager = root.GetComponentInChildren<TitleSceneManager>(true);
            }

            if (startPanel == null || manager == null) return "StartPanel이나 TitleSceneManager를 찾지 못했습니다.";
            if (startPanel.Find(CONFIRM_PANEL) != null) return "이미 있어서 그대로 두었습니다.";

            foreach (string path in new[] { "Reset", "HelpPanel/BackGround/HelpTitle", "HelpPanel/BackGround/HelpBody", "HelpPanel/BackGround/UndoButton", "SettingsPanel/BackGround/CancelButton", "SettingsPanel/BackGround/ApplyButton" })
            {
                if (startPanel.Find(path) == null) return $"{path}을 찾지 못했습니다.";
            }

            // 도움말 창을 복제해 같은 디자인을 사용한다.
            GameObject panel = Object.Instantiate(startPanel.Find("HelpPanel").gameObject, startPanel);
            panel.name = CONFIRM_PANEL;
            panel.SetActive(false);
            RectTransform panelRect = (RectTransform)panel.transform;
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(760f, 420f);

            Transform background = panel.transform.Find("BackGround");
            Object.DestroyImmediate(background.Find("UndoButton").gameObject);

            Transform title = background.Find("HelpTitle");
            title.name = "ResetTitle";
            SetText(title.GetComponent<TMP_Text>(), "reset_title");

            Transform body = background.Find("HelpBody");
            body.name = "ResetQuestion";
            SetRect(body, 0.06f, 0.36f, 0.94f, 0.76f);
            TMP_Text bodyText = body.GetComponent<TMP_Text>();
            bodyText.alignment = TextAlignmentOptions.Center;
            bodyText.fontSizeMax = 32f;
            SetText(bodyText, "reset_question");

            Transform settings = startPanel.Find("SettingsPanel/BackGround");
            Button cancel = CloneButton(settings.Find("CancelButton"), background, "CancelButton", 0.14f);
            UnityEventTools.AddBoolPersistentListener(cancel.onClick, panel.SetActive, false);
            Button confirm = CloneButton(settings.Find("ApplyButton"), background, "ConfirmButton", 0.54f);
            SetText(confirm.GetComponentInChildren<TMP_Text>(true), "reset_confirm");
            UnityEventTools.AddPersistentListener(confirm.onClick, manager.RestartMission);

            // 초기화 버튼은 바로 초기화하지 않고 확인 창만 연다.
            Button reset = startPanel.Find("Reset").GetComponent<Button>();
            reset.onClick = new Button.ButtonClickedEvent();
            UnityEventTools.AddBoolPersistentListener(reset.onClick, panel.SetActive, true);
            EditorUtility.SetDirty(reset);
            return null;
        }

        private static Button CloneButton(Transform source, Transform parent, string buttonName, float left)
        {
            GameObject created = Object.Instantiate(source.gameObject, parent);
            created.name = buttonName;
            SetRect(created.transform, left, 0.1f, left + 0.32f, 0.27f);
            Button button = created.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            return button;
        }

        private static string EditScene(string path, Func<Scene, string> edit)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            bool wasOpen = scene.isLoaded;
            if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

            // 문제가 있으면 이유를, 적용했으면 null을 돌려받는다.
            string result = edit(scene);
            if (result == null)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                result = EditorSceneManager.SaveScene(scene) ? "적용했습니다." : "씬을 저장하지 못했습니다.";
            }

            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
            return result;
        }

        private static KeyPromptText SetPrompt(TMP_Text text, string textKey, string actionName)
        {
            if (!text.TryGetComponent(out KeyPromptText prompt)) prompt = text.gameObject.AddComponent<KeyPromptText>();
            SerializedObject serialized = new SerializedObject(prompt);
            serialized.FindProperty("_text").objectReferenceValue = text;
            serialized.FindProperty("_actions").objectReferenceValue = _actions;
            serialized.FindProperty("_textKey").stringValue = textKey;
            serialized.FindProperty("_actionName").stringValue = actionName;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            text.font = _font;
            text.fontSizeMax = 36f;
            text.text = GetKorean(textKey);
            EditorUtility.SetDirty(text);
            return prompt;
        }

        private static void SetText(TMP_Text text, string textKey)
        {
            text.font = _font;
            if (!text.TryGetComponent(out LocalizeStringEvent localize))
            {
                localize = text.gameObject.AddComponent<LocalizeStringEvent>();
                UnityAction<string> setText = (UnityAction<string>)Delegate.CreateDelegate(
                    typeof(UnityAction<string>), text, typeof(TMP_Text).GetProperty("text").GetSetMethod());
                UnityEventTools.AddPersistentListener(localize.OnUpdateString, setText);
            }

            localize.StringReference = new LocalizedString(_table, _textIds[textKey]);
            text.text = GetKorean(textKey);
            EditorUtility.SetDirty(text);
            EditorUtility.SetDirty(localize);
        }

        // 코드로 만드는 건너뛰기 문구처럼 기본 글꼴을 쓰는 글자도 한글이 나오게 한다.
        private static void AddFallbackFont()
        {
            SerializedObject settings = new SerializedObject(TMP_Settings.instance);
            SerializedProperty fonts = settings.FindProperty("m_fallbackFontAssets");
            for (int i = 0; i < fonts.arraySize; i++)
            {
                if (fonts.GetArrayElementAtIndex(i).objectReferenceValue == _font) return;
            }

            fonts.arraySize++;
            fonts.GetArrayElementAtIndex(fonts.arraySize - 1).objectReferenceValue = _font;
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(TMP_Settings.instance);
            AssetDatabase.SaveAssets();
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
                    if (table.GetEntry(entry.Id) != null) continue;

                    bool isKorean = table.LocaleIdentifier.Code.StartsWith("ko");
                    table.AddEntry(entry.Id, isKorean ? TEXTS[i, 1] : TEXTS[i, 2]);
                    EditorUtility.SetDirty(table);
                }
            }

            EditorUtility.SetDirty(collection.SharedData);
            AssetDatabase.SaveAssets();
        }

        private static string GetKorean(string textKey)
        {
            for (int i = 0; i < TEXTS.GetLength(0); i++)
            {
                if (TEXTS[i, 0] == textKey) return TEXTS[i, 1];
            }

            return textKey;
        }

        private static void SetRect(Transform target, float left, float bottom, float right, float top)
        {
            RectTransform rect = (RectTransform)target;
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Transform Find(Transform root, string objectName)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == objectName) return child;
            }

            return null;
        }

        private static T LoadByName<T>(string assetName, string filter) where T : Object
        {
            foreach (string guid in AssetDatabase.FindAssets($"{assetName} {filter}"))
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null && asset.name == assetName) return asset;
            }

            return null;
        }

        private static void ShowMessage(string message)
        {
            EditorUtility.DisplayDialog(TITLE, message, "확인");
        }
    }
}