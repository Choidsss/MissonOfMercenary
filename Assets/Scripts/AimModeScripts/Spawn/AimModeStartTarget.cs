using UnityEngine;

namespace MIssionOfMercenary
{
    // *** 기존 총의 Raycast 타격 인터페이스를 통해 시작 표적을 감지한다.
    public class AimModeStartTarget : MonoBehaviour, IHitReceiver
    {
        [SerializeField] TimeManager _timeManager;

        public void ReceiveHit(RaycastHit hit, int damage)
        {
            if (hit.collider == null || _timeManager == null)
            {
                return;
            }

            if (_timeManager.StartCountdown())
            {
                gameObject.SetActive(false);
            }
        }
    }
}
