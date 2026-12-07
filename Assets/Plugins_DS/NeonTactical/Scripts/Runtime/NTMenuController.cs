using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTactical
{
    public enum NTGameState { Menu, Loading, Playing, Paused, Ended }

    /// <summary>
    /// Runs the menu flow: a stack of NTScreens, pause (timeScale 0), back / Esc handling,
    /// loading into gameplay and the end-of-mission screens. Every public method takes no
    /// arguments so it can be wired straight to a button's OnClick in the inspector.
    /// Replace EnterGame / QuitToMenu logic with your own scene loading when you ship.
    /// </summary>
    [AddComponentMenu("Neon Tactical/NT Menu Controller")]
    public class NTMenuController : MonoBehaviour
    {
        [Header("Screens")]
        public NTScreen mainMenu;
        public NTScreen settings;
        public NTScreen pause;
        public NTScreen loading;
        public NTScreen results;
        public NTScreen gameOver;
        public NTScreen confirm;

        [Header("Parts")]
        public NTLoading loader;
        public NTConfirmDialog dialog;
        public NTSettings settingsStore;
        [Tooltip("Gameplay HUD root. Shown while playing, made non-interactive while paused.")]
        public GameObject hud;
        [Tooltip("Shown only while playing (e.g. a hint strip).")]
        public GameObject playingOnly;

        [Header("Demo")]
        [Tooltip("While playing: K = flatline (game over), L = mission complete, P = pause / resume.")]
        public bool demoHotkeys = true;
        public bool startInMenu = true;

        readonly List<NTScreen> stack = new List<NTScreen>();
        CanvasGroup hudGroup;

        public NTGameState State { get; private set; }
        public NTScreen Top { get { return stack.Count > 0 ? stack[stack.Count - 1] : null; } }

        public static event Action<NTGameState> StateChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { StateChanged = null; }

        [Tooltip("If Hud is empty, look for a GameObject with this name at startup.")]
        public string hudName = "NT_DemoHUD";

        void Awake()
        {
            if (hud == null && !string.IsNullOrEmpty(hudName)) hud = GameObject.Find(hudName);
            NTEventSystem.Ensure();
            foreach (var s in All()) if (s != null) s.Hide(true);
            if (hud != null)
            {
                hudGroup = hud.GetComponent<CanvasGroup>();
                if (hudGroup == null) hudGroup = hud.AddComponent<CanvasGroup>();
            }
        }

        void Start()
        {
            if (startInMenu) QuitToMenu();
            else EnterGame();
        }

        IEnumerable<NTScreen> All()
        {
            yield return mainMenu; yield return settings; yield return pause; yield return loading;
            yield return results; yield return gameOver; yield return confirm;
        }

        void SetState(NTGameState s)
        {
            State = s;
            Time.timeScale = s == NTGameState.Paused || s == NTGameState.Ended ? 0f : 1f;
            if (hud != null) hud.SetActive(s == NTGameState.Playing || s == NTGameState.Paused || s == NTGameState.Ended);
            if (hudGroup != null) { hudGroup.interactable = s == NTGameState.Playing; hudGroup.blocksRaycasts = s == NTGameState.Playing; }
            if (playingOnly != null) playingOnly.SetActive(s == NTGameState.Playing);
            if (StateChanged != null) StateChanged(s);
        }

        void Update()
        {
            var top = Top;
            if (NTInput.Back())
            {
                if (State == NTGameState.Playing) Pause();
                else if (top != null && top == pause && stack.Count == 1) Resume();
                else if (top != null && top.allowBack && stack.Count > 1) Back();
            }
            else if (NTInput.Pause())
            {
                if (State == NTGameState.Playing) Pause();
                else if (State == NTGameState.Paused && top == pause) Resume();
            }

            if (demoHotkeys)
            {
                if (State == NTGameState.Playing)
                {
                    if (NTInput.Letter('k')) ShowGameOver();
                    else if (NTInput.Letter('l')) ShowResults();
                    else if (NTInput.Letter('p')) Pause();
                }
                else if (State == NTGameState.Paused && top == pause && NTInput.Letter('p')) Resume();
            }

            // Give focus back to the menu when the player switches from mouse to keys / pad.
            var es = EventSystem.current;
            if (top != null && es != null)
            {
                var sel = es.currentSelectedGameObject;
                bool lost = sel == null || !sel.activeInHierarchy || !sel.transform.IsChildOf(top.transform);
                if (lost && NTInput.Navigated()) top.Focus(top.lastSelected);
            }
        }

        // ------------------------------------------------------------------ stack
        public void Push(NTScreen s)
        {
            if (s == null) return;
            var top = Top;
            var es = EventSystem.current;
            if (top != null)
            {
                top.lastSelected = es != null ? es.currentSelectedGameObject : null;
                if (s.overlay) top.SetInteractable(false);
                else top.Hide();
            }
            stack.Add(s);
            s.Show();
            s.Focus();
        }

        /// <summary>Close the top screen and return to the one underneath.</summary>
        public void Back()
        {
            if (stack.Count == 0) return;
            if (stack.Count == 1)
            {
                if (Top == pause) Resume();
                return;
            }
            var top = Top;
            stack.RemoveAt(stack.Count - 1);
            top.Hide();
            var under = Top;
            under.Show();
            under.Focus(under.lastSelected);
        }

        void Clear()
        {
            foreach (var s in stack) if (s != null) s.Hide();
            stack.Clear();
            var es = EventSystem.current;
            if (es != null) es.SetSelectedGameObject(null);
        }

        // ------------------------------------------------------------------ flow (wire these to buttons)
        public void Play()
        {
            Clear();
            SetState(NTGameState.Loading);
            Push(loading);
            if (loader != null) loader.Begin(EnterGame);
            else EnterGame();
        }

        public void EnterGame()
        {
            Clear();
            SetState(NTGameState.Playing);
        }

        public void OpenSettings() { Push(settings); }

        public void Pause()
        {
            if (State != NTGameState.Playing) return;
            SetState(NTGameState.Paused);
            Push(pause);
        }

        public void Resume()
        {
            Clear();
            SetState(NTGameState.Playing);
        }

        public void RestartCheckpoint() { Play(); }

        public void ShowResults()
        {
            Clear();
            SetState(NTGameState.Ended);
            Push(results);
        }

        public void ShowGameOver()
        {
            Clear();
            SetState(NTGameState.Ended);
            Push(gameOver);
        }

        public void QuitToMenu()
        {
            Clear();
            SetState(NTGameState.Menu);
            Push(mainMenu);
        }

        public void AskQuitToMenu()
        {
            Ask("QUIT TO MENU?", "Progress since the last checkpoint will be lost.", "QUIT", QuitToMenu);
        }

        public void AskQuitGame()
        {
            Ask("QUIT GAME?", "Close the game and return to the desktop.", "QUIT", QuitGame);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void SaveSettingsAndBack()
        {
            if (settingsStore != null) settingsStore.Save();
            Back();
        }

        public void ResetSettings()
        {
            if (settingsStore != null) settingsStore.ResetAll();
        }

        /// <summary>Open the confirm dialog. onConfirm runs after the dialog closes.</summary>
        public void Ask(string title, string body, string confirmLabel, Action onConfirm)
        {
            if (dialog == null || confirm == null) { if (onConfirm != null) onConfirm(); return; }
            dialog.Setup(title, body, confirmLabel, onConfirm);
            Push(confirm);
        }
    }
}
