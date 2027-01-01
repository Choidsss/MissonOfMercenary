using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MIssionOfMercenary
{
    // 로딩 씬을 먼저 보여주고, 그동안 다음 씬을 불러온다.
    public class SceneLoader : MonoBehaviour
    {
        const string LOADING_SCENE_NAME = "LoadingScene";
        // 금방 불러오는 씬에서 로딩창이 깜빡이고 사라지지 않게 한다.
        const float MIN_LOADING_TIME = 0.5f;

        static SceneLoader _current;

        public static void Load(string sceneName)
        {
            // 버튼을 여러 번 눌러도 한 번만 불러온다.
            if (_current != null)
            {
                return;
            }

            if (!Application.CanStreamedLevelBeLoaded(LOADING_SCENE_NAME))
            {
                Debug.LogWarning($"{LOADING_SCENE_NAME}이 빌드 목록에 없어 로딩창 없이 이동합니다.");
                SceneManager.LoadScene(sceneName);
                return;
            }

            // 씬이 바뀌어도 코루틴이 끊기지 않게 한다.
            _current = new GameObject("Scene Loader").AddComponent<SceneLoader>();
            DontDestroyOnLoad(_current.gameObject);
            _current.StartCoroutine(_current.LoadRoutine(sceneName));
        }

        private IEnumerator LoadRoutine(string sceneName)
        {
            yield return SceneManager.LoadSceneAsync(LOADING_SCENE_NAME);

            // 로딩 화면이 실제로 그려진 다음에 무거운 씬을 불러온다.
            yield return null;
            yield return new WaitForEndOfFrame();

            float startTime = Time.realtimeSinceStartup;
            AsyncOperation loading = SceneManager.LoadSceneAsync(sceneName);
            loading.allowSceneActivation = false;

            // 씬 전환을 막아 둔 동안 진행도는 0.9에서 멈춘다.
            while (loading.progress < 0.9f || Time.realtimeSinceStartup - startTime < MIN_LOADING_TIME)
            {
                yield return null;
            }

            // 다음 씬으로 바뀌면 로딩 씬은 함께 사라진다.
            loading.allowSceneActivation = true;
            yield return loading;
            Destroy(gameObject);
        }
    }
}