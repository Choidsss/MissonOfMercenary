using UnityEngine;

namespace MIssionOfMercenary
{
    // 순찰 로봇 연출과 같은 방식으로, 사이렌 대사부터 대사가 끝날 때까지 사이렌 카메라를 보여준다.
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