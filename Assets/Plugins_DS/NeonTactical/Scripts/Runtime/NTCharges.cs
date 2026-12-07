using UnityEngine;
using UnityEngine.UI;

namespace NeonTactical
{
    /// <summary>
    /// Charge-based resource (dash, double jump, shots): a row of pips plus a recharge bar
    /// for the next charge. Use() spends one; charges refill one at a time.
    /// </summary>
    public class NTCharges : MonoBehaviour, INTThemed
    {
        [Header("Parts")]
        public Image[] pips;
        [Tooltip("Image Type = Filled, Horizontal. Shows progress towards the next charge.")]
        public Image rechargeFill;

        [Header("Values")]
        public int charges = 3;
        public float rechargeTime = 2.5f;
        [Tooltip("Pause recharging while this is true (e.g. mid-air).")]
        public bool paused;

        [Header("Colours (theme overrides)")]
        public NTRole role = NTRole.Positive;
        public Color onColor = new Color32(0x7c, 0xff, 0x6b, 0xff);
        public Color offColor = new Color32(0x16, 0x26, 0x33, 0xff);

        float progress;
        float flash;

        public int Max => pips != null ? pips.Length : 0;
        public bool CanUse => charges > 0;

        void Awake()
        {
            var p = GetComponentInParent<NTThemeProvider>();
            if (p != null && p.Theme != null) OnTheme(p.Theme);
            charges = Mathf.Clamp(charges, 0, Max);
            Refresh();
        }

        public void OnTheme(NTTheme t) { onColor = t.Get(role); offColor = Color.Lerp(t.surface, t.muted, 0.25f); Refresh(); }

        public bool Use()
        {
            if (!CanUse) return false;
            charges--;
            Refresh();
            return true;
        }

        public void Refill() { charges = Max; progress = 0f; flash = 1f; Refresh(); }

        void Update()
        {
            if (charges < Max && !paused)
            {
                progress += Time.deltaTime / Mathf.Max(0.01f, rechargeTime);
                if (progress >= 1f) { progress = 0f; charges++; flash = 1f; Refresh(); }
                if (rechargeFill) rechargeFill.fillAmount = progress;
            }
            else if (rechargeFill) rechargeFill.fillAmount = charges < Max ? progress : 1f;

            if (flash > 0f)
            {
                flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 3f);
                if (!NTMotion.Reduced && pips != null && charges > 0 && pips[charges - 1])
                    pips[charges - 1].transform.localScale = Vector3.one * (1f + 0.25f * flash);
            }
        }

        void Refresh()
        {
            if (pips == null) return;
            for (int i = 0; i < pips.Length; i++)
                if (pips[i]) pips[i].color = i < charges ? onColor : offColor;
            if (rechargeFill) { rechargeFill.color = onColor; rechargeFill.fillAmount = charges < Max ? progress : 1f; }
        }
    }
}
