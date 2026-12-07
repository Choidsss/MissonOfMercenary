using UnityEngine;
using UnityEngine.UI;

namespace NeonTactical
{
    /// <summary>
    /// A number that counts up or down with a punch and an optional floating "+n" ghost:
    /// score, currency, collectibles (n/m or a pip row).
    /// </summary>
    public class NTCounter : MonoBehaviour, INTThemed
    {
        [Header("Parts")]
        public Text valueText;
        [Tooltip("Optional: shows '+12' and floats up when Add() is called.")]
        public Text floatText;
        [Tooltip("Optional: one Image per collectible, lit up to the current value.")]
        public Image[] pips;

        [Header("Values")]
        public int value;
        [Tooltip("0 = no maximum. With a maximum the readout shows 'value/max'.")]
        public int max;
        [Tooltip("Fixed digit count with ghost zeros. 0 = plain number.")]
        public int digits;
        public string prefix = "";
        [Tooltip("Insert a thin space every three digits (score style).")]
        public bool groupThousands;
        [Tooltip("Seconds to roll the display towards the real value. 0 = instant.")]
        public float rollTime = 0.4f;

        [Header("Colours (theme overrides)")]
        public NTRole role = NTRole.Text;
        public Color color = new Color32(0xe6, 0xf6, 0xff, 0xff);
        public Color mutedColor = new Color32(0x5f, 0x7a, 0x8c, 0xff);
        public Color pipOffColor = new Color32(0x16, 0x26, 0x33, 0xff);

        float shown;
        float punch;
        float floatT;
        Vector2 floatBase;

        void Awake()
        {
            var p = GetComponentInParent<NTThemeProvider>();
            if (p != null && p.Theme != null) OnTheme(p.Theme);
            shown = value;
            if (floatText) { floatBase = floatText.rectTransform.anchoredPosition; floatText.enabled = false; }
            Refresh();
        }

        public void OnTheme(NTTheme t) { color = t.Get(role); mutedColor = t.muted; pipOffColor = Color.Lerp(t.surface, t.muted, 0.25f); Refresh(); }

        public void Set(int v) { value = max > 0 ? Mathf.Clamp(v, 0, max) : Mathf.Max(0, v); shown = value; Refresh(); }

        public void Add(int n)
        {
            int before = value;
            value = max > 0 ? Mathf.Clamp(value + n, 0, max) : Mathf.Max(0, value + n);
            if (value == before) return;
            punch = 1f;
            if (rollTime <= 0f) shown = value;
            if (floatText)
            {
                int d = value - before;
                floatText.text = (d > 0 ? "+" : "") + d;
                floatText.enabled = true;
                floatT = 1f;
            }
            Refresh();
        }

        void Update()
        {
            if (Mathf.Abs(shown - value) > 0.01f)
            {
                shown = rollTime <= 0f || NTMotion.Reduced ? value : Mathf.MoveTowards(shown, value, Mathf.Max(1f, Mathf.Abs(value - shown)) / rollTime * Time.deltaTime);
                Refresh();
            }
            if (punch > 0f)
            {
                punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 5f);
                if (valueText) valueText.transform.localScale = Vector3.one * (1f + (NTMotion.Reduced ? 0f : 0.12f * punch));
            }
            if (floatT > 0f && floatText)
            {
                floatT = Mathf.MoveTowards(floatT, 0f, Time.deltaTime / 0.9f);
                float e = 1f - floatT;
                floatText.rectTransform.anchoredPosition = floatBase + new Vector2(0f, NTMotion.Reduced ? 0f : 22f * e);
                var c = floatText.color; c.a = Mathf.Clamp01(floatT * 2f); floatText.color = c;
                if (floatT <= 0f) floatText.enabled = false;
            }
        }

        void Refresh()
        {
            int v = Mathf.RoundToInt(shown);
            if (valueText)
            {
                string s;
                if (digits > 0) s = NTNumber.Ghost(v, digits, color);
                else s = v.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (groupThousands && digits == 0) s = v.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(",", " ");
                if (max > 0) s += "<color=#" + ColorUtility.ToHtmlStringRGBA(mutedColor) + ">/" + max + "</color>";
                valueText.text = prefix + s;
                valueText.color = color;
            }
            if (pips != null)
                for (int i = 0; i < pips.Length; i++)
                    if (pips[i]) pips[i].color = i < value ? color : pipOffColor;
        }
    }
}
