using UnityEngine;

namespace MIssionOfMercenary
{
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
