using System.Collections;
using MissionOfMercenary;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MIssionOfMercenary
{
    // 마지막 대사가 끝나면 화면을 서서히 어둡게 하고 타이틀로 돌아간다.
    [RequireComponent(typeof(DialogueTrigger))]
    public class EndingSequence : MonoBehaviour
    {
        const string TITLE_SCENE_NAME = "Title";

        [SerializeField, Min(0f)] float _fadeDelay = 0.5f;
        [SerializeField, Min(0.1f)] float _fadeDuration = 2.5f;
        [SerializeField, Min(0f)] float _blackDuration = 1f;

        DialogueTrigger _dialogueTrigger;
        bool _isWaiting;
        bool _isEnding;

        private void Awake()
        {
            _dialogueTrigger = GetComponent<DialogueTrigger>();
        }

        private void OnEnable()
        {
            _dialogueTrigger.DialogueStarted += WaitForDialogue;
            if (_dialogueTrigger.Player != null)
            {
                _dialogueTrigger.Player.DialogueCompleted += BeginEnding;
                _dialogueTrigger.Player.DialogueStopped += CancelWaiting;
            }
        }

        private void OnDisable()
        {
            _dialogueTrigger.DialogueStarted -= WaitForDialogue;
            if (_dialogueTrigger.Player != null)
            {
                _dialogueTrigger.Player.DialogueCompleted -= BeginEnding;
                _dialogueTrigger.Player.DialogueStopped -= CancelWaiting;
            }
        }

        private void OnDestroy()
        {
            // 줄였던 음량을 타이틀에서 원래 설정으로 되돌린다.
            if (_isEnding)
            {
                AudioListener.volume = GameSettings.MasterVolume;
            }
        }

        private void WaitForDialogue()
        {
            _isWaiting = true;
        }

        // 대사가 중간에 끊긴 경우에는 엔딩으로 넘어가지 않는다.
        private void CancelWaiting()
        {
            _isWaiting = false;
        }

        private void BeginEnding()
        {
            if (!_isWaiting || _isEnding)
            {
                return;
            }

            _isWaiting = false;

            // 죽는 중이면 부활한 뒤 대사가 다시 재생되므로 그때 엔딩을 시작한다.
            GameObject player = _dialogueTrigger.Player.gameObject;
            if (player.TryGetComponent(out PlayerHealth health) && health.CurrentHealth <= 0)
            {
                return;
            }

            _isEnding = true;
            StopPlayer(player);
            StartCoroutine(EndingRoutine());
        }

        private void StopPlayer(GameObject player)
        {
            if (player.TryGetComponent(out WeaponManager weaponManager))
            {
                weaponManager.Weapon?.TriggeredReleased();
            }

            DisableControl(player.GetComponent<PlayerMove>());
            DisableControl(player.GetComponent<PlayerLook>());
            DisableControl(player.GetComponent<PlayerWeaponController>());
            // 암전 중에 설정창이 열려 시간이 멈추지 않게 한다.
            DisableControl(FindFirstObjectByType<GameplaySettingsMenu>());

            if (player.TryGetComponent(out Rigidbody body) && !body.isKinematic)
            {
                body.linearVelocity = new Vector3(0f, body.linearVelocity.y, 0f);
            }
        }

        private void DisableControl(Behaviour control)
        {
            if (control != null)
            {
                control.enabled = false;
            }
        }

        private IEnumerator EndingRoutine()
        {
            yield return new WaitForSecondsRealtime(_fadeDelay);

            Image cover = CreateCover();
            float startVolume = AudioListener.volume;
            float elapsed = 0f;

            while (elapsed < _fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.SmoothStep(0f, 1f, elapsed / _fadeDuration);
                cover.color = new Color(0f, 0f, 0f, progress);
                AudioListener.volume = Mathf.Lerp(startVolume, 0f, progress);
                yield return null;
            }

            yield return new WaitForSecondsRealtime(_blackDuration);

            // 엔딩을 본 뒤에는 마지막 지점이 아니라 처음부터 새로 시작한다.
            MissionCheckpointSave.Clear();
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(TITLE_SCENE_NAME);
        }

        private Image CreateCover()
        {
            // 트리거 오브젝트의 크기 값이 UI에 영향을 주지 않도록 부모 없이 만든다.
            GameObject canvasObject = new GameObject("Ending Fade", typeof(Canvas));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;

            GameObject coverObject = new GameObject("Black", typeof(RectTransform), typeof(Image));
            coverObject.transform.SetParent(canvasObject.transform, false);
            Image cover = coverObject.GetComponent<Image>();
            cover.rectTransform.anchorMin = Vector2.zero;
            cover.rectTransform.anchorMax = Vector2.one;
            cover.rectTransform.offsetMin = Vector2.zero;
            cover.rectTransform.offsetMax = Vector2.zero;
            cover.color = Color.clear;
            return cover;
        }
    }
}