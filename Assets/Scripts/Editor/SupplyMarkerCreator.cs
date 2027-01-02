using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MIssionOfMercenary
{
    // 무기가 모인 곳과 탄약 보급 상자마다 SupplyMarker를 하나씩 만든다. 이미 있는 씬은 건드리지 않는다.
    public static class SupplyMarkerCreator
    {
        const string TITLE = "Create Supply Markers";
        const string SPRITE_PATH = "Assets/Plugins_DS/NeonTactical/Sprites/";
        const string WEAPON_ICON = "Icons/Color/assault_rifle";
        const string AMMO_ICON = "Icons/Color/ammo_heavy";
        const string WEAPON_MARKER = "WeaponMarker";
        const string AMMO_MARKER = "AmmoMarker";
        const string ASKED_KEY = "SupplyMarkerCreator.Asked";

        // 이 거리 안에 있는 무기는 한 묶음으로 보고 아이콘을 하나만 띄운다.
        const float GROUP_DISTANCE = 8f;
        const float ICON_HEIGHT = 1.6f;

        static readonly string[] SCENE_PATHS = { "Assets/Scenes/MissionOfMercnary.unity", "Assets/Scenes/AimModeScene.unity" };

        [InitializeOnLoadMethod]
        private static void ScheduleAsk()
        {
            EditorApplication.delayCall += AskOnce;
        }

        // 아직 만들지 않았으면 에디터를 켠 동안 한 번만 물어본다.
        private static void AskOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(ASKED_KEY, false)) return;

            bool isMissing = false;
            foreach (string path in SCENE_PATHS)
            {
                isMissing |= File.Exists(path) && !File.ReadAllText(path).Contains($"m_Name: {AMMO_MARKER}");
            }

            if (!isMissing) return;

            SessionState.SetBool(ASKED_KEY, true);
            if (EditorUtility.DisplayDialog(TITLE, "무기와 탄약 보급 위치에 아이콘을 만들까요?\n메인 게임과 에임 모드 씬에 적용하고 저장합니다.", "만들기", "나중에"))
            {
                Create();
            }
        }

        [MenuItem("Tools/Create Supply Markers")]
        private static void Create()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                ShowMessage("플레이를 멈춘 뒤에 실행해 주세요.");
                return;
            }

            foreach (string spriteName in new[] { WEAPON_ICON, AMMO_ICON, "UI/slot_bg", "UI/slot_frame" })
            {
                if (LoadSprite(spriteName) == null)
                {
                    ShowMessage($"{spriteName} 이미지를 찾지 못해 만들지 않았습니다.");
                    return;
                }
            }

            foreach (string path in SCENE_PATHS)
            {
                Scene scene = SceneManager.GetSceneByPath(path);
                if (!scene.isLoaded || !scene.isDirty) continue;

                if (!EditorSceneManager.SaveModifiedScenesIfUserWantsTo(new[] { scene }) || scene.isDirty)
                {
                    ShowMessage("씬에 저장하지 않은 내용이 있어 만들지 않았습니다.\n저장한 뒤 Tools > Create Supply Markers를 눌러 주세요.");
                    return;
                }
            }

            string message = "";
            foreach (string path in SCENE_PATHS)
            {
                message += $"{Path.GetFileNameWithoutExtension(path)}: {CreateInScene(path)}\n";
            }

            ShowMessage(message);
        }

        private static string CreateInScene(string path)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            bool wasOpen = scene.isLoaded;
            if (!wasOpen)
            {
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            }

            string result = AddMarkers(scene, out bool isChanged);
            if (isChanged)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) result = "씬을 저장하지 못했습니다.";
            }

            if (!wasOpen)
            {
                EditorSceneManager.CloseScene(scene, true);
            }

            return result;
        }

        private static string AddMarkers(Scene scene, out bool isChanged)
        {
            isChanged = false;
            if (FindAll<SupplyMarker>(scene).Count > 0) return "이미 있어서 그대로 두었습니다.";

            List<Bounds> groups = new List<Bounds>();
            foreach (DroppedWeapons weapon in FindAll<DroppedWeapons>(scene))
            {
                // 플레이어가 들고 있는 무기는 제외한다.
                if (weapon.GetComponentInParent<MissionOfMercenary.PlayerMove>(true) == null)
                {
                    AddToGroup(groups, weapon.transform.position);
                }
            }

            foreach (Bounds group in groups)
            {
                CreateMarker(scene, WEAPON_MARKER, WEAPON_ICON, group.center, group.extents.magnitude + 3f);
            }

            List<AmmoBoxInteraction> ammoBoxes = FindAll<AmmoBoxInteraction>(scene);
            foreach (AmmoBoxInteraction ammoBox in ammoBoxes)
            {
                CreateMarker(scene, AMMO_MARKER, AMMO_ICON, ammoBox.transform.position, 4f);
            }

            isChanged = groups.Count + ammoBoxes.Count > 0;
            return $"무기 {groups.Count}곳, 탄약 {ammoBoxes.Count}곳";
        }

        private static void AddToGroup(List<Bounds> groups, Vector3 position)
        {
            for (int i = 0; i < groups.Count; i++)
            {
                Bounds group = groups[i];
                if (group.SqrDistance(position) <= GROUP_DISTANCE * GROUP_DISTANCE)
                {
                    group.Encapsulate(position);
                    groups[i] = group;
                    return;
                }
            }

            groups.Add(new Bounds(position, Vector3.zero));
        }

        private static void CreateMarker(Scene scene, string markerName, string iconName, Vector3 position, float radius)
        {
            GameObject marker = new GameObject(markerName);
            SceneManager.MoveGameObjectToScene(marker, scene);
            marker.transform.position = position;

            Transform icon = new GameObject("Icon").transform;
            icon.SetParent(marker.transform, false);
            icon.localPosition = Vector3.up * ICON_HEIGHT;

            // 밝은 곳에서도 보이도록 어두운 판 위에 아이콘을 놓는다.
            SpriteRenderer[] renderers =
            {
                CreateRenderer(icon, "Plate", "UI/slot_bg", new Color(1f, 1f, 1f, 0.85f), 1f, 0),
                CreateRenderer(icon, "Frame", "UI/slot_frame", new Color(0.1765f, 0.8863f, 0.902f), 1f, 1),
                CreateRenderer(icon, "Picture", iconName, Color.white, 0.8f, 2)
            };

            SerializedObject serialized = new SerializedObject(marker.AddComponent<SupplyMarker>());
            serialized.FindProperty("_areaRadius").floatValue = radius;
            SerializedProperty list = serialized.FindProperty("_renderers");
            list.arraySize = renderers.Length;
            for (int i = 0; i < renderers.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SpriteRenderer CreateRenderer(Transform parent, string objectName, string spriteName, Color color, float size, int order)
        {
            GameObject created = new GameObject(objectName);
            created.transform.SetParent(parent, false);
            SpriteRenderer renderer = created.AddComponent<SpriteRenderer>();
            renderer.sprite = LoadSprite(spriteName);
            renderer.color = color;
            renderer.sortingOrder = order;
            // 그림의 원래 크기와 상관없이 가로를 1로 맞춘다.
            created.transform.localScale = Vector3.one * (size / renderer.sprite.bounds.size.x);
            return renderer;
        }

        private static List<T> FindAll<T>(Scene scene) where T : Component
        {
            List<T> found = new List<T>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                found.AddRange(root.GetComponentsInChildren<T>());
            }

            return found;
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