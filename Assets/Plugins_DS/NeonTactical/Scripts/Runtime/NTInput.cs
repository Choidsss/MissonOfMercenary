using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace NeonTactical
{
    /// <summary>
    /// Global motion setting. When Reduced is on, menus snap instead of sliding and
    /// looping effects (pulses, decorative spins) hold still. Set by the accessibility menu.
    /// </summary>
    public static class NTMotion
    {
        public static bool Reduced;

        // Fast Enter Play Mode (domain reload off) keeps statics between plays: reset them.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Reduced = false; }

        /// <summary>Blend factor for smoothing towards a target: 1 when motion is reduced.</summary>
        public static float Blend(float speed)
        {
            return Reduced ? 1f : 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime);
        }
    }

    /// <summary>
    /// Menu input that works with the new Input System, the legacy Input Manager, or both.
    /// Navigation / submit are handled by the EventSystem; this covers the extra menu keys.
    /// </summary>
    public static class NTInput
    {
        /// <summary>Esc on keyboard, East face button (B / Circle) on gamepad.</summary>
        public static bool Back()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current; var g = Gamepad.current;
            return (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.buttonEast.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1);
#else
            return false;
#endif
        }

        /// <summary>Start / Options / Menu button on gamepad (Esc is handled by Back).</summary>
        public static bool Pause()
        {
#if ENABLE_INPUT_SYSTEM
            var g = Gamepad.current;
            return g != null && g.startButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.JoystickButton7);
#else
            return false;
#endif
        }

        /// <summary>Q or left shoulder.</summary>
        public static bool TabPrev()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current; var g = Gamepad.current;
            return (k != null && k.qKey.wasPressedThisFrame) || (g != null && g.leftShoulder.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.JoystickButton4);
#else
            return false;
#endif
        }

        /// <summary>E or right shoulder.</summary>
        public static bool TabNext()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current; var g = Gamepad.current;
            return (k != null && k.eKey.wasPressedThisFrame) || (g != null && g.rightShoulder.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.JoystickButton5);
#else
            return false;
#endif
        }

        /// <summary>R or North face button (Y / Triangle): reset the focused option.</summary>
        public static bool ResetOption()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current; var g = Gamepad.current;
            return (k != null && k.rKey.wasPressedThisFrame) || (g != null && g.buttonNorth.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.JoystickButton3);
#else
            return false;
#endif
        }

        /// <summary>True on any directional press: used to give focus back to the menu after mouse use.</summary>
        public static bool Navigated()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current; var g = Gamepad.current;
            if (k != null && (k.upArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame ||
                              k.leftArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame ||
                              k.tabKey.wasPressedThisFrame)) return true;
            if (g != null && (g.dpad.up.wasPressedThisFrame || g.dpad.down.wasPressedThisFrame ||
                              g.dpad.left.wasPressedThisFrame || g.dpad.right.wasPressedThisFrame ||
                              g.leftStick.ReadValue().sqrMagnitude > 0.25f)) return true;
            return false;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow) ||
                   Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow) ||
                   Input.GetKeyDown(KeyCode.Tab);
#else
            return false;
#endif
        }

        /// <summary>Demo-only hotkey check for a letter key (a-z).</summary>
        public static bool Letter(char c)
        {
            c = char.ToLowerInvariant(c);
            if (c < 'a' || c > 'z') return false;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return false;
            var key = k[(Key)((int)Key.A + (c - 'a'))];
            return key != null && key.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown((KeyCode)((int)KeyCode.A + (c - 'a')));
#else
            return false;
#endif
        }
    }

    /// <summary>
    /// Creates an EventSystem with the right input module at runtime when the scene has none.
    /// Demo scenes ship without one so they open cleanly with either input backend.
    /// </summary>
    public static class NTEventSystem
    {
        public static void Ensure()
        {
            if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem));
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif
        }
    }

    /// <summary>Helpers for finding the active theme from any UI element.</summary>
    public static class NTThemes
    {
        static NTTheme fallback;

        public static NTTheme Find(Component c)
        {
            var p = c != null ? c.GetComponentInParent<NTThemeProvider>(true) : null;
            if (p != null && p.Theme != null) return p.Theme;
            if (fallback == null) fallback = ScriptableObject.CreateInstance<NTTheme>();
            return fallback;
        }

        public static Color A(Color c, float a) { c.a *= a; return c; }
    }
}
