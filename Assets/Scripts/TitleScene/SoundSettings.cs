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

    public static class SoundSettings
    {
        static readonly string[] KEYS =
        {
            "Settings.MasterVolume",
            "Settings.Volume.Gun",
            "Settings.Volume.Background",
            "Settings.Volume.Footstep",
            "Settings.Volume.Effect"
        };

        static readonly float[] _volumes = new float[KEYS.Length];

        public static event Action Changed;

        public static float GetVolume(SoundCategory category)
        {
            return _volumes[(int)category];
        }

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