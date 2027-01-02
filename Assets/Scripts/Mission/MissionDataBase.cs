using UnityEngine;

namespace MIssionOfMercenary
{
    public class MissionDataBase : MonoBehaviour
    {
        MissionDataList _misssionDataList;

        void Awake()
        {
            LoadMissions();
        }

        void LoadMissions()
        {
            TextAsset jsonFile = Resources.Load<TextAsset>("missions");

            if (jsonFile == null)
            {
                Debug.LogError("Resouces에서 missions.json 파일을 찾지 못했습니다", this);
                return;
            }

            _misssionDataList = JsonUtility.FromJson<MissionDataList>(jsonFile.text);

            if (_misssionDataList == null || _misssionDataList.missions == null)
            {
                Debug.LogError("미션데이터를 읽지 못했습니다. JSON 형식을 확인해주세요.", this);
                return;
            }
        }

        public MissionData FindMission(string missionID)
        {
            if (_misssionDataList == null || _misssionDataList.missions == null)
            {
                return null;
            }

            foreach (MissionData mission in _misssionDataList.missions)
            {
                if (mission != null && mission.id == missionID)
                {
                    return mission;
                }
            }

            Debug.LogWarning($"미션을 찾지 못했습니다: {missionID}", this);
            return null;
        }
    }
}
