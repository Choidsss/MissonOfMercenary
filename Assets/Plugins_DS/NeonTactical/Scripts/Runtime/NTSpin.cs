using UnityEngine;

namespace NeonTactical
{
    /// <summary>Rotates a UI element continuously (radar sweep, spinners, rotating rings).</summary>
    public class NTSpin : MonoBehaviour
    {
        [Tooltip("Degrees per second. Negative spins clockwise.")]
        public float speed = -90f;
        public bool unscaledTime = true;
        [Tooltip("Keep spinning when Reduce Motion is on (loading spinners). Decorative spins stop.")]
        public bool essential = false;

        void Update()
        {
            if (NTMotion.Reduced && !essential) return;
            float dt = unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            transform.Rotate(0f, 0f, speed * dt);
        }
    }
}
