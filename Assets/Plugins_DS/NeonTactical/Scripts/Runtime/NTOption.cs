using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTactical
{
    public enum NTOptionKind { Switch, Slider, Selector, Segmented }

    [Serializable] public class NTFloatEvent : UnityEvent<float> { }

    /// <summary>
    /// One settings row. The whole row is the selectable: up/down moves between rows,
    /// left/right changes the value, Submit toggles or steps. The mouse can click the
    /// switch, arrows and segments, or drag the slider track.
    /// Current is a float for every kind: 0/1 for a switch, the value for a slider,
    /// the option index for selectors and segmented pickers.
    /// </summary>
    [AddComponentMenu("Neon Tactical/NT Option Row")]
    public class NTOption : Selectable, INTThemed, ISubmitHandler, IPointerClickHandler
    {
        [Tooltip("Settings key, saved to PlayerPrefs as nt.<key>.")]
        public string key;
        public string title;
        [TextArea] public string description;
        public NTOptionKind kind = NTOptionKind.Switch;

        [Header("Switch")]
        public bool isOn;

        [Header("Slider")]
        public float min = 0f;
        public float max = 100f;
        public float step = 5f;
        public float value = 50f;
        [Tooltip("Value text format, {0} is the value. Example: {0}%")]
        public string format = "{0}";
        [Tooltip("Shown instead of the number at the maximum (e.g. UNCAPPED). Leave empty to show the number.")]
        public string maxLabel = "";

        [Header("Selector / Segmented")]
        public string[] options = new string[0];
        public int index;
        public bool wrap = true;

        [Header("Visuals")]
        public Image rowBackground;
        public Image focusBar;
        public Text label;
        public Text valueText;
        public Image switchTrack;
        public RectTransform switchKnob;
        public Image switchKnobImage;
        public Image sliderFill;
        public RectTransform sliderHandle;
        public Image sliderHandleImage;
        public Image[] segmentBackgrounds = new Image[0];
        public Text[] segmentLabels = new Text[0];
        public Graphic arrowLeft;
        public Graphic arrowRight;

        public NTFloatEvent onValueChanged = new NTFloatEvent();

        /// <summary>Raised for every option change: (key, value).</summary>
        public static event Action<string, float> AnyChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { AnyChanged = null; }

        NTTheme theme;
        SelectionState visualState;
        float focus, knob, fillShown;
        float defaultValue;
        bool defaultCaptured;

        public float Current
        {
            get
            {
                switch (kind)
                {
                    case NTOptionKind.Switch: return isOn ? 1f : 0f;
                    case NTOptionKind.Slider: return value;
                    default: return index;
                }
            }
        }

        public float Default { get { CaptureDefault(); return defaultValue; } }

        protected override void Awake()
        {
            base.Awake();
            transition = Transition.None;
            CaptureDefault();
        }

        void CaptureDefault()
        {
            if (defaultCaptured) return;
            defaultValue = Current;
            defaultCaptured = true;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            theme = NTThemes.Find(this);
            knob = isOn ? 1f : 0f;
            fillShown = Normalized;
            Refresh(true);
        }

        public void OnTheme(NTTheme t) { theme = t; Refresh(true); }

        float Normalized { get { return max > min ? Mathf.Clamp01((value - min) / (max - min)) : 0f; } }

        /// <summary>Set the value. Clamps and snaps; raises events when notify is true and the value changed.</summary>
        public void SetCurrent(float v, bool notify = true)
        {
            CaptureDefault();
            float before = Current;
            switch (kind)
            {
                case NTOptionKind.Switch: isOn = v > 0.5f; break;
                case NTOptionKind.Slider:
                    v = Mathf.Clamp(v, min, max);
                    if (step > 0f) v = min + Mathf.Round((v - min) / step) * step;
                    value = Mathf.Clamp(v, min, max);
                    break;
                default:
                    int n = options != null ? options.Length : 0;
                    index = n == 0 ? 0 : Mathf.Clamp(Mathf.RoundToInt(v), 0, n - 1);
                    break;
            }
            Refresh(!Application.isPlaying);
            if (notify && !Mathf.Approximately(before, Current))
            {
                onValueChanged.Invoke(Current);
                if (AnyChanged != null) AnyChanged(key, Current);
            }
        }

        public void SetNormalized(float t) { SetCurrent(Mathf.Lerp(min, max, Mathf.Clamp01(t))); }

        public void ResetToDefault() { SetCurrent(Default); }

        /// <summary>Step left (-1) or right (+1).</summary>
        public void Step(int dir)
        {
            if (!IsInteractable()) return;
            switch (kind)
            {
                case NTOptionKind.Switch: SetCurrent(dir > 0 ? 1f : 0f); break;
                case NTOptionKind.Slider: SetCurrent(value + dir * (step > 0f ? step : (max - min) / 20f)); break;
                default:
                    int n = options != null ? options.Length : 0;
                    if (n == 0) return;
                    int i = index + dir;
                    if (wrap && kind == NTOptionKind.Selector) i = (i % n + n) % n;
                    SetCurrent(Mathf.Clamp(i, 0, n - 1));
                    break;
            }
        }

        public void Toggle() { if (IsInteractable()) SetCurrent(isOn ? 0f : 1f); }

        public override void OnMove(AxisEventData eventData)
        {
            if (eventData.moveDir == MoveDirection.Left) { Step(-1); eventData.Use(); return; }
            if (eventData.moveDir == MoveDirection.Right) { Step(1); eventData.Use(); return; }
            base.OnMove(eventData);
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (kind == NTOptionKind.Switch) Toggle();
            else if (kind == NTOptionKind.Selector || kind == NTOptionKind.Segmented) Step(1);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (kind == NTOptionKind.Switch) Toggle();
        }

        public override void OnPointerEnter(PointerEventData eventData)
        {
            base.OnPointerEnter(eventData);
            if (IsInteractable() && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            visualState = state;
            if (instant || !Application.isPlaying) Refresh(true);
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            if (visualState == SelectionState.Selected && NTInput.ResetOption()) ResetToDefault();
            Refresh(false);
        }

        public string ValueString()
        {
            switch (kind)
            {
                case NTOptionKind.Switch: return isOn ? "ON" : "OFF";
                case NTOptionKind.Slider:
                    if (!string.IsNullOrEmpty(maxLabel) && value >= max) return maxLabel;
                    return string.Format(System.Globalization.CultureInfo.InvariantCulture, format, value);
                default:
                    return options != null && options.Length > 0 ? options[Mathf.Clamp(index, 0, options.Length - 1)] : "";
            }
        }

        public void Refresh(bool instant)
        {
            if (theme == null) theme = NTThemes.Find(this);
            bool disabled = !IsInteractable();
            bool focused = !disabled && (visualState == SelectionState.Selected || visualState == SelectionState.Highlighted ||
                                         visualState == SelectionState.Pressed);
            focus = Mathf.Lerp(focus, focused ? 1f : 0f, instant ? 1f : NTMotion.Blend(16f));
            knob = Mathf.Lerp(knob, isOn ? 1f : 0f, instant ? 1f : NTMotion.Blend(20f));
            fillShown = Mathf.Lerp(fillShown, Normalized, instant ? 1f : NTMotion.Blend(24f));

            Color A = theme.accent, T = theme.text, M = theme.muted, S = theme.surface;
            if (rowBackground) rowBackground.color = Color.Lerp(NTThemes.A(S, 0.62f), Color.Lerp(S, A, 0.12f), focus);
            if (focusBar) focusBar.color = NTThemes.A(A, focus);
            if (label) label.color = disabled ? NTThemes.A(M, 0.6f) : T;
            if (valueText)
            {
                valueText.text = ValueString();
                valueText.color = disabled ? NTThemes.A(M, 0.6f) : Color.Lerp(T, A, focus);
            }

            if (switchTrack) switchTrack.color = isOn ? Color.Lerp(NTThemes.A(M, 0.35f), A, knob) : Color.Lerp(NTThemes.A(M, 0.35f), A, knob);
            if (switchKnobImage) switchKnobImage.color = Color.Lerp(M, S, knob);
            if (switchKnob && switchTrack)
            {
                var tr = (RectTransform)switchTrack.transform;
                float w = tr.rect.width - switchKnob.rect.width - 6f;
                switchKnob.anchoredPosition = new Vector2(3f + w * knob, switchKnob.anchoredPosition.y);
            }

            if (sliderFill) { sliderFill.fillAmount = fillShown; sliderFill.color = A; }
            if (sliderHandle)
            {
                sliderHandle.anchorMin = new Vector2(fillShown, sliderHandle.anchorMin.y);
                sliderHandle.anchorMax = new Vector2(fillShown, sliderHandle.anchorMax.y);
            }
            if (sliderHandleImage) sliderHandleImage.color = Color.Lerp(A, T, focus);

            if (segmentBackgrounds != null)
                for (int i = 0; i < segmentBackgrounds.Length; i++)
                    if (segmentBackgrounds[i]) segmentBackgrounds[i].color = i == index ? A : NTThemes.A(S, 0.6f);
            if (segmentLabels != null)
                for (int i = 0; i < segmentLabels.Length; i++)
                    if (segmentLabels[i]) segmentLabels[i].color = i == index ? S : Color.Lerp(M, T, focus * 0.6f);

            if (arrowLeft) arrowLeft.color = Color.Lerp(M, A, focus);
            if (arrowRight) arrowRight.color = Color.Lerp(M, A, focus);
        }
    }
}
