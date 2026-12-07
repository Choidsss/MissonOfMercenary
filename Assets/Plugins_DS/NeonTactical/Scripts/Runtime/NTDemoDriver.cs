using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTactical
{
    /// <summary>
    /// Drives the demo HUD. Auto mode plays a loop of firing, hits, damage, low health,
    /// abilities, reload and heal. The public methods are wired to the on-screen control
    /// panel so every state can also be triggered by hand.
    /// </summary>
    public class NTDemoDriver : MonoBehaviour
    {
        public NTHealthBar health;
        public NTAmmoCounter ammo;
        public NTCooldownSlot[] abilities;
        public Image hitmarker;
        public Image damageVignette;
        public NTThemeProvider themeProvider;
        public NTTheme[] themes;
        public Text autoLabel;
        public Text themeLabel;
        [Tooltip("Play the demo loop automatically.")]
        public bool autoPlay = true;
        [Tooltip("Seconds between automatic theme swaps. 0 = never.")]
        public float themeCycle = 0f;

        float vignette;
        float hit;
        int themeIndex;

        void OnEnable()
        {
            StartCoroutine(Loop());
            if (themeCycle > 0f) StartCoroutine(ThemeLoop());
            RefreshLabels();
        }

        // ---------------------------------------------------------- manual controls
        public void DoDamage() { if (health) health.Damage(17f); vignette = 1f; }
        public void DoHeal() { if (health) health.Heal(100f); }
        public void DoShield() { if (health) health.SetShield(40f); }
        public void DoFire() { StartCoroutine(Burst(6)); }
        public void DoReload() { if (ammo) ammo.Reload(); }
        public void DoAbilities() { StartCoroutine(TriggerAbilities()); }
        public void ToggleAuto() { autoPlay = !autoPlay; RefreshLabels(); }

        public void NextTheme()
        {
            if (!themeProvider || themes == null || themes.Length == 0) return;
            themeIndex = (themeIndex + 1) % themes.Length;
            themeProvider.SetTheme(themes[themeIndex]);
            RefreshLabels();
        }

        void RefreshLabels()
        {
            if (autoLabel) autoLabel.text = autoPlay ? "AUTO: ON" : "AUTO: OFF";
            if (themeLabel && themes != null && themes.Length > 0 && themes[themeIndex])
                { var n = themes[themeIndex].name.Replace("NT_", "").ToUpperInvariant(); themeLabel.text = "THEME: " + (n.Length > 6 ? n.Substring(0, 5) : n); }
        }

        IEnumerator Burst(int shots)
        {
            var wait = new WaitForSeconds(0.1f);
            for (int i = 0; i < shots; i++)
            {
                if (ammo && ammo.Fire() && Random.value < 0.4f) hit = 1f;
                yield return wait;
            }
        }

        IEnumerator TriggerAbilities()
        {
            if (abilities == null) yield break;
            foreach (var a in abilities) { if (a) a.Trigger(); yield return new WaitForSeconds(0.25f); }
        }

        // ---------------------------------------------------------- auto loop
        IEnumerator Loop()
        {
            var wait = new WaitForSeconds(0.11f);
            while (true)
            {
                while (!autoPlay) yield return null;
                while (autoPlay && ammo && ammo.current > 0)
                {
                    if (ammo.Fire() && Random.value < 0.35f) hit = 1f;
                    yield return wait;
                }
                yield return new WaitForSeconds(1.2f);
                for (int i = 0; i < 4 && autoPlay; i++)
                {
                    DoDamage();
                    yield return new WaitForSeconds(0.9f);
                }
                if (autoPlay) yield return TriggerAbilities();
                if (autoPlay) DoReload();
                yield return new WaitForSeconds(2.6f);
                if (autoPlay) { DoHeal(); DoShield(); }
                yield return new WaitForSeconds(2f);
            }
        }

        IEnumerator ThemeLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(themeCycle);
                NextTheme();
            }
        }

        void Update()
        {
            if (damageVignette)
            {
                bool critical = health && health.IsCritical;
                float target = critical ? 0.18f + 0.22f * Mathf.Abs(Mathf.Sin(Time.time * 5f)) : 0f;
                vignette = Mathf.MoveTowards(vignette, 0f, Time.deltaTime * 1.6f);
                var c = damageVignette.color;
                c.a = Mathf.Max(vignette * 0.55f, target);
                damageVignette.color = c;
            }
            if (hitmarker)
            {
                hit = Mathf.MoveTowards(hit, 0f, Time.deltaTime * 5f);
                var c = hitmarker.color;
                c.a = hit;
                hitmarker.color = c;
            }
        }
    }
}
