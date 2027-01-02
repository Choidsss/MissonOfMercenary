using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MIssionOfMercenary
{
    public class SceneLoader : MonoBehaviour
    {
        const string LOADING_SCENE_NAME = "LoadingScene";
        const float MIN_LOADING_TIME = 0.5f;

        static SceneLoader _current;

        public static void Load(string sceneName)
        {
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

            _current = new GameObject("Scene Loader").AddComponent<SceneLoader>();
            DontDestroyOnLoad(_current.gameObject);
            _current.StartCoroutine(_current.LoadRoutine(sceneName));
        }

        private IEnumerator LoadRoutine(string sceneName)
        {
            yield return SceneManager.LoadSceneAsync(LOADING_SCENE_NAME);

            yield return null;
            yield return new WaitForEndOfFrame();

            float startTime = Time.realtimeSinceStartup;
            AsyncOperation loading = SceneManager.LoadSceneAsync(sceneName);
            loading.allowSceneActivation = false;

            while (loading.progress < 0.9f || Time.realtimeSinceStartup - startTime < MIN_LOADING_TIME)
            {
                yield return null;
            }

            loading.allowSceneActivation = true;
            yield return loading;
            Destroy(gameObject);
        }
    }
}