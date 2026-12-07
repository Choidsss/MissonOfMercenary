using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTactical
{
    /// <summary>
    /// Ability slot: ready / cooldown (radial sweep + countdown) / ready flash.
    /// cooldownMask should use Image Type = Filled, Radial 360, origin Top, clockwise off.
    /// </summary>
    public class NTCooldownSlot : MonoBehaviour
    {
        public Image icon;
        public Image frame;
        public Image cooldownMask;
        public Text timerText;

        public float cooldown = 8f;
        public Color readyIconColor = new Color32(0xdf, 0xf6, 0xff, 0xff);
        public Color coolingIconColor = new Color32(0x4f, 0x6a, 0x7c, 0xff);

        float remaining;
        float flash;

        public bool IsReady => remaining <= 0f;

        void Awake() { Refresh(); }

        public bool Trigger()
        {
            if (!IsReady) return false;
            remaining = cooldown;
            Refresh();
            return true;
        }

        public void Trigger(float seconds)
        {
            cooldown = seconds;
            remaining = 0f;
            Trigger();
        }

        void Update()
        {
            if (remaining > 0f)
            {
                remaining -= Time.deltaTime;
                if (remaining <= 0f) { remaining = 0f; flash = 1f; }
                Refresh();
            }
            if (flash > 0f)
            {
                flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 3f);
                transform.localScale = Vector3.one * (1f + 0.12f * flash);
            }
        }

        void Refresh()
        {
            bool cooling = remaining > 0f;
            if (cooldownMask)
            {
                cooldownMask.enabled = cooling;
                cooldownMask.fillAmount = cooldown > 0f ? remaining / cooldown : 0f;
            }
            if (timerText)
            {
                timerText.enabled = cooling;
                timerText.text = remaining >= 10f ? Mathf.CeilToInt(remaining).ToString(CultureInfo.InvariantCulture) : remaining.ToString("0.0", CultureInfo.InvariantCulture);
            }
            if (icon) icon.color = cooling ? coolingIconColor : readyIconColor;
        }
    }
}
