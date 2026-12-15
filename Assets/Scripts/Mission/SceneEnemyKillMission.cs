using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

namespace MIssionOfMercenary
{
    public class SceneEnemyKillMission : MonoBehaviour
    {
        readonly HashSet<EnemyHealth> _registerEnemies = new HashSet<EnemyHealth>();

        [SerializeField] MissionUI _missionUI;
        [SerializeField] Transform _playerRoot;
        [SerializeField] string _description = "순찰 로봇을 처리하세요";
        [SerializeField] List<EnemyHealth> _enemies = new List<EnemyHealth>();

        KillMIssion _mission;
        bool _hasStarted;


        private void StartMission()
        {
            if(_missionUI == null)
            {
                Debug.LogWarning("Mission UI를 연결해 주세요");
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

            _mission = new KillMIssion(_description, _registerEnemies.Count);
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

            _missionUI.SetMission(_mission);
        }

        void HandleEnemyDied(EnemyHealth enemy)
        {
            if (!_registerEnemies.Remove(enemy))
            {
                return;
            }

            enemy.Died -= HandleEnemyDied;
            _mission.RegistKill();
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
