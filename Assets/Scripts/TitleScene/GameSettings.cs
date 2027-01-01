using UnityEngine;

namespace MIssionOfMercenary
{
    // *** 씬이 바뀌거나 게임을 다시 실행해도 사용자 설정을 유지한다.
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
