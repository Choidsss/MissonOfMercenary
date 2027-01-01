using System;
using UnityEngine;

namespace MIssionOfMercenary
{
    public enum SoundCategory
    {
        Master,
        Gun,
        Background,
        Footstep,
        Effect
    }

    // 소리 종류별 음량을 저장한다. 1이 원래 크기이다.
    public static class SoundSettings
    {
        // SoundCategory와 같은 순서여야 한다.
        static readonly string[] KEYS =
        {
            "Settings.MasterVolume",
            "Settings.Volume.Gun",
            "Settings.Volume.Background",
            "Settings.Volume.Footstep",
            "Settings.Volume.Effect"
        };

        static readonly float[] _volumes = new float[KEYS.Length];

        // 계속 재생 중인 소리가 새 음량을 바로 반영하도록 알린다.
        public static event Action Changed;

        public static float GetVolume(SoundCategory category)
        {
            return _volumes[(int)category];
        }

        // 저장하지 않고 바로 들리게만 한다. 저장은 Save에서 한다.
        public static void SetVolume(SoundCategory category, float value)
        {
            _volumes[(int)category] = Mathf.Clamp01(value);
            ApplyVolumes();
        }

        public static void Save()
        {
            for (int i = 0; i < KEYS.Length; i++)
            {
                PlayerPrefs.SetFloat(KEYS[i], _volumes[i]);
            }

            PlayerPrefs.Save();
        }

        // 저장된 음량으로 되돌린다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Load()
        {
            for (int i = 0; i < KEYS.Length; i++)
            {
                _volumes[i] = Mathf.Clamp01(PlayerPrefs.GetFloat(KEYS[i], 1f));
            }

            ApplyVolumes();
        }

        public static void ResetToDefault()
        {
            for (int i = 0; i < _volumes.Length; i++)
            {
                _volumes[i] = 1f;
            }

            ApplyVolumes();
        }

        static void ApplyVolumes()
        {
            AudioListener.volume = GetVolume(SoundCategory.Master);
            Changed?.Invoke();
        }
    }
}