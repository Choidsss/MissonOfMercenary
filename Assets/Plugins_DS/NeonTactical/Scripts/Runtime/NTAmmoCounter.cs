using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTactical
{
    /// <summary>
    /// Ammo readout with ghost digits, low / empty states, a magazine bar and a
    /// radial reload ring. magFill and reloadRing should use Image Type = Filled.
    /// </summary>
    public class NTAmmoCounter : MonoBehaviour, INTThemed
    {
        [Header("Parts")]
        public Text ammoText;
        public Text reserveText;
        public Image magFill;
        public Image reloadRing;
        public GameObject crosshair;
        public GameObject emptyPrompt;

        [Header("Values")]
        public int magSize = 30;
        public int current = 24;
        public int reserve = 180;
        public float reloadTime = 2f;
        [Range(0f, 1f)] public float lowThreshold = 0.3f;

        [Header("Colours (overridden by theme if a provider exists)")]
        public Color normalColor = new Color32(0xe6, 0xf6, 0xff, 0xff);
        public Color lowColor = new Color32(0xff, 0xd2, 0x3f, 0xff);
        public Color emptyColor = new Color32(0xff, 0x2a, 0x6d, 0xff);

        public bool IsReloading { get; private set; }

        void Awake()
        {
            var p = GetComponentInParent<NTThemeProvider>();
            if (p != null && p.Theme != null)
            {
                normalColor = p.Theme.text;
                lowColor = p.Theme.warn;
                emptyColor = p.Theme.danger;
            }
            if (reloadRing) reloadRing.gameObject.SetActive(false);
            Refresh();
        }

        public void OnTheme(NTTheme theme)
        {
            normalColor = theme.text;
            lowColor = theme.warn;
            emptyColor = theme.danger;
            if (magFill) magFill.color = theme.accent;
            Refresh();
        }

        public bool Fire()
        {
            if (IsReloading || current <= 0) return false;
            current--;
            Refresh();
            return true;
        }

        public void Reload()
        {
            if (!IsReloading && current < magSize && reserve > 0) StartCoroutine(ReloadRoutine());
        }

        IEnumerator ReloadRoutine()
        {
            IsReloading = true;
            if (crosshair) crosshair.SetActive(false);
            if (emptyPrompt) emptyPrompt.SetActive(false);
            if (reloadRing) reloadRing.gameObject.SetActive(true);
            float t = 0f;
            while (t < reloadTime)
            {
                t += Time.deltaTime;
                if (reloadRing) reloadRing.fillAmount = t / reloadTime;
                if (magFill) magFill.fillAmount = Mathf.Lerp((float)current / magSize, 1f, t / reloadTime);
                yield return null;
            }
            int take = Mathf.Min(magSize - current, reserve);
            current += take;
            reserve -= take;
            if (reloadRing) reloadRing.gameObject.SetActive(false);
            if (crosshair) crosshair.SetActive(true);
            IsReloading = false;
            Refresh();
        }

        void Update()
        {
            if (current == 0 && !IsReloading && ammoText)
            {
                var c = emptyColor;
                c.a = Mathf.Repeat(Time.unscaledTime * 2.5f, 1f) < 0.5f ? 1f : 0.2f;
                ammoText.color = c;
            }
        }

        void Refresh()
        {
            Color c = current == 0 ? emptyColor : (current <= magSize * lowThreshold ? lowColor : normalColor);
            if (ammoText)
            {
                ammoText.color = c;
                ammoText.text = NTNumber.Ghost(current, 2, c);
            }
            if (reserveText) reserveText.text = "/" + reserve;
            if (magFill)
            {
                magFill.fillAmount = (float)current / magSize;
                if (current <= magSize * lowThreshold) magFill.color = c;
            }
            if (emptyPrompt) emptyPrompt.SetActive(current == 0 && !IsReloading);
        }
    }
}
