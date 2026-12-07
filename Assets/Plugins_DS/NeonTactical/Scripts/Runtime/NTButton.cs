using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTactical
{
    public enum NTButtonStyle { MenuItem, Primary, Secondary, Danger, Ghost }

    /// <summary>
    /// Button with the kit's focus visuals. Mouse hover and keyboard / gamepad focus look the
    /// same (hover selects the button), so there is only ever one highlighted item.
    /// Colours come from the nearest NTThemeProvider; animation runs on unscaled time so
    /// buttons still animate while the game is paused.
    /// </summary>
    [AddComponentMenu("Neon Tactical/NT Button")]
    public class NTButton : Button, INTThemed
    {
        public NTButtonStyle style = NTButtonStyle.Secondary;
        public Image background;
        public Image frame;
        public Text label;
        public Text subLabel;
        [Tooltip("Shown when focused (menu items).")]
        public Graphic caret;
        [Tooltip("Slides right when focused (menu items).")]
        public RectTransform content;
        public float focusShift = 10f;
        [Tooltip("Hovering with the mouse moves keyboard/gamepad focus here.")]
        public bool selectOnHover = true;
        [TextArea] public string description;

        NTTheme theme;
        SelectionState visualState;
        float focus, press;
        Vector2 contentBase;
        bool hasBase;

        protected override void Awake()
        {
            base.Awake();
            transition = Transition.None;
            CacheBase();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            theme = NTThemes.Find(this);
            Refresh(true);
        }

        public void OnTheme(NTTheme t)
        {
            theme = t;
            Refresh(true);
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            visualState = state;
            if (instant || !Application.isPlaying) Refresh(true);
        }

        public override void OnPointerEnter(PointerEventData eventData)
        {
            base.OnPointerEnter(eventData);
            if (selectOnHover && IsInteractable() && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        void Update()
        {
            if (Application.isPlaying) Refresh(false);
        }

        void CacheBase()
        {
            if (content != null && !hasBase) { contentBase = content.anchoredPosition; hasBase = true; }
        }

        bool Focused
        {
            get
            {
                return visualState == SelectionState.Selected || visualState == SelectionState.Highlighted ||
                       visualState == SelectionState.Pressed;
            }
        }

        /// <summary>Recolour immediately (used by the editor builder and theme swaps).</summary>
        public void Refresh(bool instant)
        {
            if (theme == null) theme = NTThemes.Find(this);
            bool disabled = !IsInteractable() || visualState == SelectionState.Disabled;
            float targetFocus = !disabled && Focused ? 1f : 0f;
            float targetPress = visualState == SelectionState.Pressed ? 1f : 0f;
            float k = instant ? 1f : NTMotion.Blend(16f);
            focus = Mathf.Lerp(focus, targetFocus, k);
            press = Mathf.Lerp(press, targetPress, instant ? 1f : NTMotion.Blend(30f));

            Color A = theme.accent, D = theme.danger, T = theme.text, M = theme.muted, S = theme.surface;
            Color clear = new Color(0, 0, 0, 0);
            Color bg, fr, lb, sub;
            switch (style)
            {
                case NTButtonStyle.MenuItem:
                    bg = Color.Lerp(NTThemes.A(A, 0f), A, focus);
                    fr = clear;
                    lb = Color.Lerp(T, S, focus);
                    sub = Color.Lerp(M, NTThemes.A(S, 0.75f), focus);
                    break;
                case NTButtonStyle.Primary:
                    bg = Color.Lerp(A, Color.Lerp(A, Color.white, 0.35f), focus);
                    fr = NTThemes.A(T, focus);
                    lb = S; sub = NTThemes.A(S, 0.75f);
                    break;
                case NTButtonStyle.Danger:
                    bg = Color.Lerp(NTThemes.A(D, 0.08f), D, focus);
                    fr = D;
                    lb = Color.Lerp(D, Color.white, focus);
                    sub = NTThemes.A(lb, 0.7f);
                    break;
                case NTButtonStyle.Ghost:
                    bg = NTThemes.A(A, 0.10f * focus);
                    fr = NTThemes.A(A, 0.6f * focus);
                    lb = Color.Lerp(M, A, focus);
                    sub = M;
                    break;
                default: // Secondary
                    bg = Color.Lerp(NTThemes.A(S, 0.85f), Color.Lerp(S, A, 0.18f), focus);
                    fr = Color.Lerp(NTThemes.A(M, 0.6f), A, focus);
                    lb = Color.Lerp(T, A, focus);
                    sub = M;
                    break;
            }
            if (disabled)
            {
                bg = NTThemes.A(bg, 0.35f);
                fr = NTThemes.A(fr, 0.35f);
                lb = NTThemes.A(M, 0.55f);
                sub = NTThemes.A(M, 0.4f);
            }

            if (background) background.color = bg;
            if (frame) frame.color = fr;
            if (label) label.color = lb;
            if (subLabel) subLabel.color = sub;
            if (caret) caret.color = NTThemes.A(style == NTButtonStyle.MenuItem ? S : A, focus);
            if (content)
            {
                CacheBase();
                content.anchoredPosition = contentBase + new Vector2(focusShift * focus, 0f);
            }
            float s = 1f - 0.03f * press;
            transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
