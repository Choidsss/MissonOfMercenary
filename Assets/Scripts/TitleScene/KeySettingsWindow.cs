using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace MIssionOfMercenary
{
    public class KeySettingsWindow : SettingsSubWindow
    {
        [Serializable]
        private class KeyRow
        {
            [SerializeField] string _actionName;
            [SerializeField] string _partName;
            [SerializeField] Button _button;
            [SerializeField] TMP_Text _keyText;

            InputAction _action;
            int _bindingIndex;

            public Button Button => _button;

            public string Path
            {
                get { return _action.bindings[_bindingIndex].effectivePath; }
                set { _action.ApplyBindingOverride(_bindingIndex, value); }
            }

            public void Initialize(InputActionAsset actions)
            {
                _action = actions.FindAction(_actionName, true);
                for (int i = 0; i < _action.bindings.Count; i++)
                {
                    InputBinding binding = _action.bindings[i];
                    bool isMatch = string.IsNullOrEmpty(_partName)
                        ? !binding.isComposite && !binding.isPartOfComposite
                        : binding.isPartOfComposite && binding.name == _partName;
                    if (isMatch)
                    {
                        _bindingIndex = i;
                        return;
                    }
                }

                Debug.LogError($"{_actionName} {_partName} 키를 찾지 못했습니다.");
            }

            public void Refresh()
            {
                _keyText.text = KeyBindings.GetDisplayName(Path);
            }
        }

        [SerializeField] InputActionAsset _actions;
        [SerializeField] KeyRow[] _rows;
        [SerializeField] GameObject _captureCover;
        [SerializeField] GameObject _usedWarning;

        readonly List<InputAction> _pausedActions = new List<InputAction>();
        Coroutine _captureRoutine;

        public override bool IsBusy => _captureRoutine != null;

        private void Awake()
        {
            KeyBindings.Load(_actions);
            foreach (KeyRow row in _rows)
            {
                row.Initialize(_actions);
                row.Button.onClick.AddListener(() => BeginCapture(row));
            }
        }

        private void OnEnable()
        {
            _captureCover.SetActive(false);
            foreach (InputAction action in _actions)
            {
                if (action.enabled)
                {
                    action.Disable();
                    _pausedActions.Add(action);
                }
            }
        }

        private void OnDisable()
        {
            _captureRoutine = null;
            foreach (InputAction action in _pausedActions)
            {
                action.Enable();
            }

            _pausedActions.Clear();
        }

        protected override void Refresh()
        {
            _usedWarning.SetActive(false);
            foreach (KeyRow row in _rows)
            {
                row.Refresh();
            }
        }

        protected override void Revert()
        {
            KeyBindings.Load(_actions);
        }

        protected override void Save()
        {
            KeyBindings.Save(_actions);
        }

        protected override void SetDefault()
        {
            _actions.RemoveAllBindingOverrides();
        }

        private void BeginCapture(KeyRow row)
        {
            if (_captureRoutine == null)
            {
                _captureRoutine = StartCoroutine(CaptureRoutine(row));
            }
        }

        private IEnumerator CaptureRoutine(KeyRow row)
        {
            _usedWarning.SetActive(false);
            _captureCover.SetActive(true);
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            string path = null;
            bool isCanceled = false;
            while (path == null && !isCanceled)
            {
                yield return null;
                isCanceled = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
                if (!isCanceled)
                {
                    path = ReadPressedPath();
                }
            }

            if (path != null)
            {
                Assign(row, path);
            }

            while (IsMousePressed())
            {
                yield return null;
            }

            yield return null;
            _captureCover.SetActive(false);
            _captureRoutine = null;
        }

        private void Assign(KeyRow selectedRow, string path)
        {
            foreach (KeyRow row in _rows)
            {
                if (IsSamePath(row.Path, path))
                {
                    row.Path = selectedRow.Path;
                    selectedRow.Path = path;
                    Refresh();
                    return;
                }
            }

            foreach (InputBinding binding in _actions.bindings)
            {
                if (!binding.isComposite && IsSamePath(binding.effectivePath, path))
                {
                    _usedWarning.SetActive(true);
                    return;
                }
            }

            selectedRow.Path = path;
            Refresh();
        }

        private static string ReadPressedPath()
        {
            if (Keyboard.current != null)
            {
                foreach (KeyControl key in Keyboard.current.allKeys)
                {
                    if (key != null && key.wasPressedThisFrame)
                    {
                        return $"<Keyboard>/{key.name}";
                    }
                }
            }

            if (Mouse.current != null)
            {
                foreach (ButtonControl button in GetMouseButtons())
                {
                    if (button.wasPressedThisFrame)
                    {
                        return $"<Mouse>/{button.name}";
                    }
                }
            }

            return null;
        }

        private static bool IsMousePressed()
        {
            return Mouse.current != null && Array.Exists(GetMouseButtons(), button => button.isPressed);
        }

        private static ButtonControl[] GetMouseButtons()
        {
            Mouse mouse = Mouse.current;
            return new[] { mouse.leftButton, mouse.rightButton, mouse.middleButton, mouse.forwardButton, mouse.backButton };
        }

        private static bool IsSamePath(string a, string b)
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }
    }
}