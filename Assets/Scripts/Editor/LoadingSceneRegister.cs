using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MIssionOfMercenary
{
    public static class LoadingSceneRegister
    {
        const string LOADING_SCENE_PATH = "Assets/Scenes/LoadingScene/LoadingScene.unity";
        const string BUILD_SETTINGS_PATH = "ProjectSettings/EditorBuildSettings.asset";

        [InitializeOnLoadMethod]
        private static void ScheduleRegister()
        {
            EditorApplication.delayCall += RegisterLoadingScene;
        }

        private static void RegisterLoadingScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(LOADING_SCENE_PATH))
            {
                return;
            }

            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(scene => scene.path == LOADING_SCENE_PATH))
            {
                scenes.Add(new EditorBuildSettingsScene(LOADING_SCENE_PATH, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }

            if (!File.ReadAllText(BUILD_SETTINGS_PATH).Contains(LOADING_SCENE_PATH))
            {
                AssetDatabase.SaveAssets();
                Debug.Log("LoadingScene을 빌드 목록에 추가하고 저장했습니다.");
            }
        }
    }
}