using UnityEngine;
using UnityEngine.UI;

namespace NeonTactical
{
    /// <summary>Fades a Graphic's alpha and optionally scales it in a loop (blips, warnings, ready glows).</summary>
    [RequireComponent(typeof(Graphic))]
    public class NTPulse : MonoBehaviour
    {
        public float period = 1.1f;
        [Range(0f, 1f)] public float minAlpha = 0.25f;
        public float scaleAmount = 0f;
        [Tooltip("Offset in seconds, so several pulses don't beat in sync.")]
        public float phase = 0f;

        Graphic g;
        float baseAlpha = 1f;

        void Awake() { g = GetComponent<Graphic>(); }

        void OnEnable() { if (g) baseAlpha = g.color.a > 0f ? g.color.a : 1f; }

        void Update()
        {
            if (!g) return;
            if (NTMotion.Reduced)
            {
                var rc = g.color; rc.a = baseAlpha; g.color = rc;
                if (scaleAmount != 0f) transform.localScale = Vector3.one;
                return;
            }
            float t = 0.5f + 0.5f * Mathf.Cos((Time.unscaledTime + phase) / Mathf.Max(0.05f, period) * Mathf.PI * 2f);
            var c = g.color;
            c.a = baseAlpha * Mathf.Lerp(minAlpha, 1f, t);
            g.color = c;
            if (scaleAmount != 0f) transform.localScale = Vector3.one * (1f + scaleAmount * t);
        }
    }
}
