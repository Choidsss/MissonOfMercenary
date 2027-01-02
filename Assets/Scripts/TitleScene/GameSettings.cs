using UnityEngine;

namespace MIssionOfMercenary
{
    public static class GameSettings
    {
        const string SensitivityKey = "Settings.MouseSensitivity";

        public static float MouseSensitivity => Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 0.5f), 0.1f, 2f);
        public static float MasterVolume => SoundSettings.GetVolume(SoundCategory.Master);

        public static void SetMouseSensitivity(float value)
        {
            PlayerPrefs.SetFloat(SensitivityKey, Mathf.Clamp(value, 0.1f, 2f));
            PlayerPrefs.Save();
        }
    }
}
