using System;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class KillMIssion : IMission
    {
        readonly string _description;
        readonly int _targetCount;

        int _currentCount;

        public string Description { get { return _description; } }

        public string ProgressText { get { return $" ÇöÀç¸ñÇ¥ : {_currentCount} / {_targetCount}"; } }

        public bool IsComplete { get { return _currentCount >= _targetCount; } }

        public int CurrentCount { get { return _currentCount; } }

        public int TargetCount { get { return _targetCount; } }

        public event Action Changed;

        public KillMIssion(string description, int targetCount)
        {
            _description = description;
            _targetCount = Math.Max(1, targetCount);
            _currentCount = 0;
        }

        public void RegistKill()
        {
            if (IsComplete)
            {
                Debug.Log("Àû ¼¶¸ê ¿Ï·á");
                return;
            }
            _currentCount++;
            Changed?.Invoke();
        }
    }
}
