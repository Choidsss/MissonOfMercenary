using System.Globalization;
using UnityEngine;

namespace NeonTactical
{
    /// <summary>
    /// Fixed-width readouts with faded leading zeros ("ghost digits"), so a
    /// counter never changes width as the value drops. Use with a monospace font
    /// (Martian Mono is included) and Rich Text enabled on the Text component.
    /// </summary>
    public static class NTNumber
    {
        public static string Ghost(int value, int digits, Color baseColor, float ghostAlpha = 0.16f)
        {
            value = Mathf.Max(0, value);
            string s = value.ToString(CultureInfo.InvariantCulture);
            int pad = Mathf.Max(0, digits - s.Length);
            if (pad == 0) return s;
            var g = baseColor;
            g.a *= ghostAlpha;
            return "<color=#" + ColorUtility.ToHtmlStringRGBA(g) + ">" + new string('0', pad) + "</color>" + s;
        }
    }
}
