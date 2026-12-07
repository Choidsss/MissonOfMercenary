using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTactical
{
    /// <summary>
    /// Drives the platformer demo scene: auto loop plus on-screen buttons for every state,
    /// a layout switch (corners / bar), hearts switch and theme cycle.
    /// </summary>
    public class NTPlatformerDemo : MonoBehaviour
    {
        public NTPlatformerHUD[] layouts;
        public NTThemeProvider[] themeProviders;
        public NTTheme[] themes;
        public Text autoLabel, themeLabel, layoutLabel, heartsLabel;
        public string[] layoutNames = { "CORNERS", "BAR" };
        public bool autoPlay = true;

        int layout, themeIndex;
        bool hearts;

        public NTPlatformerHUD Hud => layouts != null && layouts.Length > 0 ? layouts[Mathf.Clamp(layout, 0, layouts.Length - 1)] : null;

        void OnEnable()
        {
            ApplyLayout();
            StartCoroutine(Loop());
            RefreshLabels();
        }

        // ------------------------------------------------------------ manual controls
        public void DoDamage() { Each(h => h.Damage(17f)); }
        public void DoHeal() { Each(h => { h.Heal(100f); h.SetShield(40f); }); }
        public void DoDash() { Each(h => { h.Dash(); h.UseEnergy(25f); }); }
        public void DoHit() { StartCoroutine(HitBurst(5)); }
        public void DoCollect() { Each(h => { h.Collect(); h.AddCredits(120); }); }
        public void DoBoss() { Each(h => { if (h.boss) { if (!h.boss.visible || h.boss.Dead) h.boss.Show("K-7 SENTINEL", 3); else h.boss.Damage(45f); } }); }
        public void DoCheckpoint() { Each(h => h.Checkpoint("Relay Station", 3, 5)); }
        public void DoArea() { Each(h => { h.EnterArea("SECTOR 03", "NEON DISTRICT"); if (h.toasts) h.toasts.Objective("Restore power to the lift"); }); }
        public void DoAbilities() { StartCoroutine(TriggerAbilities()); }
        public void DoUnlock() { Each(h => { if (h.toasts) h.toasts.Unlocked("Wall jump"); }); }
        public void ToggleAuto() { autoPlay = !autoPlay; RefreshLabels(); }
        public void NextLayout() { if (layouts == null || layouts.Length == 0) return; layout = (layout + 1) % layouts.Length; ApplyLayout(); RefreshLabels(); }
        public void ToggleHearts() { hearts = !hearts; Each(h => h.SetUseHearts(hearts)); RefreshLabels(); }
        public void NextTheme()
        {
            if (themes == null || themes.Length == 0) return;
            themeIndex = (themeIndex + 1) % themes.Length;
            if (themeProviders != null) foreach (var p in themeProviders) if (p) p.SetTheme(themes[themeIndex]);
            RefreshLabels();
        }

        void ApplyLayout()
        {
            if (layouts == null) return;
            for (int i = 0; i < layouts.Length; i++) if (layouts[i]) layouts[i].gameObject.SetActive(i == layout);
        }

        void Each(System.Action<NTPlatformerHUD> a) { if (layouts == null) return; foreach (var h in layouts) if (h) a(h); }

        void RefreshLabels()
        {
            if (autoLabel) autoLabel.text = autoPlay ? "AUTO: ON" : "AUTO: OFF";
            if (layoutLabel && layoutNames != null && layoutNames.Length > 0) layoutLabel.text = "LAYOUT: " + layoutNames[Mathf.Clamp(layout, 0, layoutNames.Length - 1)];
            if (heartsLabel) heartsLabel.text = hearts ? "HP: HEARTS" : "HP: BAR";
            if (themeLabel && themes != null && themes.Length > 0 && themes[themeIndex])
            { var n = themes[themeIndex].name.Replace("NT_", "").ToUpperInvariant(); themeLabel.text = "THEME: " + (n.Length > 6 ? n.Substring(0, 5) : n); }
        }

        IEnumerator HitBurst(int n)
        {
            for (int i = 0; i < n; i++) { Each(h => h.Hit(50)); yield return new WaitForSeconds(0.18f); }
        }

        IEnumerator TriggerAbilities()
        {
            for (int i = 0; i < 3; i++) { int k = i; Each(h => h.Ability(k)); yield return new WaitForSeconds(0.25f); }
        }

        // ------------------------------------------------------------ auto loop
        IEnumerator Loop()
        {
            yield return new WaitForSeconds(0.5f);
            if (autoPlay) DoArea();
            while (true)
            {
                while (!autoPlay) yield return null;
                yield return new WaitForSeconds(1.5f);
                if (autoPlay) yield return HitBurst(8);
                yield return new WaitForSeconds(0.6f);
                if (autoPlay) DoDash();
                yield return new WaitForSeconds(0.4f);
                if (autoPlay) DoCollect();
                yield return new WaitForSeconds(0.8f);
                if (autoPlay) DoBoss();
                yield return new WaitForSeconds(0.8f);
                for (int i = 0; i < 4 && autoPlay; i++) { DoDamage(); yield return new WaitForSeconds(0.8f); }
                if (autoPlay) yield return TriggerAbilities();
                if (autoPlay) DoBoss();
                yield return new WaitForSeconds(1.2f);
                if (autoPlay) DoCheckpoint();
                yield return new WaitForSeconds(1.2f);
                if (autoPlay) { DoHeal(); DoBoss(); }
                yield return new WaitForSeconds(1.5f);
                if (autoPlay) DoUnlock();
                yield return new WaitForSeconds(2f);
            }
        }
    }
}
