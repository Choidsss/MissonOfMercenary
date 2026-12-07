using UnityEngine;
using UnityEngine.UI;

namespace NeonTactical
{
    /// <summary>Marks a UI Graphic (Image or Text) as coloured by a theme role.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Graphic))]
    public class NTThemeTarget : MonoBehaviour
    {
        public NTRole role = NTRole.Accent;
        [Range(0f, 1f)] public float alpha = 1f;

        public void ApplyFrom(NTTheme theme)
        {
            var g = GetComponent<Graphic>();
            if (g == null || theme == null) return;
            var c = theme.Get(role);
            c.a *= alpha;
            g.color = c;
        }

        void OnEnable()
        {
            var p = GetComponentInParent<NTThemeProvider>();
            if (p != null && p.Theme != null) ApplyFrom(p.Theme);
        }
    }
}
