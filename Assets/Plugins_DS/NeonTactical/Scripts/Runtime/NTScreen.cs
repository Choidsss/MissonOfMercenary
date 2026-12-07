using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTactical
{
    /// <summary>
    /// A full menu screen or modal. Shown and hidden by NTMenuController with a short
    /// fade + slide (unscaled time, so it works while paused). Hidden screens are deactivated
    /// so keyboard / gamepad navigation never reaches them.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    [AddComponentMenu("Neon Tactical/NT Screen")]
    public class NTScreen : MonoBehaviour
    {
        [Tooltip("Focused when the screen opens.")]
        public Selectable firstSelected;
        [Tooltip("Overlay screens keep the screen underneath visible (modals, pause over gameplay).")]
        public bool overlay;
        [Tooltip("Back / Esc closes this screen. Turn off for loading and end-of-mission screens.")]
        public bool allowBack = true;
        [Tooltip("Content that slides in. Defaults to this transform.")]
        public RectTransform slideTarget;
        public Vector2 slideFrom = new Vector2(0f, -14f);
        public float duration = 0.18f;
        public UnityEvent onShown = new UnityEvent();
        public UnityEvent onHidden = new UnityEvent();

        [System.NonSerialized] public GameObject lastSelected;

        CanvasGroup group;
        Vector2 basePos;
        bool hasBase;
        Coroutine anim;

        public bool IsVisible { get; private set; }

        CanvasGroup Group { get { if (group == null) group = GetComponent<CanvasGroup>(); return group; } }

        void CacheBase()
        {
            if (hasBase) return;
            if (slideTarget == null) slideTarget = (RectTransform)transform;
            basePos = slideTarget.anchoredPosition;
            hasBase = true;
        }

        public void Show(bool instant = false)
        {
            CacheBase();
            if (IsVisible && gameObject.activeInHierarchy && anim == null)
            {
                // Already on screen (e.g. uncovered by a closing modal): just hand back control.
                SetInteractable(true);
                return;
            }
            gameObject.SetActive(true);
            IsVisible = true;
            SetInteractable(true);
            transform.SetAsLastSibling();
            if (anim != null) StopCoroutine(anim);
            if (instant || NTMotion.Reduced || !isActiveAndEnabled) { Group.alpha = 1f; slideTarget.anchoredPosition = basePos; onShown.Invoke(); }
            else anim = StartCoroutine(Animate(0f, 1f, true));
        }

        public void Hide(bool instant = false)
        {
            CacheBase();
            IsVisible = false;
            SetInteractable(false);
            if (!gameObject.activeInHierarchy) return;
            if (anim != null) StopCoroutine(anim);
            if (instant || NTMotion.Reduced) Finish();
            else anim = StartCoroutine(Animate(Group.alpha, 0f, false));
        }

        public void SetInteractable(bool on)
        {
            Group.interactable = on;
            Group.blocksRaycasts = on;
        }

        public void Focus(GameObject preferred = null)
        {
            var es = EventSystem.current;
            if (es == null) return;
            var go = preferred != null && preferred.activeInHierarchy ? preferred : (firstSelected != null ? firstSelected.gameObject : null);
            es.SetSelectedGameObject(null);
            if (go != null) es.SetSelectedGameObject(go);
        }

        void Finish()
        {
            Group.alpha = 0f;
            slideTarget.anchoredPosition = basePos;
            gameObject.SetActive(false);
            onHidden.Invoke();
        }

        IEnumerator Animate(float from, float to, bool showing)
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / Mathf.Max(0.01f, duration);
                float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
                Group.alpha = Mathf.Lerp(from, to, e);
                slideTarget.anchoredPosition = showing ? Vector2.Lerp(basePos + slideFrom, basePos, e) : Vector2.Lerp(basePos, basePos + slideFrom * 0.5f, e);
                yield return null;
            }
            anim = null;
            if (showing) { Group.alpha = 1f; slideTarget.anchoredPosition = basePos; onShown.Invoke(); }
            else Finish();
        }
    }
}
