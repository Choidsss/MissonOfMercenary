using UnityEngine;
using UnityEngine.UI;

namespace NeonTactical
{
    /// <summary>
    /// Combo multiplier with a drop timer. Hit() bumps the count and resets the timer; when the
    /// timer runs out the combo ends. Colour steps through tiers (text → warn → rare).
    /// </summary>
    public class NTCombo : MonoBehaviour, INTThemed
    {
        [Header("Parts")]
        public Text multiplierText;
        public Text label;
        [Tooltip("Image Type = Filled, Horizontal. Drains as the combo is about to drop.")]
        public Image timerFill;
        public CanvasGroup group;

        [Header("Values")]
        public int count;
        public float window = 3f;
        [Tooltip("Hits needed for each tier. Tier 0 is below the first value.")]
        public int[] tiers = { 5, 15 };
        public string[] tierLabels = { "COMBO", "COMBO", "OVERDRIVE" };
        public bool hideWhenZero = true;

        [Header("Colours (theme overrides)")]
        public Color[] tierColors = { new Color32(0xe6, 0xf6, 0xff, 0xff), new Color32(0xff, 0xd2, 0x3f, 0xff), new Color32(0xb2, 0x6b, 0xff, 0xff) };

        float remaining;
        float punch;

        public int Tier
        {
            get { int t = 0; if (tiers != null) foreach (var th in tiers) if (count >= th) t++; return Mathf.Min(t, tierColors.Length - 1); }
        }

        void Awake()
        {
            var p = GetComponentInParent<NTThemeProvider>();
            if (p != null && p.Theme != null) OnTheme(p.Theme);
            Refresh();
        }

        public void OnTheme(NTTheme t) { tierColors = new[] { t.text, t.warn, t.rare }; Refresh(); }

        public void Hit() { Hit(1); }

        public void Hit(int n)
        {
            count += n;
            remaining = window;
            punch = 1f;
            Refresh();
        }

        public void Drop() { count = 0; remaining = 0f; Refresh(); }

        void Update()
        {
            if (count > 0)
            {
                remaining -= Time.deltaTime;
                if (remaining <= 0f) Drop();
                else if (timerFill) timerFill.fillAmount = remaining / window;
            }
            if (punch > 0f)
            {
                punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 5f);
                if (multiplierText) multiplierText.transform.localScale = Vector3.one * (1f + (NTMotion.Reduced ? 0f : 0.2f * punch));
            }
            if (group)
            {
                float target = count > 0 || !hideWhenZero ? 1f : 0f;
                group.alpha = NTMotion.Reduced ? target : Mathf.MoveTowards(group.alpha, target, Time.deltaTime * 6f);
            }
        }

        void Refresh()
        {
            var c = tierColors[Mathf.Clamp(Tier, 0, tierColors.Length - 1)];
            if (multiplierText) { multiplierText.text = "x" + count; multiplierText.color = c; }
            if (label && tierLabels != null && tierLabels.Length > 0) { label.text = tierLabels[Mathf.Clamp(Tier, 0, tierLabels.Length - 1)]; label.color = c; }
            if (timerFill) { timerFill.color = c; timerFill.fillAmount = count > 0 ? remaining / window : 0f; }
        }
    }
}
