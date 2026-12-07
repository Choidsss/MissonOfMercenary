using UnityEngine;

namespace NeonTactical
{
    /// <summary>
    /// Put this on the root of a HUD. Change the theme (or edit its colours)
    /// and every NTThemeTarget below it is recoloured, in edit mode and at runtime.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class NTThemeProvider : MonoBehaviour
    {
        public NTTheme theme;

        public NTTheme Theme => theme;

        void OnEnable() { Apply(); }

        public void SetTheme(NTTheme newTheme)
        {
            theme = newTheme;
            Apply();
        }

        public void Apply()
        {
            if (theme == null) return;
            foreach (var t in GetComponentsInChildren<NTThemeTarget>(true))
                t.ApplyFrom(theme);
            foreach (var t in GetComponentsInChildren<INTThemed>(true))
                t.OnTheme(theme);
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            // Graphic colours cannot be changed safely inside OnValidate, so defer one tick.
            UnityEditor.EditorApplication.delayCall += () => { if (this != null) Apply(); };
        }
#endif
    }
}
