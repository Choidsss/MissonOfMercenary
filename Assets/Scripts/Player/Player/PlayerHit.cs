using UnityEngine;

namespace MIssionOfMercenary
{
    public class PlayerHit : MonoBehaviour
    {
        [Header("Camera Input")]
        [SerializeField] Camera _mainCamera;

        [Header("Camera Shaker")]
        [SerializeField] ScriptableObject _cameraShaker;

        public void CameraShakeWhenHit()
        {
        }
    }
}
