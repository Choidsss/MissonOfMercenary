using UnityEngine;

namespace MIssionOfMercenary
{
    public abstract class SettingsSubWindow : MonoBehaviour
    {
        [SerializeField] GameObject _mainView;

        public virtual bool IsBusy => false;

        public void Open()
        {
            _mainView.SetActive(false);
            gameObject.SetActive(true);
            Refresh();
        }

        public void Undo()
        {
            Revert();
            Close();
        }

        public void Apply()
        {
            Save();
            Close();
        }

        public void ResetToDefault()
        {
            SetDefault();
            Refresh();
        }

        protected abstract void Refresh();
        protected abstract void Revert();
        protected abstract void Save();
        protected abstract void SetDefault();

        private void Close()
        {
            gameObject.SetActive(false);
            _mainView.SetActive(true);
        }
    }
}