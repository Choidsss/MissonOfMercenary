using System.Collections;
using MissionOfMercenary;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MIssionOfMercenary
{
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
            if (_isEnding)
            {
                AudioListener.volume = GameSettings.MasterVolume;
            }
        }

        private void WaitForDialogue()
        {
            _isWaiting = true;
        }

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

            MissionCheckpointSave.Clear();
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(TITLE_SCENE_NAME);
        }

        private Image CreateCover()
        {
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