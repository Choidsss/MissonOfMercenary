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

        KillMIssion _mission;
        bool _completionDialoguePlayed;
        bool _hasStarted;


        private void StartMission()
        {
            if(_missionUI == null)
            {
                Debug.LogWarning("Mission UI를 연결해 주세요");
                return;
            }

            MissionData data = _missionDataBase.FindMission(_missionID);

            if (_missionDataBase == null)
            {
                Debug.LogWarning("Mission Data Base를 연결해 주세요", this);
                return;
            }

            if (data == null)
            {
                return;
            }

            if (data.type != "kill")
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
            PlayCompletionDialogue();
        }

        // *** Play the assigned dialogue once after the mission completes.
        void PlayCompletionDialogue()
        {
            if (_completionDialoguePlayed || _mission == null || !_mission.IsComplete ||
                _completionDialoguePlayer == null || _completionDialogue == null ||
                !_completionDialoguePlayer.isActiveAndEnabled)
            {
                return;
            }

            _completionDialoguePlayed = true;
            _completionDialoguePlayer.Play(_completionDialogue);
        }
        void HandleEnemyDied(EnemyHealth enemy)
        {
            if (!_registerEnemies.Remove(enemy))
            {
                return;
            }

            enemy.Died -= HandleEnemyDied;
            _mission.RegistKill();
            PlayCompletionDialogue();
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
