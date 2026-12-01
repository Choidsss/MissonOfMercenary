using UnityEngine;

namespace MIssionOfMercenary
{
    public class PlayerHit : MonoBehaviour
    {
        [Header("Camera Input")]
        [SerializeField] Camera _mainCamera;

        [Header("Camera Shaker")]
        [SerializeField] ScriptableObject _cameraShaker;

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
        
        }

        // Update is called once per frame
        void Update()
        {
        
        }

        public void CameraShakeWhenHit()
        {

        }
    }
}
