using UnityEngine;
using UnityEngine.UI;

namespace NeonTactical
{
    /// <summary>Area-title banner ("SECTOR 03 / NEON DISTRICT") that slides in on entry and fades out.</summary>
    public class NTAreaBanner : MonoBehaviour
    {
        public CanvasGroup group;
        public RectTransform slide;
        public Text kicker;
        public Text title;
        public Image rule;

        public float holdTime = 2.4f;
        public float inTime = 0.35f;
        public float outTime = 0.6f;
        public float slideDistance = 40f;

        float t = -1f;
        Vector2 basePos;

        void Awake() { if (slide) basePos = slide.anchoredPosition; if (group) group.alpha = 0f; }

        public void Show(string sector, string areaName)
        {
            if (kicker) kicker.text = sector;
            if (title) title.text = areaName;
            t = inTime + holdTime + outTime;
        }

        void Update()
        {
            if (t < 0f) return;
            t -= Time.deltaTime;
            float total = inTime + holdTime + outTime;
            float a;
            float x = 0f;
            if (t > total - inTime) { float e = (total - t) / inTime; a = e; x = (1f - e) * -slideDistance; }
            else if (t < outTime) { a = Mathf.Max(0f, t / outTime); x = (1f - a) * slideDistance * 0.5f; }
            else a = 1f;
            if (NTMotion.Reduced) { a = t > 0f ? 1f : 0f; x = 0f; }
            if (group) group.alpha = a;
            if (slide) slide.anchoredPosition = basePos + new Vector2(x, 0f);
            if (rule) rule.fillAmount = Mathf.Clamp01(a * 1.5f);
            if (t <= 0f) { t = -1f; if (group) group.alpha = 0f; }
        }
    }
}
