using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MIssionOfMercenary
{
    public class SoundSettingsWindow : SettingsSubWindow
    {
        [Serializable]
        private class VolumeRow
        {
            [SerializeField] SoundCategory _category;
            [SerializeField] Slider _slider;
            [SerializeField] TMP_Text _valueText;

            public void Initialize()
            {
                _slider.minValue = 0f;
                _slider.maxValue = 1f;
                _slider.onValueChanged.AddListener(ChangeVolume);
            }

            public void Refresh()
            {
                float volume = SoundSettings.GetVolume(_category);
                _slider.SetValueWithoutNotify(volume);
                ShowValue(volume);
            }

            private void ChangeVolume(float value)
            {
                SoundSettings.SetVolume(_category, value);
                ShowValue(value);
            }

            private void ShowValue(float value)
            {
                _valueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
            }
        }

        [SerializeField] VolumeRow[] _rows;

        private void Awake()
        {
            foreach (VolumeRow row in _rows)
            {
                row.Initialize();
            }
        }

        protected override void Refresh()
        {
            foreach (VolumeRow row in _rows)
            {
                row.Refresh();
            }
        }

        protected override void Revert()
        {
            SoundSettings.Load();
        }

        protected override void Save()
        {
            SoundSettings.Save();
        }

        protected override void SetDefault()
        {
            SoundSettings.ResetToDefault();
        }
    }
}