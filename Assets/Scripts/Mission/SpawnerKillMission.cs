using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class SpawnerKillMission : MonoBehaviour
    {
        readonly HashSet<EnemyHealth> _registEnemies = new HashSet<EnemyHealth>();

        [SerializeField] MissionDataBase _missionDataBase;
        [SerializeField] string _missionId = "first_combat";

        [SerializeField] AStarEnemySpawner _spawner;
        [SerializeField] MissionUI _missionUI;
        [SerializeField] string _description = "다가오는 테러리스트들을 저지하라";

        // *** Completion dialogue is optional and configured per mission.
        [Header("Mission Completion Dialogue")]
        [SerializeField] DialoguePlayer _completionDialoguePlayer;
        [SerializeField] DialogueSequence _completionDialogue;
        [SerializeField] bool _destroyAfterCompletion;
        [SerializeField] GameObject _nextObjective;

        KillMIssion _mission;
        bool _completionHandled;

        private void OnEnable()
        {
            if(_spawner == null)
            {
                return;
            }

            _spawner.SpawningStarted += StartMission;
            _spawner.EnemySpawned += RegisterEnemy;
        }

        private void OnDisable()
        {
            if (_spawner != null)
            {
                _spawner.SpawningStarted -= StartMission;
                _spawner.EnemySpawned -= RegisterEnemy;
            }

            foreach (EnemyHealth enemy in _registEnemies)
            {
                if (enemy != null)
                {
                    enemy.Died -= HandleEnemyDied;
                }
            }

            _registEnemies.Clear();
        }

        void StartMission()
        {
            if(_mission != null || _missionUI == null || _spawner == null)
            {
                return;
            }

            if (_missionDataBase == null)
            {
                Debug.LogWarning("Mission DataBase를 연결해주세요", this);
                return;
            }

            MissionData data = _missionDataBase.FindMission(_missionId);

            if(data == null)
            {
                return;
            }

            if (data.type != "kill")
            {
                Debug.LogWarning($"처치 미션이 아닙니다: {data.id}", this);
                return;
            }

            if (data.targetCount <= 0 || data.targetCount != _spawner.TotalCount)
            {
                Debug.LogWarning($"미션 목표 수: ({data.targetCount}) 와 스포너의 총 적 수({_spawner.TotalCount})를 확인해 주세요");
                return;
            }

            _mission = new KillMIssion(data.description, _spawner.TotalCount);
            _missionUI.SetMission(_mission, data.id);
        }

        void RegisterEnemy(EnemyHealth enemy)
        {
            if(_mission == null || enemy == null)
            {
                return;
            }

            if (_registEnemies.Add(enemy))
            {
                enemy.Died += HandleEnemyDied;
            }
        }

        // *** Play once on completion; prevent the spawner's legacy dialogue from repeating.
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
                _spawner.NotifyMissionDialoguePlayed();
                _completionDialoguePlayer.Play(_completionDialogue);
                return;
            }

            _spawner.TryPlayClearDialogue(null);
        }

        // 저장된 완료 상태를 되돌려 전투가 다시 시작되지 않게 한다.
        public void RestoreCompleted()
        {
            _completionHandled = true;
            if (TryGetComponent(out CombatStartManager combatStart))
            {
                combatStart.RestoreCompleted();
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
            if (!_registEnemies.Remove(enemy))
            {
                return;
            }

            enemy.Died -= HandleEnemyDied;
            _mission.RegistKill();
            FinishMissionIfComplete();
        }
    }
}
