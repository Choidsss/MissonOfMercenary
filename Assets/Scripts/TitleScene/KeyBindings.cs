using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MIssionOfMercenary
{
    // 사용자가 바꾼 키를 저장하고 불러온다.
    public static class KeyBindings
    {
        const string SAVE_KEY = "Settings.KeyBindings";

        // 화면의 안내 문구가 바뀐 키 이름을 다시 표시하도록 알린다.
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

        // 동작에 지금 연결된 키의 이름을 돌려준다.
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

        // 저장된 내용이 없으면 기본 키로 되돌린다.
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