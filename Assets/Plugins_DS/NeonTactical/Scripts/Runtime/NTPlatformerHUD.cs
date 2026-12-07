using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTactical
{
    /// <summary>
    /// Root of a platformer HUD (either layout). One place to wire your game to: health, shield,
    /// dash charges, energy, abilities, score, combo, collectibles, currency, boss, toasts,
    /// area banner, level timer and weapon readout. Every part is optional; unassigned parts are skipped.
    /// </summary>
    public class NTPlatformerHUD : MonoBehaviour
    {
        [Header("Health")]
        public NTSegmentBar health;
        public NTHearts hearts;
        [Tooltip("Show hearts instead of the segment bar. Both receive the same values.")]
        public bool useHearts;
        public GameObject segmentsRoot;
        public GameObject heartsRoot;
        public Image damageVignette;

        [Header("Movement & abilities")]
        public NTCharges dash;
        [Tooltip("Image Type = Filled, Horizontal.")]
        public Image energyFill;
        public float energy = 100f, energyMax = 100f, energyRegen = 12f;
        public NTCooldownSlot[] abilities;

        [Header("Progress")]
        public NTCounter score;
        public NTCombo combo;
        public NTCounter cores;
        public NTCounter credits;
        public Text timerText;
        public Text checkpointText;
        public NTBossBar boss;
        public NTToastQueue toasts;
        public NTAreaBanner banner;

        [Header("Weapon")]
        public Text weaponName;
        public Image weaponIcon;
        public Image weaponCharge;
        public Text weaponCount;
        public Image[] weaponSlotKeys;

        [Header("Timer")]
        public bool runTimer = true;
        public float elapsed;

        float vignette;

        void Awake() { ApplyHealthMode(); RefreshTimer(); }

        void OnValidate() { if (Application.isPlaying) ApplyHealthMode(); }

        public void ApplyHealthMode()
        {
            if (segmentsRoot) segmentsRoot.SetActive(!useHearts);
            if (heartsRoot) heartsRoot.SetActive(useHearts);
        }

        public void SetUseHearts(bool on) { useHearts = on; ApplyHealthMode(); SyncHearts(); }
        public void ToggleHearts() { SetUseHearts(!useHearts); }

        // ---------------------------------------------------------------- health
        public void Damage(float amount)
        {
            if (health) health.Damage(amount);
            SyncHearts();
            vignette = 1f;
        }
        public void Heal(float amount) { if (health) health.Heal(amount); SyncHearts(); }
        public void SetHealth(float value) { if (health) health.SetHealth(value); SyncHearts(); }
        public void SetShield(float value) { if (health) health.SetShield(value); }
        void SyncHearts() { if (hearts && health) hearts.SetHealth(health.current, health.max); }

        // ---------------------------------------------------------------- movement
        public bool Dash()
        {
            if (dash && !dash.Use()) return false;
            return true;
        }
        public void UseEnergy(float amount) { energy = Mathf.Clamp(energy - amount, 0f, energyMax); }
        public bool Ability(int index)
        {
            if (abilities == null || index < 0 || index >= abilities.Length || !abilities[index]) return false;
            return abilities[index].Trigger();
        }

        // ---------------------------------------------------------------- progress
        /// <summary>Register a hit: bumps the combo and adds points scaled by the combo tier.</summary>
        public void Hit(int basePoints)
        {
            if (combo) combo.Hit();
            int mult = combo ? 1 + combo.Tier : 1;
            if (score) score.Add(basePoints * mult);
        }
        public void AddScore(int points) { if (score) score.Add(points); }
        public void Collect(int n = 1) { if (cores) cores.Add(n); }
        public void AddCredits(int n) { if (credits) credits.Add(n); }
        public void Checkpoint(string name, int index, int total)
        {
            if (checkpointText) checkpointText.text = "CHECKPOINT " + index + "/" + total;
            if (toasts) toasts.Checkpoint(name);
        }
        public void EnterArea(string sector, string areaName) { if (banner) banner.Show(sector, areaName); }

        // ---------------------------------------------------------------- weapon
        public void SetWeapon(string name, Sprite icon, int slot)
        {
            if (weaponName) weaponName.text = name;
            if (weaponIcon && icon) weaponIcon.sprite = icon;
            if (weaponSlotKeys != null)
                for (int i = 0; i < weaponSlotKeys.Length; i++)
                    if (weaponSlotKeys[i]) { var t = weaponSlotKeys[i].GetComponentInChildren<Text>(true)?.GetComponent<NTThemeTarget>(); if (t) { t.role = i == slot ? NTRole.Text : NTRole.Muted; var p = GetComponentInParent<NTThemeProvider>(); if (p && p.Theme) t.ApplyFrom(p.Theme); } }
        }
        public void SetWeaponCharge(float pct) { if (weaponCharge) weaponCharge.fillAmount = Mathf.Clamp01(pct); }
        public void SetWeaponCount(int n, int digits = 3)
        {
            if (weaponCount) weaponCount.text = NTNumber.Ghost(n, digits, weaponCount.color);
        }

        // ---------------------------------------------------------------- timer
        public void ResetTimer() { elapsed = 0f; RefreshTimer(); }

        void Update()
        {
            if (runTimer) { elapsed += Time.deltaTime; RefreshTimer(); }
            if (energyFill)
            {
                energy = Mathf.Clamp(energy + energyRegen * Time.deltaTime, 0f, energyMax);
                energyFill.fillAmount = energyMax > 0f ? energy / energyMax : 0f;
            }
            if (damageVignette)
            {
                vignette = Mathf.MoveTowards(vignette, 0f, Time.deltaTime * 1.6f);
                bool critical = health && health.IsCritical && health.current > 0f;
                float target = critical ? (NTMotion.Reduced ? 0.22f : 0.14f + 0.2f * Mathf.Abs(Mathf.Sin(Time.time * 4f))) : 0f;
                var c = damageVignette.color; c.a = Mathf.Max(vignette * 0.5f, target); damageVignette.color = c;
            }
        }

        void RefreshTimer()
        {
            if (!timerText) return;
            int m = (int)(elapsed / 60f);
            float s = elapsed - m * 60f;
            var mutedHex = "#8fa6b6cc";
            timerText.text = NTNumber.Ghost(m, 2, timerText.color) + ":" + s.ToString("00", CultureInfo.InvariantCulture)
                + "<size=" + Mathf.RoundToInt(timerText.fontSize * 0.6f) + "><color=" + mutedHex + ">." + ((int)((s - (int)s) * 10)).ToString(CultureInfo.InvariantCulture) + "</color></size>";
        }
    }
}
