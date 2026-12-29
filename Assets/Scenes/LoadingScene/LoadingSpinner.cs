using UnityEngine;

namespace MIssionOfMercenary
{
    public class LoadingSpinner : MonoBehaviour
    {
        [SerializeField] float _degreesPerSecond = 180f;

        void Update()
        {
            transform.Rotate(0f, 0f, -_degreesPerSecond * Time.unscaledDeltaTime);
        }
    }
}
