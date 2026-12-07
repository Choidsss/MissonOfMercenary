using UnityEngine;
using UnityEngine.UI;

namespace NeonTactical
{
    /// <summary>
    /// Boss health with phases: the bar refills for each phase, phase pips show how many remain,
    /// and a white chip marks recent damage. Show()/Hide() fade the whole thing.
    /// </summary>
    public class NTBossBar : MonoBehaviour, INTThemed
    {
        [Header("Parts")]
        public Image fill;
        public Image chip;
        public Image[] phasePips;
        public Text nameText;
        public CanvasGroup group;

        [Header("Values")]
        public string bossName = "K-7 SENTINEL";
        public int phases = 3;
        public float phaseHealth = 100f;
        public float current = 100f;
        public bool visible = true;

        [Header("Feel")]
        public float chipDelay = 0.4f;
        public float chipSpeed = 0.8f;
        public float shake = 4f;

        [Header("Colours (theme overrides)")]
        public Color fillColor = new Color32(0xff, 0x2a, 0x6d, 0xff);
        public Color pipOffColor = new Color32(0x16, 0x26, 0x33, 0xff);

        int phase; // 0 = first phase
        float chipValue, delay, shakeT;
        Vector2 basePos;
        RectTransform rt;

        public int PhasesLeft => phases - phase;
        public bool Dead => phase >= phases;

        void Awake()
        {
            rt = transform as RectTransform;
            basePos = rt.anchoredPosition;
            var p = GetComponentInParent<NTThemeProvider>();
            if (p != null && p.Theme != null) OnTheme(p.Theme);
            chipValue = current;
            if (group) group.alpha = visible ? 1f : 0f;
            Refresh();
        }

        public void OnTheme(NTTheme t) { fillColor = t.danger; pipOffColor = Color.Lerp(t.surface, t.muted, 0.25f); Refresh(); }

        public void Show(string name, int phaseCount)
        {
            bossName = name; phases = Mathf.Max(1, phaseCount); phase = 0;
            current = chipValue = phaseHealth; visible = true;
            Refresh();
        }

        public void Show() { Show(bossName, phases); }
        public void Hide() { visible = false; }

        public void Damage(float amount)
        {
            if (Dead || !visible) return;
            delay = chipDelay; shakeT = 1f;
            current -= amount;
            while (current <= 0f && !Dead)
            {
                phase++;
                if (Dead) { current = 0f; break; }
                current += phaseHealth; chipValue = phaseHealth;
            }
            Refresh();
        }

        public void NextPhase() { Damage(current); }

        void Update()
        {
            if (chipValue > current)
            {
                if (delay > 0f) delay -= Time.deltaTime;
                else chipValue = Mathf.MoveTowards(chipValue, current, chipSpeed * phaseHealth * Time.deltaTime);
                if (chip) chip.fillAmount = chipValue / phaseHealth;
            }
            if (shakeT > 0f && rt)
            {
                shakeT = Mathf.MoveTowards(shakeT, 0f, Time.deltaTime * 4f);
                rt.anchoredPosition = basePos + (NTMotion.Reduced ? Vector2.zero : Random.insideUnitCircle * shake * shakeT);
            }
            if (group)
            {
                float target = visible && !Dead ? 1f : 0f;
                group.alpha = NTMotion.Reduced ? target : Mathf.MoveTowards(group.alpha, target, Time.deltaTime * 3f);
            }
        }

        void Refresh()
        {
            if (fill) { fill.fillAmount = Mathf.Clamp01(current / phaseHealth); fill.color = fillColor; }
            if (chip) chip.fillAmount = Mathf.Clamp01(Mathf.Max(chipValue, current) / phaseHealth);
            if (nameText) nameText.text = bossName;
            if (phasePips != null)
                for (int i = 0; i < phasePips.Length; i++)
                {
                    if (!phasePips[i]) continue;
                    phasePips[i].enabled = i < phases;
                    phasePips[i].color = i < PhasesLeft ? fillColor : pipOffColor;
                }
        }
    }
}
