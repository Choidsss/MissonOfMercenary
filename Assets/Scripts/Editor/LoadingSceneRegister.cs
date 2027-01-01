using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MIssionOfMercenary
{
    // 로딩 씬이 빌드 목록에 없으면 자동으로 추가하고 저장한다.
    public static class LoadingSceneRegister
    {
        const string LOADING_SCENE_PATH = "Assets/Scenes/LoadingScene/LoadingScene.unity";
        const string BUILD_SETTINGS_PATH = "ProjectSettings/EditorBuildSettings.asset";

        // 에디터가 준비를 마친 뒤에 실행한다.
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

            // 목록에는 있어도 파일로 저장되지 않았으면 커밋에 빠지므로 저장한다.
            if (!File.ReadAllText(BUILD_SETTINGS_PATH).Contains(LOADING_SCENE_PATH))
            {
                AssetDatabase.SaveAssets();
                Debug.Log("LoadingScene을 빌드 목록에 추가하고 저장했습니다.");
            }
        }
    }
}