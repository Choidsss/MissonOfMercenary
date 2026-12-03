using UnityEngine;
using UnityEngine.AI;

namespace MIssionOfMercenary
{
    public class EnemyCombatController : MonoBehaviour
    {
        Transform _player;
        AStarEnemyMover _mover;
        NavMeshAgent _agent;

        [SerializeField] SentryEnemyAttack _attack;

        //ÃÊ´ç È¸ÀüÇÏ´Â °¢µµ
        [SerializeField] float _turnSpeed = 180f;
        // ÇÃ·¹ÀÌ¾î ¹æÇâ°ú ÀÌ °¢µµ ÀÌ³»·Î ¸ÂÃçÁ³À» ¶§ »ç°İ
        [SerializeField] float _fireAngle = 10f;

        bool _isInitialized;


        private void Awake()
        {
            _mover = GetComponent<AStarEnemyMover>();
            _agent = GetComponent<NavMeshAgent>();
        }

        public bool Initialize(Transform player)
        {
            _player = player;

            _isInitialized = _player != null && _mover != null && _agent != null;

            return _isInitialized;
        }

        //UPdate¿¡¼­ ÇÔ¼ö µ¹¸®´Â°Å ³¶ºñÀİ¾Æ---³ªÁß¿¡ °íÃÄ¾ßÁö.
        void Update()
        {
            if (!_isInitialized || _player == null)
            {
                return;
            }

            if (!_mover.HasArrived)
            {
                return;
            }

            if (!_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
            {
                return;
            }

            // ìˆ˜ì •: ì—„í ë„ì°© í›„ ìœ„ì¹˜ ê°±ì‹  ëŒ€ì‹  Agentì˜ ìë™ íšŒì „ë§Œ ë„ê³  ì „íˆ¬ ì½”ë“œê°€ íšŒì „ ì œì–´.
            _agent.updateRotation = false;

            FacePlayer(); //Player¸¦ ¹Ù¶óº½
            TryAttackPlayer(); //±× »óÅÂ¿¡¼­ °ø°İ¿äÃ»
        }

        void FacePlayer()
        {
            Vector3 direction = _player.position - transform.position;
            direction.y = 0;

            if(direction.sqrMagnitude < 0.001f)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(direction);

            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation.normalized, _turnSpeed * Time.deltaTime);

        }

        void TryAttackPlayer()
        {
            if (_attack == null || !_attack.isActiveAndEnabled)
            {
                return;
            }

            Vector3 direction = _player.position - transform.position;
            // ìˆ˜ì •: ê·¼ê±°ë¦¬ ë†’ì´ ì°¨ì´ë¡œ ë°œì‚¬ê°€ ì°¨ë‹¨ë˜ì§€ ì•Šë„ë¡ íšŒì „ê³¼ ê°™ì€ ìˆ˜í‰ ê°ë„ë¡œ íŒì •.
            direction.y = 0f;

            if (direction.sqrMagnitude < 0.001f)
            {
                return;
            }

            float angle = Vector3.Angle(transform.forward, direction);

            if (angle > _fireAngle)
            {
                return;
            }

            Debug.Log("Spawn Enemy Attack to player");
            _attack.Attack(_player.position);
        }
    }
}
