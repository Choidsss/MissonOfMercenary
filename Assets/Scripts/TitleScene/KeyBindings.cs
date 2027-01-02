using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MIssionOfMercenary
{
    public static class KeyBindings
    {
        const string SAVE_KEY = "Settings.KeyBindings";

        public static event Action Changed;

        public static void Load(InputActionAsset actions)
        {
            Apply(actions, PlayerPrefs.GetString(SAVE_KEY, ""));
        }

        public static void Save(InputActionAsset actions)
        {
            PlayerPrefs.SetString(SAVE_KEY, actions.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static string GetKeyName(InputActionAsset actions, string actionName)
        {
            InputAction action = actions.FindAction(actionName);
            if (action == null || action.bindings.Count == 0)
            {
                return "";
            }

            return GetDisplayName(action.bindings[0].effectivePath);
        }

        public static string GetDisplayName(string path)
        {
            switch (path)
            {
                case "<Mouse>/leftButton": return "Mouse Left";
                case "<Mouse>/rightButton": return "Mouse Right";
                case "<Mouse>/middleButton": return "Mouse Middle";
                default: return InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
            }
        }

        static void Apply(InputActionAsset actions, string json)
        {
            actions.RemoveAllBindingOverrides();
            if (!string.IsNullOrEmpty(json))
            {
                actions.LoadBindingOverridesFromJson(json);
            }
        }
    }
}