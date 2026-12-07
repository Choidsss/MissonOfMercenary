using UnityEngine;
using UnityEngine.UI;

namespace NeonTactical
{
    /// <summary>Icon gallery demo: swaps every icon between the colour and mono (tinted) sprite sets.</summary>
    [AddComponentMenu("Neon Tactical/NT Icon Gallery")]
    public class NTIconGallery : MonoBehaviour, INTThemed
    {
        public Image[] icons = new Image[0];
        public Sprite[] colorSprites = new Sprite[0];
        public Sprite[] monoSprites = new Sprite[0];
        public NTRole monoRole = NTRole.Accent;
        public bool mono;
        public Text modeLabel;

        NTTheme theme;

        void Awake() { NTEventSystem.Ensure(); }
        void OnEnable() { theme = NTThemes.Find(this); Apply(); }
        public void OnTheme(NTTheme t) { theme = t; Apply(); }

        public void ShowColor() { mono = false; Apply(); }
        public void ShowMono() { mono = true; Apply(); }
        public void Toggle() { mono = !mono; Apply(); }

        public void Apply()
        {
            if (theme == null) theme = NTThemes.Find(this);
            var tint = mono ? theme.Get(monoRole) : Color.white;
            for (int i = 0; i < icons.Length; i++)
            {
                if (icons[i] == null) continue;
                var set = mono ? monoSprites : colorSprites;
                if (i < set.Length && set[i] != null) icons[i].sprite = set[i];
                icons[i].color = tint;
            }
            if (modeLabel != null) modeLabel.text = mono ? "MONO · TINTED" : "COLOUR";
        }
    }
}
