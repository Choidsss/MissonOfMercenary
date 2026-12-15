using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class SpawnerKillMission : MonoBehaviour
    {
        readonly HashSet<EnemyHealth> _registEnemies = new HashSet<EnemyHealth>();

        [SerializeField] AStarEnemySpawner _spawner;
        [SerializeField] MissionUI _missionUI;
        [SerializeField] string _description = "다가오는 테러리스트들을 저지하라";

        KillMIssion _mission;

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
            if(_mission != null || _missionUI == null)
            {
                return;
            }

            _mission = new KillMIssion(_description, _spawner.TotalCount);
            _missionUI.SetMission(_mission);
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

        void HandleEnemyDied(EnemyHealth enemy)
        {
            if (!_registEnemies.Remove(enemy))
            {
                return;
            }

            enemy.Died -= HandleEnemyDied;
            _mission.RegistKill();
        }
    }
}
