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
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MIssionOfMercenary
{
    // 타이틀의 도움말 버튼과 창, 에임 모드의 기본 키 안내를 만든다. 이미 만든 것은 건드리지 않는다.
    public static class HelpUIBuilder
    {
        const string TITLE = "Build Help UI";
        const string TITLE_SCENE_PATH = "Assets/Scenes/Title.unity";
        const string AIM_SCENE_PATH = "Assets/Scenes/AimModeScene.unity";
        const string ASKED_KEY = "HelpUIBuilder.Asked2";

        const string HELP_PANEL = "HelpPanel";
        const string KEY_GUIDE = "KeyGuideText";

        static readonly string[,] TEXTS =
        {
            { "help_title", "도움말", "Help" },
            {
                "help_body",
                "1. 로봇 적은 시야가 깁니다. 적이 확실하게 뒤를 돌았을 때만 다가가세요.\n\n2. 뛰고 있을 때는 암살이 되지 않습니다. 적의 뒤에서 확실하게 걷는 상태로 바꾼 뒤 암살 버튼을 연타하세요.\n\n3. 메인 게임에서 순찰 로봇을 상대할 때는 주변을 잘 찾아보세요. 보급품이 있습니다.",
                "1. Robot enemies can see far. Approach only when they have clearly turned their backs to you.\n\n2. You cannot assassinate while running. Behind the enemy, make sure you are walking, then press the assassinate button repeatedly.\n\n3. When facing patrol robots in the main game, search the area carefully. There are supplies to find."
            },
            {
                "aim_key_guide",
                "<align=center>기본 키 설정</align>\n" +
                "<pos=4%>이동<pos=25%>W A S D<pos=54%>재장전<pos=78%>R\n" +
                "<pos=4%>달리기<pos=25%>Shift<pos=54%>발사 방식<pos=78%>V\n" +
                "<pos=4%>발사<pos=25%>마우스 왼쪽<pos=54%>무기 줍기<pos=78%>E\n" +
                "<pos=4%>조준<pos=25%>마우스 오른쪽<pos=54%>탄약 보급<pos=78%>G\n" +
                "<pos=4%>무기 교체<pos=25%>1, 2, 3<pos=54%>암살<pos=78%>F\n" +
                "<pos=4%>설정<pos=25%>ESC",
                "<align=center>Default Keys</align>\n" +
                "<pos=4%>Move<pos=25%>W A S D<pos=54%>Reload<pos=78%>R\n" +
                "<pos=4%>Run<pos=25%>Shift<pos=54%>Fire Mode<pos=78%>V\n" +
                "<pos=4%>Fire<pos=25%>Mouse Left<pos=54%>Pick Up<pos=78%>E\n" +
                "<pos=4%>Aim<pos=25%>Mouse Right<pos=54%>Supply Ammo<pos=78%>G\n" +
                "<pos=4%>Weapons<pos=25%>1, 2, 3<pos=54%>Assassinate<pos=78%>F\n" +
                "<pos=4%>Settings<pos=25%>ESC"
            }
        };

        static Dictionary<string, long> _textIds;
        static TableReference _table;
        static TMP_FontAsset _font;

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

            if (HasText(TITLE_SCENE_PATH, $"m_Name: {HELP_PANEL}") && HasText(AIM_SCENE_PATH, $"m_Name: {KEY_GUIDE}")
                && HasText(TITLE_SCENE_PATH, $"m_MethodName: {nameof(TitleSceneManager.QuitGame)}"))
            {
                return;
            }

            SessionState.SetBool(ASKED_KEY, true);
            if (EditorUtility.DisplayDialog(TITLE, "타이틀의 도움말 창과 에임 모드의 기본 키 안내를 만들고 종료 버튼을 연결할까요?\n두 씬에 적용하고 저장합니다.", "만들기", "나중에"))
            {
                Build();
            }
        }

        private static bool HasText(string scenePath, string text)
        {
            return File.Exists(scenePath) && File.ReadAllText(scenePath).Contains(text);
        }

        [MenuItem("Tools/Build Help UI")]
        private static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                ShowMessage("플레이를 멈춘 뒤에 실행해 주세요.");
                return;
            }

            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection("UI");
            _font = FindFont();
            if (collection == null || _font == null)
            {
                ShowMessage("UI 번역 테이블이나 글꼴을 찾지 못해 바꾸지 않았습니다.");
                return;
            }

            // 편집 중인 씬은 먼저 저장해야 한다.
            foreach (string path in new[] { TITLE_SCENE_PATH, AIM_SCENE_PATH })
            {
                Scene scene = SceneManager.GetSceneByPath(path);
                if (!scene.isLoaded || !scene.isDirty) continue;

                if (!EditorSceneManager.SaveModifiedScenesIfUserWantsTo(new[] { scene }) || scene.isDirty)
                {
                    ShowMessage("씬에 저장하지 않은 내용이 있어 바꾸지 않았습니다.\n저장한 뒤 Tools > Build Help UI를 눌러 주세요.");
                    return;
                }
            }

            AddTexts(collection);
            string quitResult = EditScene(TITLE_SCENE_PATH, LinkQuitButton);
            string titleResult = EditScene(TITLE_SCENE_PATH, BuildHelp);
            string aimResult = EditScene(AIM_SCENE_PATH, BuildKeyGuide);
            ShowMessage($"종료 버튼: {quitResult}\n타이틀 도움말: {titleResult}\n에임 모드 키 안내: {aimResult}");
        }

        private static string EditScene(string path, Func<Scene, string> build)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            bool wasOpen = scene.isLoaded;
            if (!wasOpen)
            {
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            }

            // 문제가 있으면 이유를, 만들었으면 null을 돌려받는다.
            string problem = build(scene);
            bool isSaved = true;
            if (problem == null)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                isSaved = EditorSceneManager.SaveScene(scene);
            }

            if (!wasOpen)
            {
                EditorSceneManager.CloseScene(scene, true);
            }

            if (!isSaved) return "씬을 저장하지 못했습니다.";
            return problem ?? "적용했습니다.";
        }

        private static string LinkQuitButton(Scene scene)
        {
            Transform end = FindInScene(scene, "EndButton");
            Button button = end != null ? end.GetComponent<Button>() : null;
            TitleSceneManager manager = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (manager == null) manager = root.GetComponentInChildren<TitleSceneManager>(true);
            }

            if (button == null || manager == null) return "종료 버튼이나 TitleSceneManager를 찾지 못했습니다.";
            if (button.onClick.GetPersistentEventCount() > 0) return "이미 연결된 기능이 있어서 그대로 두었습니다.";

            UnityEventTools.AddPersistentListener(button.onClick, manager.QuitGame);
            return null;
        }

        private static string BuildHelp(Scene scene)
        {
            if (FindInScene(scene, HELP_PANEL) != null) return "이미 있어서 그대로 두었습니다.";

            Transform startPanel = FindInScene(scene, "StartPanel");
            if (startPanel == null) return "StartPanel을 찾지 못했습니다.";

            foreach (string path in new[]
            {
                "GameStartBG", "AimModeBG", "OptionBG", "EndBG", "SettingsPanel/BackGround/UndoButton",
                "SettingsPanel/BackGround/Settings", "SettingsPanel/BackGround/MouseSensitivity"
            })
            {
                if (startPanel.Find(path) == null) return $"{path}을 찾지 못했습니다.";
            }

            if (startPanel.Find("EndBG").GetComponentInChildren<Button>(true) == null) return "종료 버튼을 찾지 못했습니다.";

            GameObject helpPanel = CreateHelpPanel(startPanel);
            CreateHelpButton(startPanel, helpPanel);
            return null;
        }

        // 설정창을 복제한 뒤 제목과 Undo 버튼만 남기고 본문을 넣는다.
        private static GameObject CreateHelpPanel(Transform startPanel)
        {
            GameObject panel = Object.Instantiate(startPanel.Find("SettingsPanel").gameObject, startPanel);
            panel.name = HELP_PANEL;
            panel.SetActive(false);
            RemoveChildren(panel.transform, "BackGround");
            Transform background = panel.transform.Find("BackGround");
            RemoveChildren(background, "UndoButton", "Settings", "MouseSensitivity");

            // 뒤에 있는 메뉴 글자와 겹쳐 보이지 않도록 배경을 진하게 한다.
            background.GetComponent<Image>().color = new Color(0.03f, 0.05f, 0.08f, 0.96f);

            Transform title = background.Find("Settings");
            title.name = "HelpTitle";
            SetText(title.GetComponent<TMP_Text>(), "help_title");

            Transform body = background.Find("MouseSensitivity");
            body.name = "HelpBody";
            RectTransform bodyRect = (RectTransform)body;
            bodyRect.anchorMin = new Vector2(0.08f, 0.08f);
            bodyRect.anchorMax = new Vector2(0.92f, 0.78f);
            bodyRect.offsetMin = Vector2.zero;
            bodyRect.offsetMax = Vector2.zero;

            TMP_Text bodyText = body.GetComponent<TMP_Text>();
            bodyText.alignment = TextAlignmentOptions.TopLeft;
            bodyText.textWrappingMode = TextWrappingModes.Normal;
            bodyText.enableAutoSizing = true;
            bodyText.fontSizeMin = 18f;
            bodyText.fontSizeMax = 38f;
            SetText(bodyText, "help_body");

            UnityEventTools.AddBoolPersistentListener(ClearClick(background.Find("UndoButton").GetComponent<Button>()), panel.SetActive, false);
            return panel;
        }

        private static void CreateHelpButton(Transform startPanel, GameObject helpPanel)
        {
            Transform end = startPanel.Find("EndBG");
            GameObject help = Object.Instantiate(end.gameObject, startPanel);
            help.name = "HelpBG";
            // 설정창이 열렸을 때 이 버튼이 창 위로 올라오지 않게 한다.
            help.transform.SetSiblingIndex(end.GetSiblingIndex() + 1);

            Button button = help.GetComponentInChildren<Button>(true);
            button.name = "HelpButton";
            UnityEventTools.AddBoolPersistentListener(ClearClick(button), helpPanel.SetActive, true);
            SetText(button.GetComponentInChildren<TMP_Text>(true), "help_title");

            ArrangeButtons(startPanel);
        }

        // 종료 버튼 아래에 자리가 없어 첫 버튼은 그대로 두고 화면 안에 같은 간격으로 놓는다.
        private static void ArrangeButtons(Transform startPanel)
        {
            const float HEIGHT = 86f;
            const float LAST_Y = -484f;
            string[] names = { "GameStartBG", "AimModeBG", "OptionBG", "EndBG", "HelpBG" };
            float firstY = ((RectTransform)startPanel.Find(names[0])).anchoredPosition.y;

            for (int i = 0; i < names.Length; i++)
            {
                RectTransform rect = (RectTransform)startPanel.Find(names[i]);
                float y = Mathf.Lerp(firstY, LAST_Y, i / (names.Length - 1f));
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, Mathf.Min(rect.sizeDelta.y, HEIGHT));
            }
        }

        // 시작 표적의 자식으로 만들어 표적을 쏘면 함께 사라지게 한다.
        private static string BuildKeyGuide(Scene scene)
        {
            if (FindInScene(scene, KEY_GUIDE) != null) return "이미 있어서 그대로 두었습니다.";

            Transform startText = FindInScene(scene, "AttackToStartText");
            if (startText == null) return "AttackToStartText를 찾지 못했습니다.";

            GameObject guide = new GameObject(KEY_GUIDE, typeof(RectTransform));
            guide.layer = startText.gameObject.layer;
            guide.transform.SetParent(startText.parent, false);

            RectTransform rect = (RectTransform)guide.transform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -1f);
            rect.sizeDelta = new Vector2(0f, 20f);

            TextMeshProUGUI text = guide.AddComponent<TextMeshProUGUI>();
            text.alignment = TextAlignmentOptions.TopLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.fontSize = 2.3f;
            text.color = Color.white;
            text.raycastTarget = false;
            SetText(text, "aim_key_guide");
            return null;
        }

        // 선택한 언어의 글자가 나오도록 번역 테이블과 연결한다.
        private static void SetText(TMP_Text text, string textKey)
        {
            text.font = _font;
            LocalizeStringEvent localize = text.GetComponent<LocalizeStringEvent>();
            if (localize == null)
            {
                localize = text.gameObject.AddComponent<LocalizeStringEvent>();
                UnityAction<string> setText = (UnityAction<string>)Delegate.CreateDelegate(
                    typeof(UnityAction<string>), text, typeof(TMP_Text).GetProperty("text").GetSetMethod());
                UnityEventTools.AddPersistentListener(localize.OnUpdateString, setText);
            }

            localize.StringReference = new LocalizedString(_table, _textIds[textKey]);
            text.text = GetKorean(textKey);
        }

        private static Button.ButtonClickedEvent ClearClick(Button button)
        {
            button.onClick = new Button.ButtonClickedEvent();
            return button.onClick;
        }

        private static void RemoveChildren(Transform parent, params string[] keptNames)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.GetChild(i).gameObject;
                if (Array.IndexOf(keptNames, child.name) < 0)
                {
                    Object.DestroyImmediate(child);
                }
            }
        }

        private static Transform FindInScene(Scene scene, string objectName)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == objectName) return child;
                }
            }

            return null;
        }

        private static TMP_FontAsset FindFont()
        {
            foreach (string guid in AssetDatabase.FindAssets("Pretendard-Bold t:TMP_FontAsset"))
            {
                TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (font != null && font.name == "Pretendard-Bold SDF") return font;
            }

            return null;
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