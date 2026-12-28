using System.Collections;
using MissionOfMercenary;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MIssionOfMercenary
{
    public class PlayerDeathSequence : MonoBehaviour
    {
        private PlayerHealth _health;

        private void OnEnable()
        {
            _health = GetComponent<PlayerHealth>();
            _health.Died += BeginDeath;
        }

        private void OnDisable()
        {
            _health.Died -= BeginDeath;
        }

        private void BeginDeath()
        {
            StartCoroutine(PlayDeath());
        }

        private IEnumerator PlayDeath()
        {
            PlayerLook look = GetComponent<PlayerLook>();
            Transform pivot = look.ViewPivot;
            GetComponent<WeaponManager>()?.Weapon?.TriggeredReleased();
            // *** Hide the player's first-person models before the death camera moves.
            foreach (Renderer model in GetComponentsInChildren<Renderer>(true))
            {
                model.forceRenderingOff = true;
            }
            look.enabled = false;
            DisableControl<PlayerMove>();
            DisableControl<PlayerWeaponController>();
            DisableControl<WeaponManager>();
            DisableControl<PlayerAimController>();
            DisableControl<PlayerAssasinEnemy>();
            DisableControl<WeaponPickup>();
            if (TryGetComponent(out Rigidbody body))
            {
                body.constraints = RigidbodyConstraints.FreezeAll;
            }
            var menu = FindFirstObjectByType<GameplaySettingsMenu>();
            if (menu != null)
            {
                menu.enabled = false;
            }

            // *** Draw the blackout above both gameplay cameras and the HUD.
            var overlay = new GameObject("Death Fade", typeof(RectTransform), typeof(Canvas));
            overlay.transform.SetParent(transform, false);
            Canvas canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            var cover = new GameObject("Black", typeof(RectTransform), typeof(Image));
            cover.transform.SetParent(overlay.transform, false);
            Image image = cover.GetComponent<Image>();
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = Vector2.zero;
            image.rectTransform.offsetMax = Vector2.zero;
            image.color = Color.clear;

            float pitch = Mathf.DeltaAngle(0f, pivot.localEulerAngles.x);
            float raisedPitch = Mathf.Max(-85f, pitch - 24f);
            yield return TiltView(pivot, pitch, raisedPitch, 0.25f, null);
            yield return TiltView(pivot, raisedPitch, 65f, 1.6f, image);
            image.color = Color.black;
            yield return new WaitForSecondsRealtime(0.25f);
            Time.timeScale = 1f;
            SceneManager.LoadSceneAsync(gameObject.scene.buildIndex);
        }

        private void DisableControl<T>() where T : Behaviour
        {
            if (TryGetComponent(out T control))
            {
                control.enabled = false;
            }
        }

        private IEnumerator TiltView(Transform pivot, float from, float to, float duration, Image fade)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                pivot.localRotation = Quaternion.Euler(Mathf.Lerp(from, to, progress), 0f, 0f);
                if (fade != null)
                {
                    fade.color = new Color(0f, 0f, 0f, progress);
                }
                yield return null;
            }
        }
    }
}
