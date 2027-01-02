using UnityEngine;

namespace MIssionOfMercenary
{
    public class SirenView : PatrolOverView
    {
        [Header("Siren")]
        [SerializeField] LabAlarm _alarm;

        protected override void SubscribeStart()
        {
            if (_alarm != null) _alarm.StartLineReached += StartView;
        }

        protected override void UnsubscribeStart()
        {
            if (_alarm != null) _alarm.StartLineReached -= StartView;
        }
    }
}