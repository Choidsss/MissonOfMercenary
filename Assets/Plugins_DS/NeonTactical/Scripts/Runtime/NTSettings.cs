using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTactical
{
    /// <summary>
    /// Loads, applies and saves every NTOption under it (PlayerPrefs key "nt.&lt;key&gt;").
    /// Built-in keys apply real engine settings; any other key is stored and broadcast through
    /// NTOption.AnyChanged / NTSettings.Get so your game can read it.
    ///
    /// Built-in keys: window_mode, vsync, quality, frame_limit, fov, master, colorblind,
    /// hud_scale, reduce_motion.
    /// </summary>
    [AddComponentMenu("Neon Tactical/NT Settings")]
    public class NTSettings : MonoBehaviour
    {
        [Tooltip("Theme providers recoloured by the colour-blind option.")]
        public NTThemeProvider[] themeProviders = new NTThemeProvider[0];
        [Tooltip("Index 0 = normal, then one theme per colour-blind mode in the option's order.")]
        public NTTheme[] colorblindThemes = new NTTheme[0];
        [Tooltip("HUD canvases scaled by the HUD scale option.")]
        public CanvasScaler[] hudScalers = new CanvasScaler[0];
        [Tooltip("Off: window mode, v-sync, quality level and frame cap are only applied in builds, so testing the menu never changes your editor's project settings.")]
        public bool applyDisplaySettingsInEditor = false;

        const string Prefix = "nt.";
        readonly Dictionary<string, NTOption> byKey = new Dictionary<string, NTOption>();
        readonly Dictionary<CanvasScaler, Vector2> baseRes = new Dictionary<CanvasScaler, Vector2>();

        static readonly Dictionary<string, float> values = new Dictionary<string, float>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { values.Clear(); }

        /// <summary>Last applied value of a setting (or fallback when it was never set).</summary>
        public static float Get(string key, float fallback = 0f)
        {
            float v;
            return values.TryGetValue(key, out v) ? v : PlayerPrefs.GetFloat(Prefix + key, fallback);
        }

        void Awake()
        {
            AutoFind();
            foreach (var s in hudScalers) if (s != null) baseRes[s] = s.referenceResolution;
            foreach (var o in GetComponentsInChildren<NTOption>(true))
            {
                if (string.IsNullOrEmpty(o.key)) continue;
                byKey[o.key] = o;
                float def = o.Default; // capture before loading
                if (PlayerPrefs.HasKey(Prefix + o.key)) o.SetCurrent(PlayerPrefs.GetFloat(Prefix + o.key, def), false);
                var opt = o;
                o.onValueChanged.AddListener(v => Apply(opt.key, v));
            }
            foreach (var kv in byKey) Apply(kv.Key, kv.Value.Current);
        }

        /// <summary>When the arrays are empty (e.g. the prefab was dropped into a new scene), find every themed canvas.</summary>
        void AutoFind()
        {
            bool noProviders = themeProviders == null || themeProviders.Length == 0 || System.Array.TrueForAll(themeProviders, p => p == null);
            bool noScalers = hudScalers == null || hudScalers.Length == 0 || System.Array.TrueForAll(hudScalers, s => s == null);
            if (!noProviders && !noScalers) return;
            var all = FindObjectsByType<NTThemeProvider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (noProviders) themeProviders = all;
            if (noScalers)
            {
                var list = new List<CanvasScaler>();
                var own = GetComponentInParent<CanvasScaler>();
                foreach (var p in all)
                {
                    var sc = p.GetComponent<CanvasScaler>();
                    if (sc != null && sc != own) list.Add(sc);
                }
                hudScalers = list.ToArray();
            }
        }

        public void Save()
        {
            foreach (var kv in byKey) PlayerPrefs.SetFloat(Prefix + kv.Key, kv.Value.Current);
            PlayerPrefs.Save();
        }

        public void ResetAll()
        {
            foreach (var kv in byKey) kv.Value.ResetToDefault();
        }

        public void Apply(string key, float v)
        {
            values[key] = v;
            bool display = Application.isEditor ? applyDisplaySettingsInEditor : true;
            switch (key)
            {
                case "window_mode":
                    if (display)
                        Screen.fullScreenMode = v < 0.5f ? FullScreenMode.Windowed : v < 1.5f ? FullScreenMode.FullScreenWindow : FullScreenMode.ExclusiveFullScreen;
                    break;
                case "vsync":
                    if (display) QualitySettings.vSyncCount = v > 0.5f ? 1 : 0;
                    break;
                case "quality":
                    {
                        if (!display) break;
                        int levels = QualitySettings.names.Length;
                        var o = byKey.ContainsKey(key) ? byKey[key] : null;
                        int steps = o != null && o.options != null && o.options.Length > 1 ? o.options.Length - 1 : 1;
                        int level = Mathf.Clamp(Mathf.RoundToInt(v / steps * (levels - 1)), 0, levels - 1);
                        if (levels > 0 && QualitySettings.GetQualityLevel() != level) QualitySettings.SetQualityLevel(level, true);
                        break;
                    }
                case "frame_limit":
                    {
                        if (!display) break;
                        var o = byKey.ContainsKey(key) ? byKey[key] : null;
                        bool uncapped = o != null && v >= o.max;
                        Application.targetFrameRate = uncapped ? -1 : Mathf.RoundToInt(v);
                        break;
                    }
                case "fov":
                    if (Camera.main != null && !Camera.main.orthographic) Camera.main.fieldOfView = v;
                    break;
                case "master":
                    AudioListener.volume = Mathf.Clamp01(v / 100f);
                    break;
                case "colorblind":
                    if (colorblindThemes.Length > 0)
                    {
                        var t = colorblindThemes[Mathf.Clamp(Mathf.RoundToInt(v), 0, colorblindThemes.Length - 1)];
                        if (t != null) foreach (var p in themeProviders) if (p != null) p.SetTheme(t);
                    }
                    break;
                case "hud_scale":
                    foreach (var kv in baseRes)
                        if (kv.Key != null) kv.Key.referenceResolution = kv.Value / Mathf.Max(0.5f, v / 100f);
                    break;
                case "reduce_motion":
                    NTMotion.Reduced = v > 0.5f;
                    break;
            }
        }
    }
}
