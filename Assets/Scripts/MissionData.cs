using System;
using UnityEngine;

namespace MIssionOfMercenary
{
    [Serializable]
    public class MissionData
    {
        public string id;
        public string type;
        public string description;
        public int targetCount;
    }

    [Serializable]
    public class MissionDataList
    {
        public MissionData[] missions;
    }
}
