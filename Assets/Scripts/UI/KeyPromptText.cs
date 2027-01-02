using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;

namespace MIssionOfMercenary
{
    public class KeyPromptText : MonoBehaviour
    {
        const string TABLE_NAME = "UI";

        [SerializeField] TMP_Text _text;
        [SerializeField] InputActionAsset _actions;
        [SerializeField] string _textKey;
        [SerializeField] string _actionName;

        readonly LocalizedString _localizedText = new LocalizedString();
        string _detail = "";

        private void OnEnable()
        {
            _localizedText.SetReference(TABLE_NAME, _textKey);
            UpdateArguments();
            _localizedText.StringChanged += ShowText;
            KeyBindings.Changed += Refresh;
        }

        private void OnDisable()
        {
            _localizedText.StringChanged -= ShowText;
            KeyBindings.Changed -= Refresh;
        }

        public void SetDetail(string detail)
        {
            if (_detail == detail)
            {
                return;
            }

            _detail = detail;
            if (isActiveAndEnabled)
            {
                Refresh();
            }
        }

        private void Refresh()
        {
            UpdateArguments();
            _localizedText.RefreshString();
        }

        private void UpdateArguments()
        {
            _localizedText.Arguments = new object[] { KeyBindings.GetKeyName(_actions, _actionName), _detail };
        }

        private void ShowText(string localizedText)
        {
            _text.text = localizedText;
        }
    }
}