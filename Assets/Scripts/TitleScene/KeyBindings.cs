using UnityEngine;
using UnityEngine.InputSystem;

namespace MIssionOfMercenary
{
    // 사용자가 바꾼 키를 저장하고 불러온다.
    public static class KeyBindings
    {
        const string SAVE_KEY = "Settings.KeyBindings";

        public static void Load(InputActionAsset actions)
        {
            Apply(actions, PlayerPrefs.GetString(SAVE_KEY, ""));
        }

        public static void Save(InputActionAsset actions)
        {
            PlayerPrefs.SetString(SAVE_KEY, actions.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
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