using UnityEngine;

namespace MIssionOfMercenary
{
    public class SentrySensor : MonoBehaviour
    {
        [Header("Player Position")]
        [SerializeField] Transform _player;

        [Header("Player Layer Check")]
        [SerializeField] LayerMask _layer;

        [Header("Overlap Size Intents")]
        [SerializeField] Vector3 _boxSize;

        const int OVERLAP_CAPACITY = 16;

        readonly Collider[] _overlaps = new Collider[OVERLAP_CAPACITY];
        bool _sentryDetectedPlayer = false;

        public bool SentryDetectedPlayer { get { return _sentryDetectedPlayer; }  }

        public Vector3 DetectedTarget => _sentryDetectedPlayer ? _player.position: Vector3.zero;

        void Update()
        {
            if (_sentryDetectedPlayer)
            {
                return;
            }

            SentryEnemySphereArea();
        }

        void SentryEnemySphereArea()
        {
            int overlapCount = Physics.OverlapBoxNonAlloc(transform.position, _boxSize, _overlaps, Quaternion.identity, _layer);
            if(overlapCount == 0) { return; }

            HeadBob hb = _overlaps[0].GetComponentInParent<HeadBob>();

            if(hb == null) { return; }
            
            _sentryDetectedPlayer = true;
        }
    }
}
