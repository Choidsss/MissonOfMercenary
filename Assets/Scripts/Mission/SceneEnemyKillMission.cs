using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

namespace MIssionOfMercenary
{
    public class SceneEnemyKillMission : MonoBehaviour
    {
        readonly HashSet<EnemyHealth> _registerEnemies = new HashSet<EnemyHealth>();

        [SerializeField] MissionDataBase _missionDataBase;
        [SerializeField] string _missionID = "robot_combat";

        [SerializeField] MissionUI _missionUI;
        [SerializeField] Transform _playerRoot;
        [SerializeField] string _description = "순찰 로봇을 처리하세요";
        [SerializeField] List<EnemyHealth> _enemies = new List<EnemyHealth>();

        // *** Completion dialogue is optional and configured per mission.
        [Header("Mission Completion Dialogue")]
        [SerializeField] DialoguePlayer _completionDialoguePlayer;
        [SerializeField] DialogueSequence _completionDialogue;
        [SerializeField] bool _destroyAfterCompletion;
        [SerializeField] GameObject _nextObjective;

        KillMIssion _mission;
        bool _completionHandled;
        bool _hasStarted;


        private void StartMission()
        {
            if(_missionUI == null)
            {
                Debug.LogWarning("Mission UI를 연결해 주세요");
                return;
            }

            if (_missionDataBase == null)
            {
                Debug.LogWarning("Mission Data Base를 연결해 주세요", this);
                return;
            }

            MissionData data = _missionDataBase.FindMission(_missionID);
            if (data == null)
            {
                return;
            }

            if (data.type != "kill")
            {
                Debug.LogWarning($"처치 미션이 아닙니다: {data.id}", this);
                return;
            }

            foreach (EnemyHealth enemy in _enemies)
            {
                if (enemy != null)
                {
                    _registerEnemies.Add(enemy);
                }
            }

            if (_registerEnemies.Count == 0)
            {
                Debug.LogWarning("미션 대상 적을 등록해 주세요", this);
                return;
            }

            if (data.targetCount <= 0 || data.targetCount != _registerEnemies.Count)
            {
                Debug.LogWarning($"미션 목표 수({data.targetCount}) 와 등록된 로봇 수({_registerEnemies.Count})를 확인해 주세요");
                return;
            }

            _mission = new KillMIssion(data.description, _registerEnemies.Count);
            _hasStarted = true;

            List<EnemyHealth> deadEnemies = new List<EnemyHealth>();

            foreach(EnemyHealth enemy in _registerEnemies)
            {
                if (enemy.IsDeath)
                {
                    deadEnemies.Add(enemy);
                }
                else
                {
                    enemy.Died += HandleEnemyDied;
                }
            }

            foreach (EnemyHealth enemy in deadEnemies)
            {
                _registerEnemies.Remove(enemy);
                _mission.RegistKill();
            }

            _missionUI.SetMission(_mission, data.id);
            // *** Also handle a mission already complete when its trigger starts.
            FinishMissionIfComplete();
        }

        // *** Play the assigned dialogue once after the mission completes.
        void FinishMissionIfComplete()
        {
            if (_completionHandled || _mission == null || !_mission.IsComplete)
            {
                return;
            }

            _completionHandled = true;
            // 완료 대사를 기다리지 않고 다음 목표를 바로 보여준다.
            CompleteObjective();

            if (_completionDialoguePlayer != null && _completionDialoguePlayer.isActiveAndEnabled &&
                _completionDialogue != null && _completionDialogue.Lines.Count > 0)
            {
                _completionDialoguePlayer.Play(_completionDialogue);
            }
        }

        // 저장된 완료 상태를 되돌리고, 이미 처치한 적을 치운다.
        public void RestoreCompleted()
        {
            _hasStarted = true;
            _completionHandled = true;
            foreach (EnemyHealth enemy in _enemies)
            {
                if (enemy != null)
                {
                    enemy.gameObject.SetActive(false);
                }
            }
        }

        void CompleteObjective()
        {
            if (this == null)
            {
                return;
            }

            MissionCheckpointSave.CompleteMission(gameObject);

            if (_nextObjective != null)
            {
                _nextObjective.SetActive(true);
                MissionCheckpointSave.Unlock(_nextObjective);
            }

            if (_destroyAfterCompletion)
            {
                Destroy(gameObject, 2f);
            }
        }

        void HandleEnemyDied(EnemyHealth enemy)
        {
            if (!_registerEnemies.Remove(enemy))
            {
                return;
            }

            enemy.Died -= HandleEnemyDied;
            _mission.RegistKill();
            FinishMissionIfComplete();
        }

        void OnDestroy()
        {
            foreach (EnemyHealth enemy in _registerEnemies)
            {
                if (enemy != null)
                {
                    enemy.Died -= HandleEnemyDied;
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_hasStarted || _playerRoot == null)
            {
                return;
            }

            Transform entered = other.transform;

            if(entered != _playerRoot && !entered.IsChildOf(_playerRoot))
            {
                return;
            }

            StartMission();
        }
    }
}
