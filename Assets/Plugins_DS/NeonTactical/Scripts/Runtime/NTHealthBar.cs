using UnityEngine;
using UnityEngine.UI;

namespace NeonTactical
{
    /// <summary>
    /// Segmented health bar with delayed "chip" drain, critical state and an
    /// optional overshield layer. Fill and chip Images should use Image Type = Filled (Horizontal).
    /// </summary>
    public class NTHealthBar : MonoBehaviour, INTThemed
    {
        [Header("Parts")]
        public Image fill;
        public Image chip;
        public Image overshield;
        public Text valueText;

        [Header("Values")]
        public float max = 100f;
        public float current = 84f;
        public float shield = 0f;
        public int digits = 3;

        [Header("Feel")]
        public float chipDelay = 0.45f;
        [Tooltip("Fraction of max per second the chip drains.")]
        public float chipSpeed = 0.6f;
        [Range(0f, 1f)] public float criticalThreshold = 0.25f;
        public float blinkRate = 2.5f;

        [Header("Colours (overridden by theme if a provider exists)")]
        public Color normalColor = new Color32(0xe6, 0xf6, 0xff, 0xff);
        public Color criticalColor = new Color32(0xff, 0x2a, 0x6d, 0xff);

        float chipValue;
        float delay;

        public bool IsCritical => current <= max * criticalThreshold;

        void Awake()
        {
            var p = GetComponentInParent<NTThemeProvider>();
            if (p != null && p.Theme != null)
            {
                normalColor = p.Theme.text;
                criticalColor = p.Theme.danger;
            }
            chipValue = current;
            Refresh();
        }

        public void OnTheme(NTTheme theme)
        {
            normalColor = theme.text;
            criticalColor = theme.danger;
            Refresh();
        }

        public void SetHealth(float value)
        {
            value = Mathf.Clamp(value, 0f, max);
            if (value < current) delay = chipDelay; else chipValue = value;
            current = value;
            Refresh();
        }

        public void Damage(float amount)
        {
            float toShield = Mathf.Min(shield, amount);
            shield -= toShield;
            SetHealth(current - (amount - toShield));
        }

        public void Heal(float amount) { SetHealth(current + amount); }

        public void SetShield(float value) { shield = Mathf.Max(0f, value); Refresh(); }

        void Update()
        {
            if (chipValue > current)
            {
                if (delay > 0f) delay -= Time.deltaTime;
                else chipValue = Mathf.MoveTowards(chipValue, current, chipSpeed * max * Time.deltaTime);
                if (chip) chip.fillAmount = chipValue / max;
            }

            if (valueText)
            {
                var c = IsCritical ? criticalColor : normalColor;
                if (IsCritical && current > 0f)
                    c.a = Mathf.Repeat(Time.unscaledTime * blinkRate, 1f) < 0.5f ? 1f : 0.2f;
                valueText.color = c;
            }
        }

        void Refresh()
        {
            float pct = max > 0f ? current / max : 0f;
            if (fill)
            {
                fill.fillAmount = pct;
                fill.color = IsCritical ? criticalColor : normalColor;
            }
            if (chip) chip.fillAmount = Mathf.Max(chipValue, current) / max;
            if (overshield)
            {
                overshield.enabled = shield > 0f;
                overshield.fillAmount = Mathf.Clamp01(shield / max);
            }
            if (valueText)
                valueText.text = NTNumber.Ghost(Mathf.CeilToInt(current), digits, IsCritical ? criticalColor : normalColor);
        }
    }
}
