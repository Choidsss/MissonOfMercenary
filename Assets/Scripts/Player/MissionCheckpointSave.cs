using System;
using System.Collections.Generic;
using UnityEngine;

namespace MIssionOfMercenary
{
    internal static class MissionCheckpointSave
    {
        const string SaveKey = "Progress.MissionCheckpoint";
        public const string SceneName = "MissionOfMercnary";

        [Serializable]
        class SaveData
        {
            public Vector3 _position;
            public Quaternion _rotation;
            public List<string> _visited = new List<string>();
            public List<string> _unlocked = new List<string>();
            public List<string> _completedMissions = new List<string>();
            public WeaponLoadout _loadout = new WeaponLoadout();
        }

        static SaveData Read()
        {
            return PlayerPrefs.HasKey(SaveKey)
                ? JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey))
                : null;
        }

        static void Write(SaveData data)
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public static void SaveVisit(DialogueTrigger point, Pose pose, WeaponLoadout loadout)
        {
            if (point.gameObject.scene.name != SceneName) return;
            SaveData data = Read() ?? new SaveData();
            data._position = pose.position;
            data._rotation = pose.rotation;
            data._loadout = loadout;
            if (!data._visited.Contains(point.name)) data._visited.Add(point.name);
            Write(data);
        }

        public static void Unlock(GameObject point)
        {
            if (point.scene.name != SceneName) return;
            AdvanceMarker(point);
            SaveData data = Read();
            if (data == null || data._unlocked.Contains(point.name)) return;
            data._unlocked.Add(point.name);
            Write(data);
        }

        // 이어 할 때 끝낸 전투가 다시 시작되지 않도록 완료한 미션을 저장한다.
        public static void CompleteMission(GameObject mission)
        {
            if (mission.scene.name != SceneName) return;
            SaveData data = Read();
            if (data == null || data._completedMissions.Contains(mission.name)) return;
            data._completedMissions.Add(mission.name);
            Write(data);
        }

        static void RestoreCompletedMissions(GameObject root, SaveData data)
        {
            foreach (SpawnerKillMission mission in root.GetComponentsInChildren<SpawnerKillMission>(true))
            {
                if (data._completedMissions.Contains(mission.name)) mission.RestoreCompleted();
            }
            foreach (SceneEnemyKillMission mission in root.GetComponentsInChildren<SceneEnemyKillMission>(true))
            {
                if (data._completedMissions.Contains(mission.name)) mission.RestoreCompleted();
            }
        }

        static void AdvanceMarker(GameObject point)
        {
            if (!point.TryGetComponent(out DialogueTrigger trigger)) return;
            foreach (GameObject root in point.scene.GetRootGameObjects())
            {
                foreach (ObjectiveMarkerUI marker in root.GetComponentsInChildren<ObjectiveMarkerUI>(true))
                {
                    marker.AdvanceTo(trigger);
                }
            }
        }

        public static bool Restore(PlayerDeathSequence player, out Pose pose, out DialogueTrigger lastVisited, out WeaponLoadout loadout)
        {
            pose = default;
            lastVisited = null;
            loadout = null;
            if (player.gameObject.scene.name != SceneName) return false;
            SaveData data = Read();
            if (data == null) return false;
            pose = new Pose(data._position, data._rotation);
            loadout = data._loadout;
            // 방문 순서대로 저장되므로 마지막 항목이 현재 체크포인트다.
            string lastVisitedName = data._visited.Count > 0 ? data._visited[data._visited.Count - 1] : null;
            foreach (GameObject root in player.gameObject.scene.GetRootGameObjects())
            {
                RestoreCompletedMissions(root, data);
                foreach (DialogueTrigger point in root.GetComponentsInChildren<DialogueTrigger>(true))
                {
                    if (data._unlocked.Contains(point.name))
                    {
                        point.gameObject.SetActive(true);
                        AdvanceMarker(point.gameObject);
                    }
                    if (data._visited.Contains(point.name)) point.RestoreVisited();
                    if (point.name == lastVisitedName) lastVisited = point;
                }
            }
            return true;
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
        }
    }
}
