using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTactical
{
    public enum NTToastKind { Checkpoint, Objective, Unlocked, Warning, Info }

    /// <summary>
    /// One toast that shows a queue of messages one after another: kicker line in the kind's
    /// colour, title underneath, coloured edge bar. Push() from anywhere.
    /// </summary>
    public class NTToastQueue : MonoBehaviour, INTThemed
    {
        [Header("Parts")]
        public CanvasGroup group;
        public RectTransform slide;
        public Image edge;
        public Text kicker;
        public Text title;

        [Header("Feel")]
        public float showTime = 2.6f;
        public float fadeTime = 0.25f;
        public float slideDistance = 16f;
        public string[] kickers = { "CHECKPOINT REACHED", "OBJECTIVE", "UNLOCKED", "WARNING", "INFO" };

        [Header("Colours (theme overrides)")]
        public Color[] kindColors = { new Color32(0x7c, 0xff, 0x6b, 0xff), new Color32(0xff, 0xd2, 0x3f, 0xff), new Color32(0xb2, 0x6b, 0xff, 0xff), new Color32(0xff, 0x2a, 0x6d, 0xff), new Color32(0x2d, 0xe2, 0xe6, 0xff) };

        struct Item { public NTToastKind kind; public string title; public string kicker; }
        readonly Queue<Item> queue = new Queue<Item>();
        float t = -1f; // time left on the current toast; <0 = idle
        Vector2 basePos;

        void Awake()
        {
            var p = GetComponentInParent<NTThemeProvider>();
            if (p != null && p.Theme != null) OnTheme(p.Theme);
            if (slide) basePos = slide.anchoredPosition;
            if (group) group.alpha = 0f;
        }

        public void OnTheme(NTTheme th) { kindColors = new[] { th.positive, th.warn, th.rare, th.danger, th.accent }; }

        public void Push(NTToastKind kind, string text) { Push(kind, text, null); }
        public void Push(NTToastKind kind, string text, string kickerOverride)
        {
            queue.Enqueue(new Item { kind = kind, title = text, kicker = kickerOverride });
        }
        public void Checkpoint(string text) { Push(NTToastKind.Checkpoint, text); }
        public void Objective(string text) { Push(NTToastKind.Objective, text); }
        public void Unlocked(string text) { Push(NTToastKind.Unlocked, text); }
        public void Warning(string text) { Push(NTToastKind.Warning, text); }

        void Update()
        {
            if (t < 0f && queue.Count > 0) Begin(queue.Dequeue());
            if (t < 0f) return;
            t -= Time.deltaTime;
            float total = showTime;
            float a = 1f;
            if (t > total - fadeTime) a = (total - t) / fadeTime;          // in
            else if (t < fadeTime) a = Mathf.Max(0f, t / fadeTime);        // out
            if (group) group.alpha = NTMotion.Reduced ? (t > 0f ? 1f : 0f) : a;
            if (slide && !NTMotion.Reduced) slide.anchoredPosition = basePos + new Vector2(0f, (1f - a) * -slideDistance);
            if (t <= 0f) { t = -1f; if (group) group.alpha = 0f; }
        }

        void Begin(Item it)
        {
            int k = (int)it.kind;
            var c = kindColors[Mathf.Clamp(k, 0, kindColors.Length - 1)];
            if (edge) edge.color = c;
            if (kicker) { kicker.text = it.kicker ?? kickers[Mathf.Clamp(k, 0, kickers.Length - 1)]; kicker.color = c; }
            if (title) title.text = it.title;
            t = showTime;
        }
    }
}
