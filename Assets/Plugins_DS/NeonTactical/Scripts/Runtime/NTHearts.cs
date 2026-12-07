using UnityEngine;
using UnityEngine.UI;

namespace NeonTactical
{
    /// <summary>
    /// Lives-style health: a row of hearts, each worth <see cref="perHeart"/> points, with half units
    /// via a horizontally filled overlay. An alternative to NTSegmentBar for platformers.
    /// Each entry in <see cref="hearts"/> is the filled heart (Image Type = Filled, Horizontal) sitting
    /// on top of an empty heart; the empty one is just the same sprite in the muted colour.
    /// </summary>
    public class NTHearts : MonoBehaviour, INTThemed
    {
        [Header("Parts")]
        public Image[] hearts;
        [Tooltip("Optional extra-lives readout, e.g. 'x3'.")]
        public Text livesText;

        [Header("Values")]
        public float perHeart = 20f;
        public float current = 100f;
        public int lives = 3;
        [Tooltip("Round the fill of a partial heart to halves.")]
        public bool halves = true;

        [Header("Colours (theme overrides)")]
        public Color fullColor = new Color32(0xff, 0x2a, 0x6d, 0xff);
        public Color lowColor = new Color32(0xff, 0xd2, 0x3f, 0xff);

        float punch;
        int punchIndex = -1;

        public float Max => perHeart * (hearts != null ? hearts.Length : 0);
        public bool IsCritical => current <= perHeart;

        void Awake()
        {
            var p = GetComponentInParent<NTThemeProvider>();
            if (p != null && p.Theme != null) OnTheme(p.Theme);
            Refresh();
        }

        public void OnTheme(NTTheme t) { fullColor = t.danger; lowColor = t.warn; Refresh(); }

        public void SetHealth(float value)
        {
            value = Mathf.Clamp(value, 0f, Max);
            if (value < current) { punch = 1f; punchIndex = Mathf.Clamp(Mathf.CeilToInt(value / perHeart) - (value % perHeart == 0 ? 0 : 1), 0, hearts.Length - 1); }
            current = value;
            Refresh();
        }

        /// <summary>Mirror another health source (e.g. NTSegmentBar) with a different max.</summary>
        public void SetHealth(float value, float max) { SetHealth(max > 0f ? value / max * Max : 0f); }
        public void Damage(float amount) { SetHealth(current - amount); }
        public void Heal(float amount) { SetHealth(current + amount); }
        public void SetLives(int n) { lives = Mathf.Max(0, n); Refresh(); }

        void Update()
        {
            if (punch > 0f)
            {
                punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 4f);
                if (hearts != null && punchIndex >= 0 && punchIndex < hearts.Length && hearts[punchIndex])
                    hearts[punchIndex].transform.parent.localScale = Vector3.one * (1f + (NTMotion.Reduced ? 0f : 0.25f * punch));
            }
        }

        void Refresh()
        {
            if (hearts == null) return;
            bool low = IsCritical && current > 0f;
            for (int i = 0; i < hearts.Length; i++)
            {
                if (!hearts[i]) continue;
                float f = Mathf.Clamp01((current - i * perHeart) / perHeart);
                if (halves) f = Mathf.Round(f * 2f) / 2f;
                hearts[i].fillAmount = f;
                hearts[i].color = low ? lowColor : fullColor;
            }
            if (livesText) livesText.text = "x" + lives;
        }
    }
}
