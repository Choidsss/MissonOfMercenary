using UnityEngine;

namespace NeonTactical
{
    /// <summary>Implement on scripts that cache theme colours so theme swaps reach them.</summary>
    public interface INTThemed { void OnTheme(NTTheme theme); }

    /// <summary>Colour roles used by every part of the kit.</summary>
    public enum NTRole { Accent, Danger, Warn, Positive, Rare, Text, Muted, Surface }

    /// <summary>
    /// A theme is a set of colour tokens. Swap the theme on an NTThemeProvider
    /// and every NTThemeTarget underneath it recolours.
    /// </summary>
    [CreateAssetMenu(menuName = "Neon Tactical/Theme", fileName = "NT_Theme")]
    public class NTTheme : ScriptableObject
    {
        public Color accent = new Color32(0x2d, 0xe2, 0xe6, 0xff);
        public Color danger = new Color32(0xff, 0x2a, 0x6d, 0xff);
        public Color warn = new Color32(0xff, 0xd2, 0x3f, 0xff);
        public Color positive = new Color32(0x7c, 0xff, 0x6b, 0xff);
        public Color rare = new Color32(0xb2, 0x6b, 0xff, 0xff);
        public Color text = new Color32(0xe6, 0xf6, 0xff, 0xff);
        public Color muted = new Color32(0x5f, 0x7a, 0x8c, 0xff);
        public Color surface = new Color32(0x0b, 0x14, 0x1d, 0xff);

        public Color Get(NTRole role)
        {
            switch (role)
            {
                case NTRole.Accent: return accent;
                case NTRole.Danger: return danger;
                case NTRole.Warn: return warn;
                case NTRole.Positive: return positive;
                case NTRole.Rare: return rare;
                case NTRole.Text: return text;
                case NTRole.Muted: return muted;
                default: return surface;
            }
        }
    }
}
