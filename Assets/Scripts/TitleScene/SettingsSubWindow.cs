using UnityEngine;

namespace MIssionOfMercenary
{
    // Settings 창에서 버튼을 눌러 여는 하위 창. Undo는 바꾼 내용을 취소하고 Apply는 저장한다.
    public abstract class SettingsSubWindow : MonoBehaviour
    {
        [SerializeField] GameObject _mainView;

        // 키 입력을 기다리는 중에는 Esc로 창이 닫히지 않게 한다.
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