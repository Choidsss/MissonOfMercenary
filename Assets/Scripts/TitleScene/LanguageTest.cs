using UnityEngine;
using System.Collections;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace MIssionOfMercenary
{
    public class LanguageTest : MonoBehaviour
    {
        Coroutine _changeLanguageRoutine;

        const string LanguageKey = "Settings.Language";
        string _selectedLanguageCode;
        string _previousLanguageCode;

        void Start()
        {
            string savedLanguage = PlayerPrefs.GetString(LanguageKey, "ko-KR");
            ChangeLanguage(savedLanguage);
        }

        public void SelectKorean()
        {
            ChangeLanguage("ko-KR");
        }

        public void SelectEnglish()
        {
            ChangeLanguage("en-US");
        }

        void ChangeLanguage(string localeCode)
        {
            _selectedLanguageCode = localeCode;

            if (_changeLanguageRoutine != null)
            {
                StopCoroutine(_changeLanguageRoutine);
            }

            _changeLanguageRoutine = StartCoroutine(ChangeLanguageRoutine(localeCode));
        }

        IEnumerator ChangeLanguageRoutine(string localeCode)
        {
            yield return LocalizationSettings.InitializationOperation;

            Locale locale = LocalizationSettings.AvailableLocales.GetLocale(localeCode);

            if (locale == null)
            {
                Debug.LogWarning($"등록되지 않은 언어입니다 : {localeCode}", this);
                _changeLanguageRoutine = null;
                yield break;
            }

            LocalizationSettings.SelectedLocale = locale;
            _changeLanguageRoutine = null;
        }

        public void BeginSettings()
        {
            _previousLanguageCode = _selectedLanguageCode;
        }

        public void ApplyLanguage()
        {
            if (string.IsNullOrEmpty(_selectedLanguageCode))
            {
                return;
            }

            PlayerPrefs.SetString(LanguageKey, _selectedLanguageCode);
            PlayerPrefs.Save();
        }

        public void Cancel()
        {
            if (string.IsNullOrEmpty(_previousLanguageCode))
            {
                return;
            }

            ChangeLanguage(_previousLanguageCode);
        }
    }
}
