using UnityEngine;
using UnityEngine.UI;

namespace NeonTactical
{
    /// <summary>
    /// Platformer health: a row of discrete segments (plus optional shield bar and value readout).
    /// Segments light up from the left; the colour steps from text → warn → danger as health drops.
    /// Built by NTPlatformerBuilder; works with any number of segment Images.
    /// </summary>
    public class NTSegmentBar : MonoBehaviour, INTThemed
    {
        [Header("Parts")]
        public Image[] segments;
        public Image shieldFill;
        public Text valueText;
        [Tooltip("Optional full-screen vignette shown while critical.")]
        public Image vignette;

        [Header("Values")]
        public float max = 100f;
        public float current = 84f;
        public float shield = 0f;
        public int digits = 3;

        [Header("Thresholds")]
        [Range(0f, 1f)] public float warnThreshold = 0.4f;
        [Range(0f, 1f)] public float criticalThreshold = 0.2f;
        public float blinkRate = 2.5f;
        public float chipDelay = 0.35f;
        [Tooltip("Seconds a lost segment stays lit in danger colour before going dark.")]
        public float chipHold = 0.25f;

        [Header("Colours (theme overrides)")]
        public Color normalColor = new Color32(0xe6, 0xf6, 0xff, 0xff);
        public Color warnColor = new Color32(0xff, 0xd2, 0x3f, 0xff);
        public Color criticalColor = new Color32(0xff, 0x2a, 0x6d, 0xff);
        public Color emptyColor = new Color32(0x16, 0x26, 0x33, 0xff);

        float[] chipTimers;
        float punch;

        public float Pct => max > 0f ? Mathf.Clamp01(current / max) : 0f;
        public bool IsCritical => Pct <= criticalThreshold;
        public bool IsWarn => Pct <= warnThreshold;
        public int LitSegments => segments == null ? 0 : Mathf.CeilToInt(Pct * segments.Length - 0.0001f);

        void Awake()
        {
            var p = GetComponentInParent<NTThemeProvider>();
            if (p != null && p.Theme != null) OnTheme(p.Theme);
            chipTimers = new float[segments != null ? segments.Length : 0];
            Refresh();
        }

        public void OnTheme(NTTheme t)
        {
            normalColor = t.text; warnColor = t.warn; criticalColor = t.danger;
            emptyColor = Color.Lerp(t.surface, t.muted, 0.25f);
            Refresh();
        }

        public void SetHealth(float value)
        {
            value = Mathf.Clamp(value, 0f, max);
            int before = LitSegments;
            if (value < current) punch = 1f;
            current = value;
            int after = LitSegments;
            if (chipTimers != null)
                for (int i = after; i < before && i < chipTimers.Length; i++) chipTimers[i] = chipDelay + chipHold;
            Refresh();
        }

        public void Damage(float amount)
        {
            float toShield = Mathf.Min(shield, amount);
            shield -= toShield;
            punch = 1f;
            SetHealth(current - (amount - toShield));
        }

        public void Heal(float amount) { SetHealth(current + amount); }
        public void SetShield(float value) { shield = Mathf.Max(0f, value); Refresh(); }

        void Update()
        {
            bool any = false;
            if (chipTimers != null)
                for (int i = 0; i < chipTimers.Length; i++)
                    if (chipTimers[i] > 0f) { chipTimers[i] -= Time.deltaTime; any = true; }
            if (any) Refresh();

            if (valueText)
            {
                var c = StateColor();
                if (IsCritical && current > 0f && !NTMotion.Reduced)
                    c.a = Mathf.Repeat(Time.unscaledTime * blinkRate, 1f) < 0.5f ? 1f : 0.25f;
                valueText.color = c;
            }
            if (punch > 0f)
            {
                punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 4f);
                if (valueText) valueText.transform.localScale = Vector3.one * (1f + (NTMotion.Reduced ? 0f : 0.08f * punch));
            }
            if (vignette)
            {
                float target = IsCritical && current > 0f ? (NTMotion.Reduced ? 0.25f : 0.16f + 0.2f * Mathf.Abs(Mathf.Sin(Time.time * 4f))) : 0f;
                var vc = vignette.color; vc.a = Mathf.MoveTowards(vc.a, target, Time.deltaTime * 1.5f); vignette.color = vc;
            }
        }

        Color StateColor() => IsCritical ? criticalColor : IsWarn ? warnColor : normalColor;

        void Refresh()
        {
            int lit = LitSegments;
            var on = StateColor();
            if (segments != null)
                for (int i = 0; i < segments.Length; i++)
                {
                    if (!segments[i]) continue;
                    bool chipping = chipTimers != null && i < chipTimers.Length && chipTimers[i] > 0f;
                    segments[i].color = i < lit ? on : chipping ? criticalColor : emptyColor;
                }
            if (shieldFill)
            {
                shieldFill.enabled = shield > 0f;
                shieldFill.fillAmount = Mathf.Clamp01(shield / max);
            }
            if (valueText) valueText.text = NTNumber.Ghost(Mathf.CeilToInt(current), digits, on);
        }
    }
}
