using TMPro;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class MissionUI : MonoBehaviour
    {
        [SerializeField] GameObject _missionPanel;
        [SerializeField] TextMeshProUGUI _descriptionText;
        [SerializeField] TextMeshProUGUI _progressText;

        IMission _mission;

        public void SetMission(IMission mission)
        {
            ClearMission();

            _mission = mission;

            if (_mission == null)
            {
                return;
            }

            _mission.Changed += Refresh;
            _missionPanel.SetActive(true);

            Refresh();
        }

        private void OnDestroy()
        {
            ClearMission();
        }

        public void ClearMission()
        {
            if (_mission != null)
            {
                _mission.Changed -= Refresh;
                _mission = null;
            }

            if (_missionPanel != null)
            {
                _missionPanel.SetActive(false);
            }
        }

        void Refresh()
        {
            if(_mission == null)
            {
                return;
            }

            _descriptionText.text = _mission.Description;
            _progressText.text = _mission.IsComplete ? "미션 완료" : _mission.ProgressText;
        }
    }
}
